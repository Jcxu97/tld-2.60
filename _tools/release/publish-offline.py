"""Publish verified, versioned packages before moving the old files."""
import json
import os
import subprocess
import sys
import time
import urllib.parse
from pathlib import Path

import baidu_upload as baidu
import release as rel


EDITIONS = {"min": "Minimal", "full": "Full", "ul": "Ultimate", "solo": "Standalone"}
ROOT = "/TLD HACK V2.61"
OLD, NEW = "13.3", rel.sb_version()
VOLUMES = 8
MODS_SUBDIR = "3_功能mods 选装"
SOLO_SUBDIR = "我们修好的mod_单独版_适配2.60"
SOLO_PREFIX = "RarityRework_物品稀有度重制_"


def browser(drive, code):
    if drive == "quark":
        return rel.bh(code, timeout=100)
    return baidu.bh("goto('https://pan.baidu.com/disk/main')\ntime.sleep(3)\n" + code, timeout=100)


def packages(directory):
    paths = {}
    for key, edition in EDITIONS.items():
        root = directory / edition
        if key == "solo":
            if root.is_dir():
                paths[key] = sorted(root.glob("RarityRework*.zip"))
            continue
        base = f"TLD-v{NEW}_{edition}"
        if key != "ul":
            paths[key] = [root / (base + "_一键安装.zip")]
            continue
        files = sorted(p for p in root.iterdir() if p.is_file() and p.name != base + "_一键安装.zip")
        expected = [f"{base}.7z.{i:03d}" for i in range(1, VOLUMES + 1)]
        if ([p.name for p in files] != expected or any(p.stat().st_size != 512 * 1024**2 for p in files[:-1])
                or files[-1].stat().st_size >= 512 * 1024**2):
            raise ValueError("Expected only the complete, consecutive Ultimate volumes")
        paths[key] = files
    if not all(paths.values()) or any(not p.is_file() or not p.stat().st_size for ps in paths.values() for p in ps):
        raise ValueError("Empty or missing package")
    return paths


def replacements(directory, wanted):
    plan = directory / "replace.json"
    names = set(json.loads(plan.read_text(encoding="utf-8"))) if plan.exists() else set()
    if not names.issubset(n for files in wanted.values() for n in files):
        raise ValueError("Unknown replacement in replace.json")
    return names


def previous_files(wanted, have, replace):
    return {name: (key, have[key][name][1]) for key, files in wanted.items()
            for name in files if name in replace and name in have[key]}


def upload(drive, directory):
    paths = packages(directory)
    wanted = {k: {p.name: p.stat().st_size for p in ps} for k, ps in paths.items()}
    replace = replacements(directory, wanted)
    previous = rel.net_folders(OLD)
    current = rel.net_folders(NEW)
    if drive == "quark":
        folders = {k: row[0] for k, row in previous.items()}
        resolved = browser(drive, f"""
folders = {folders!r}
names = {{i['fid']: i['name'] for i in ls({rel.NET_ROOT!r})}}
root = [({rel.NET_ROOT!r}, {rel.NET_ROOT_NAME!r})]
parents = {{name: fid for fid,name in names.items()}}
mods = parents[{MODS_SUBDIR!r}]
solo = next(i['fid'] for i in ls(mods) if i['dir'] and i['name'] == {SOLO_SUBDIR!r})
urls = {{k: url_for(root + [(fid, names[fid])]) for k,fid in folders.items()}}
urls['solo'] = url_for(root + [(mods, {MODS_SUBDIR!r}), (solo, {SOLO_SUBDIR!r})])
folders['solo'] = solo
done((folders, urls))
""")
        folders, urls = resolved
        upload_header = Path(rel.HERE, "bh_quark.py").read_text(encoding="utf-8")
        selector = "#ListHeader-file"
    else:
        names = browser(drive, "done([i['name'] for i in ls(ROOT)])")
        folders = {k: ROOT + "/" + (current[k][1] if current[k][1] in names else prev[1]) for k, prev in previous.items()}
        folders["solo"] = ROOT + "/" + MODS_SUBDIR + "/" + SOLO_SUBDIR
        urls = {k: "https://pan.baidu.com/disk/main#/index?category=all&path=" + urllib.parse.quote(path)
                for k, path in folders.items()}
        upload_header = Path(rel.HERE, "bh_baidu.py").read_text(encoding="utf-8")
        selector = "input[name=html5uploader]"

    def listing():
        return browser(drive, f"""
folders = {folders!r}
done({{k: {{i['name']: (i['size'], str(i['fid'])) for i in ls(folder)}} for k, folder in folders.items()}})
""")

    flag = directory / (drive + "-close-upload-tabs")
    flag.unlink(missing_ok=True)
    procs = []
    try:
        have = listing()
        existing = previous_files(wanted, have, replace)
        previous_ids = {name: fid for name, (_, fid) in existing.items()}
        if previous_ids:
            stamp = "更新前备份 " + time.strftime("%Y%m%d-%H%M%S")
            if drive == "quark":
                browser(drive, f"dest = mkdir({rel.NET_OLD!r}, {stamp!r})\nmv({list(previous_ids.values())!r}, dest)\ndone(dest)")
            else:
                targets = [(folders[key], name, fid) for name, (key, fid) in existing.items()]
                browser(drive, f"""
bd = token()
paths = []
for folder, name, fid in {targets!r}:
    paths.append(next(i['path'] for i in ls(folder) if i['name'] == name and str(i['fid']) == fid))
dest = next(i['path'] for i in ls(ROOT) if i['name'].startswith('OLD')) + '/' + {stamp!r}
assert mkdir(bd, dest).get('errno') == 0
mv(bd, paths, dest)
done(dest)
""")
            have = listing()
            if any(n in have[key] for n, (key, _) in existing.items()):
                raise RuntimeError("Old replacement files still present")
        for key, files in paths.items():
            pending = [str(p) for p in files if have[key].get(p.name, [None])[0] != wanted[key][p.name]]
            if not pending:
                continue
            if set(have[key]).intersection(Path(p).name for p in pending):
                raise RuntimeError(f"{drive}: an existing file has the same name but a different size.")
            code = upload_header + f"""
import os
goto({urls[key]!r})
time.sleep(5)
upload({selector!r}, {pending!r})
deadline = time.time() + 1800
while time.time() < deadline and not os.path.exists({str(flag)!r}):
    time.sleep(3)
close_tab()
"""
            log = (directory / f"{drive}-{key}-upload.log").open("w", encoding="utf-8")
            try:
                proc = subprocess.Popen(["browser-harness"], stdin=subprocess.PIPE, stdout=log, stderr=log,
                                        text=True, encoding="utf-8", creationflags=rel.NO_WINDOW)
                proc.stdin.write(code)
                proc.stdin.close()
                procs.append(proc)
            finally:
                log.close()
            print(drive, key, len(pending), "files started", flush=True)
            time.sleep(6)

        deadline = time.monotonic() + 1800
        while time.monotonic() < deadline:
            have = listing()
            missing = [(k, n) for k, files in wanted.items() for n, size in files.items() if have[k].get(n, [None])[0] != size or have[k][n][1] == previous_ids.get(n)]
            if not missing:
                break
            if all(p.poll() is not None for p in procs):
                raise RuntimeError(f"{drive}: upload tabs closed with {len(missing)} files still missing")
            print(drive, "remaining:", len(missing), flush=True)
            time.sleep(25)
        else:
            raise TimeoutError(f"{drive}: some files did not finish uploading")
    finally:
        flag.touch()
        for proc in procs:
            try:
                proc.wait(timeout=12)
            except subprocess.TimeoutExpired:
                proc.terminate()

    wanted = {k: {n: have[k][n] for n in files} for k, files in wanted.items()}
    (directory / (drive + "-uploaded.json")).write_text(json.dumps(wanted, ensure_ascii=False, indent=2), encoding="utf-8")
    print(drive, "verified", sum(map(len, wanted.values())), "uploaded files", flush=True)


def promote(drive, directory):
    wanted = json.loads((directory / f"{drive}-uploaded.json").read_text(encoding="utf-8"))
    folders = rel.net_folders(NEW)
    local = packages(directory)
    if {k: {p.name: p.stat().st_size for p in files} for k, files in local.items()} != {k: {n: row[0] for n, row in files.items()} for k, files in wanted.items()}:
        raise ValueError("Uploaded set differs from local packages")
    allowed = {k: [n.replace(f"TLD-v{NEW}_", f"TLD-v{OLD}_", 1) for n in wanted[k]] for k in folders}
    stamp = f"V{OLD} 整合包 " + time.strftime("%Y%m%d-%H%M")
    if drive == "quark":
        print(browser("quark", f"""
folders, wanted, allowed = {folders!r}, {wanted!r}, {allowed!r}
current = {{i['fid']: i['name'] for i in ls({rel.NET_ROOT!r})}}
mods = next(fid for fid,name in current.items() if name == {MODS_SUBDIR!r})
solo = next(i['fid'] for i in ls(mods) if i['dir'] and i['name'] == {SOLO_SUBDIR!r})
solo_files = ls(solo)
assert all(any(i['name'] == n and [i['size'], str(i['fid'])] == s for i in solo_files) for n,s in wanted.get('solo', {{}}).items()), 'solo'
old = []
for k, (fid, name, prefixes) in folders.items():
    files = ls(fid)
    assert all(not i['dir'] and (i['name'] in wanted[k] or i['name'] in allowed[k]) for i in files), k
    assert all(any(i['name'] == n and [i['size'], str(i['fid'])] == s for i in files) for n,s in wanted[k].items()), k
    old.extend(i['fid'] for i in files if i['name'] not in wanted[k]
               and i['name'].startswith('TLD-v{OLD}_'))
old.extend(i['fid'] for i in solo_files if 'solo' in wanted and i['name'] not in wanted['solo'] and i['name'].startswith({SOLO_PREFIX!r}))
if old:
    dest = mkdir({rel.NET_OLD!r}, {stamp!r})
    for i in range(0, len(old), 40):
        mv(old[i:i+40], dest)
for fid, name, _ in folders.values():
    if current.get(fid) != name:
        rename(fid, name)
names = {{i['fid']: i['name'] for i in ls({rel.NET_ROOT!r})}}
assert all(names.get(fid) == name for fid,name,_ in folders.values()), 'folder rename incomplete'
assert all(not {{i['fid'] for i in ls(fid)}}.intersection(old) for fid,_,_ in folders.values()), 'archive move incomplete'
for k, (fid, _, _) in folders.items():
    assert {{i['name']: [i['size'], str(i['fid'])] for i in ls(fid)}} == wanted[k], k
done({{k: (name, len(ls(fid))) for k,(fid,name,_) in folders.items()}})
"""))
        return
    print(browser("baidu", f"""
folders, previous, wanted, allowed = {folders!r}, {rel.net_folders(OLD)!r}, {wanted!r}, {allowed!r}
bd = token()
root = ls(ROOT)
names = {{i['name'] for i in root}}
solo = ROOT + '/' + {MODS_SUBDIR!r} + '/' + {SOLO_SUBDIR!r}
solo_files = ls(solo)
assert all(any(i['name'] == n and [i['size'], str(i['fid'])] == s for i in solo_files) for n,s in wanted.get('solo', {{}}).items()), 'solo'
old_root = next(i['path'] for i in root if i['name'].startswith('OLD'))
old = []
for k, (_, name, prefixes) in folders.items():
    path = ROOT + '/' + (name if name in names else previous[k][1])
    files = ls(path)
    assert all(not i['dir'] and (i['name'] in wanted[k] or i['name'] in allowed[k]) for i in files), k
    assert all(any(i['name'] == n and [i['size'], str(i['fid'])] == s for i in files) for n,s in wanted[k].items()), k
    old.extend(i['path'] for i in files if i['name'] not in wanted[k]
               and i['name'].startswith('TLD-v{OLD}_'))
old.extend(i['path'] for i in solo_files if 'solo' in wanted and i['name'] not in wanted['solo'] and i['name'].startswith({SOLO_PREFIX!r}))
if old:
    dest = old_root + '/' + {stamp!r}
    if mkdir(bd, dest).get('errno') != 0:
        raise RuntimeError('Baidu could not create the archive directory.')
    for i in range(0, len(old), 40):
        mv(bd, old[i:i+40], dest)
for k, (_, name, _) in folders.items():
    if name not in names:
        rename(bd, ROOT + '/' + previous[k][1], name)
names = {{i['name'] for i in ls(ROOT)}}
assert all(name in names for _,name,_ in folders.values()), 'folder rename incomplete'
for k, (_, name, _) in folders.items():
    assert {{i['name']: [i['size'], str(i['fid'])] for i in ls(ROOT + '/' + name)}} == wanted[k], k
done({{k: (name, len(ls(ROOT + '/' + name))) for k,(_,name,_) in folders.items()}})
"""))


if __name__ == "__main__":
    action, base = sys.argv[1:]
    directory = Path(base).resolve()
    if action in ("promote-quark", "promote-baidu"):
        promote(action.removeprefix("promote-"), directory)
    elif action in ("quark", "baidu"):
        upload(action, directory)
    else:
        raise ValueError(f"Unknown action: {action}")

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
OLD, NEW = "13.2", "13.3"
MODS_SUBDIR = "3_功能mods 选装"
SOLO_SUBDIR = "我们修好的mod_单独版_适配2.60"
SOLO_PREFIX = "RarityRework_物品稀有度重制_"


def browser(drive, code):
    if drive == "quark":
        return rel.bh(code, timeout=100)
    return baidu.bh("goto('https://pan.baidu.com/disk/main')\ntime.sleep(3)\n" + code, timeout=100)


def upload(drive, directory):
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

    paid_installer = f"TLD-v{NEW}_Ultimate_一键安装.zip"
    paths = {
        k: sorted(p for p in (directory / edition).iterdir()
                  if p.is_file() and not (k == "ul" and p.name == paid_installer))
        for k, edition in EDITIONS.items()
    }
    wanted = {k: {p.name: p.stat().st_size for p in ps} for k, ps in paths.items()}
    if not all(wanted.values()):
        raise RuntimeError("One of the release folders has no package files.")

    def listing():
        return browser(drive, f"""
folders = {folders!r}
done({{k: {{i['name']: i['size'] for i in ls(folder)}} for k, folder in folders.items()}})
""")

    flag = directory / (drive + "-close-upload-tabs")
    flag.unlink(missing_ok=True)
    procs = []
    try:
        have = listing()
        for key, files in paths.items():
            pending = [str(p) for p in files if have[key].get(p.name) != wanted[key][p.name]]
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
            missing = [(k, n) for k, files in wanted.items() for n, size in files.items() if have[k].get(n) != size]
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

    (directory / (drive + "-uploaded.json")).write_text(json.dumps(wanted, ensure_ascii=False, indent=2), encoding="utf-8")
    print(drive, "verified", sum(map(len, wanted.values())), "uploaded files", flush=True)


def promote(drive, directory):
    wanted = json.loads((directory / f"{drive}-uploaded.json").read_text(encoding="utf-8"))
    folders = rel.net_folders(NEW)
    stamp = "V13.2 整合包 " + time.strftime("%Y%m%d-%H%M")
    if drive == "quark":
        print(browser("quark", f"""
folders, wanted = {folders!r}, {wanted!r}
current = {{i['fid']: i['name'] for i in ls({rel.NET_ROOT!r})}}
mods = next(fid for fid,name in current.items() if name == {MODS_SUBDIR!r})
solo = next(i['fid'] for i in ls(mods) if i['dir'] and i['name'] == {SOLO_SUBDIR!r})
solo_files = ls(solo)
assert all(any(i['name'] == n and i['size'] == s for i in solo_files) for n,s in wanted['solo'].items()), 'solo'
old = []
for k, (fid, name, prefixes) in folders.items():
    files = ls(fid)
    assert all(any(i['name'] == n and i['size'] == s for i in files) for n,s in wanted[k].items()), k
    old.extend(i['fid'] for i in files if i['name'] not in wanted[k]
               and (i['name'].startswith(tuple(prefixes)) or i['name'] == '终极版_安装说明.txt'))
old.extend(i['fid'] for i in solo_files if i['name'].startswith({SOLO_PREFIX!r}))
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
done({{k: (name, len(ls(fid))) for k,(fid,name,_) in folders.items()}})
"""))
        return
    print(browser("baidu", f"""
folders, previous, wanted = {folders!r}, {rel.net_folders(OLD)!r}, {wanted!r}
bd = token()
root = ls(ROOT)
names = {{i['name'] for i in root}}
solo = ROOT + '/' + {MODS_SUBDIR!r} + '/' + {SOLO_SUBDIR!r}
solo_files = ls(solo)
assert all(any(i['name'] == n and i['size'] == s for i in solo_files) for n,s in wanted['solo'].items()), 'solo'
old_root = next(i['path'] for i in root if i['name'].startswith('OLD'))
old = []
for k, (_, name, prefixes) in folders.items():
    path = ROOT + '/' + (name if name in names else previous[k][1])
    files = ls(path)
    assert all(any(i['name'] == n and i['size'] == s for i in files) for n,s in wanted[k].items()), k
    old.extend(i['path'] for i in files if i['name'] not in wanted[k]
               and (i['name'].startswith(tuple(prefixes)) or i['name'] == '终极版_安装说明.txt'))
old.extend(i['path'] for i in solo_files if i['name'].startswith({SOLO_PREFIX!r}))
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

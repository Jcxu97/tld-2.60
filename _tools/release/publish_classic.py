"""Update existing numbered sandbox folders. Run inspect, stage, promote, verify per drive."""
import argparse
import json
import os
from pathlib import Path
import subprocess
import textwrap
import time
from urllib.parse import quote

import release as R


def packages(folder, version):
    full = folder / Path(R.sb_names(version)["full_dir"]).name
    ultimate = folder / Path(R.ul_dir(version)).name

    def volumes(parent, prefix):
        parts = sorted(parent.glob(prefix + ".[0-9][0-9][0-9]"))
        assert parts and [p.name for p in parts] == [f"{prefix}.{i:03d}" for i in range(1, len(parts)+1)]
        assert all(p.stat().st_size == R.VOL for p in parts[:-1])
        return parts

    return {"min": [folder / R.sb_names(version)["min_cn"]],
            "full": volumes(full, "材质包备份"),
            "ul": volumes(ultimate, "终极版材质包备份") + [ultimate / "终极版_安装说明.txt"]}


def sizes(files):
    return {k: {f.name: f.stat().st_size for f in group} for k, group in files.items()}


def flat(groups):
    return {n: v for group in groups.values() for n, v in group.items()}


def matches(rows, expected):
    return set(rows) == set(expected) and all(not r["dir"] and r["size"] == expected[n] for n,r in rows.items())


def save(key, data):
    (work / f"{drive}-{key}.json").write_text(json.dumps(data, ensure_ascii=False, indent=1), encoding="utf-8")


def load(key):
    return json.loads((work / f"{drive}-{key}.json").read_text(encoding="utf-8"))


def browser_ready():
    # The short readiness probe can time out while Chrome is uploading.
    for attempt in range(2):
        result = subprocess.run(
            ["browser-harness", "doctor", "--json", "--require-existing-daemon"],
            capture_output=True, timeout=15, creationflags=R.NO_WINDOW,
        )
        if result.returncode == 0:
            return True
        if not json.loads(result.stdout)["daemon"]["alive"]:
            return False
        if attempt == 0:
            time.sleep(2)
    raise RuntimeError("Harness is running but busy or disconnected. Check the existing upload tab.")


def prepare_browser():
    if not browser_ready():
        # A bare Chrome launch can expose the same port in interactive inspect mode.
        check = r"""
$daily = Get-CimInstance Win32_Process -Filter "Name='chrome.exe'" | Where-Object {
    $_.CommandLine -notmatch '--type=' -and $_.CommandLine -match 'ChromeDaily' -and
    $_.CommandLine -match '--remote-debugging-port=9222(\s|$)'
}
$target = [Environment]::GetEnvironmentVariable('BU_CDP_URL', 'User')
if (-not $daily -or $target -ne 'http://127.0.0.1:9222') { exit 1 }
"""
        if subprocess.run(["powershell.exe", "-NoProfile", "-Command", check],
                          timeout=15, creationflags=R.NO_WINDOW).returncode:
            raise RuntimeError("No active harness. Open Chrome with the configured ChromeDaily shortcut first.")
        os.environ.setdefault("BU_CDP_URL", "http://127.0.0.1:9222")
        if os.environ["BU_CDP_URL"] != "http://127.0.0.1:9222" or os.environ.get("BU_CDP_WS"):
            raise RuntimeError("Unexpected browser target. Check the release environment.")
        subprocess.run(["browser-harness"], input="pass\n", text=True, timeout=45,
                       check=True, creationflags=R.NO_WINDOW)
        if not browser_ready():
            raise RuntimeError("ChromeDaily is not connected.")
    # Do not start a new browser connection in the middle of an upload.
    os.environ["BH_REQUIRE_EXISTING_DAEMON"] = "1"


def call(code, url=None, background=False):
    body = f"goto({(url or home)!r})\ntime.sleep({7 if background else 3})\n" + code
    source = head + "\n_this_tab = new_tab()\ntry:\n" + textwrap.indent(body, "    ") + "\nfinally:\n    close_tab(_this_tab)\n"
    args = dict(text=True, encoding="utf-8", errors="replace", creationflags=R.NO_WINDOW)
    if background:
        log = open(work / f"{drive}-transfer.log", "w", encoding="utf-8")
        proc = subprocess.Popen(["browser-harness"], stdin=subprocess.PIPE, stdout=log, stderr=log, **args)
        proc.stdin.write(source)
        proc.stdin.close()
        return proc
    result = subprocess.run(["browser-harness"], input=source, capture_output=True, timeout=240, **args)
    for line in result.stdout.splitlines():
        if line.startswith("RESULT:"):
            return json.loads(line[7:])
    message = result.stdout + result.stderr
    (work / f"{drive}-error.log").write_text(message, encoding="utf-8")
    raise RuntimeError("No listing returned. Inspect local browser log before continuing.")


COMMON = """
def rows(loc):
    # Quark may shift the page boundary during an asynchronous move.
    for attempt in range(3):
        items = ls(loc)
        entries = {e['name']: dict(id=str(e['fid']), loc=e.get('path',e['fid']), dir=e['dir'], size=e['size']) for e in items}
        if len(entries) == len(items):
            return entries
        if attempt < 2:
            time.sleep(2)
    raise RuntimeError('Duplicate remote name after three listings')

def sub(parent, name):
    entry = rows(parent).get(name)
    if not entry:
        if quark: mkdir(parent, name)
        else: mkdir(token(), parent.rstrip('/') + '/' + name)
        for _ in range(15):
            time.sleep(1)
            entry = rows(parent).get(name)
            if entry: break
    assert entry and entry['dir']
    return entry['loc']

def move_files(entries, dest):
    locs = [e['loc'] for e in entries]
    for i in range(0, len(locs), 50):
        chunk = locs[i:i+50]
        if quark: mv(chunk, dest)
        else: mv(token(), chunk, dest)

def folders():
    root = rows(public_root)
    found = {}
    for k in old_names:
        keys = [n for n in (old_names[k], new_names[k]) if n in root]
        assert len(keys)==1, (k,keys)
        n = keys[0]
        found[k] = dict(root[n], name=n)
    return found

def state():
    dirs = folders()
    return dict(dirs=dirs, public={k:rows(d['loc']) for k,d in dirs.items()},
                incoming=rows(incoming), previous=rows(previous))
"""


def inspect():
    res = call(f"""
dirs = folders()
assert all(dirs[k]['name']==old_names[k] for k in dirs)
done(dict(dirs=dirs, public={{k:rows(d['loc']) for k,d in dirs.items()}}))
""")
    archive = Path(R.DESK) / "OLD" / ("v" + old)
    previous_root = archive if (archive / R.sb_names(old)["min_cn"]).is_file() else Path(R.DESK)
    old_sizes = sizes(packages(previous_root, old))
    for k in res["public"]:
        assert matches(res["public"][k],old_sizes[k]), f"Unexpected V{old} public files: {k}"
    private = f"TLD-V{version}-{time.strftime('%Y%m%d-%H%M%S')}-private"
    locs = call(f"""
priv = sub({account!r},{private!r})
inc, prev = sub(priv, 'incoming'), sub(priv, 'previous')
assert not rows(prev)
done(dict(priv=priv,incoming=inc,previous=prev))
""")
    res.update(locs, private=private)
    save("before", res)
    print(drive, "V"+old, "verified", [len(t) for t in res["public"].values()], "private folders ready")

def stage():
    expected = flat(sizes(files))
    pending = {p.name:str(p) for group in files.values() for p in group}
    assert len(pending)==sum(map(len,files.values()))
    have = call("done(rows(incoming))")
    assert all(n in expected and r["size"]==expected[n] for n,r in have.items()), "unexpected staged file"
    paths = [p for n,p in pending.items() if n not in have]
    if paths:
        url = (home + "/" + before["priv"] + "-" + before["private"] + "/" + before["incoming"] + "-incoming"
               if quark else home + "#/index?category=all&path=" + quote(before["incoming"]))
        flag = work / f"{drive}-upload.done"
        if flag.exists():
            raise RuntimeError(f"Archive {flag} after the previous upload tab closes, then resume.")
        proc = call(f"""
import os
from urllib.parse import unquote
assert {before['incoming']!r} in unquote(eval_js('location.href'))
print('Upload tab:', _this_tab, flush=True)
upload({selector!r}, {paths!r})
for _ in range(3600):
    if os.path.exists({str(flag)!r}): break
    time.sleep(3)
""", url=url, background=True)
        print(drive, "queued", len(paths), "in private incoming", flush=True)
        stagnant = 0
        while stagnant < 12:
            time.sleep(22)
            if proc.poll() is not None:
                raise RuntimeError("Upload connection closed. Check status and the upload tab before resuming.")
            try:
                current = call("done(rows(incoming))")
            except (RuntimeError, subprocess.TimeoutExpired):
                if not browser_ready():
                    raise RuntimeError("Browser disconnected. Check status before resuming.") from None
                stagnant += 1
                print("Listing unavailable, retrying", flush=True)
                continue
            assert all(n in expected and r["size"]==expected[n] for n,r in current.items()), "unexpected staged files"
            stagnant = stagnant+1 if len(current)==len(have) else 0
            have = current
            print(drive, time.strftime("%H:%M:%S"), len(have), "/", len(expected), flush=True)
            if matches(have,expected): break
        if not matches(have, expected):
            raise RuntimeError("Upload not verified. Check status and the existing tab before resuming.")
        flag.touch()
        proc.wait(timeout=30)
    assert matches(have,expected)
    save("staged", have)
    print(drive, "verified", len(have), "staged files", sum(expected.values()), "bytes")


def verify(state, staged):
    for k,group in sizes(files).items():
        rows = state["public"][k]
        assert matches(rows,group), k
        assert state["dirs"][k]["name"]==new_names[k] and state["dirs"][k]["id"]==before["dirs"][k]["id"]
        assert all(r["id"]==staged[n]["id"] for n,r in rows.items()), k
    old_rows = flat(before["public"])
    assert not state["incoming"] and set(state["previous"])==set(old_rows)
    assert all(r["id"]==old_rows[n]["id"] and r["size"]==old_rows[n]["size"] for n,r in state["previous"].items())
    save("published", state)
    print(drive, "published and verified", [len(v) for v in state["public"].values()], "private backup",len(old_rows))


def promote(staged):
    assert matches(staged,flat(sizes(files)))
    result = call(f"""
original={before['public']!r}
original_dirs={before['dirs']!r}
staged={staged!r}
wanted={ {k:[f.name for f in v] for k,v in files.items()}!r}
s=state()
assert all(s['dirs'][k]['id']==original_dirs[k]['id'] for k in original_dirs)
for k in wanted:
    old=original[k]
    for n,r in s['public'][k].items():
        assert (n in old and r['id']==old[n]['id']) or (n in wanted[k] and r['id']==staged[n]['id'])
    for data,source in ((old,s['previous']),({{n:staged[n] for n in wanted[k]}},s['incoming'])):
        for n,r in data.items():
            assert sum(group.get(n,{{}}).get('id')==r['id'] for group in (s['public'][k],source))==1, (k,n)
assert set(s['incoming'])<=set(staged)
assert set(s['previous'])<=set(n for old in original.values() for n in old)
for k in wanted:
    dest=s['dirs'][k]['loc']
    old=[r for n,r in s['public'][k].items() if r['id']==original[k].get(n,{{}}).get('id')]
    if old:
        move_files(old, previous)
        for _ in range(30):
            if not (set(r['id'] for r in rows(dest).values()) & set(r['id'] for r in old)): break
            time.sleep(1)
        else: raise RuntimeError('Old files still moving')
    move_files([s['incoming'][n] for n in wanted[k] if n in s['incoming']], dest)
    for _ in range(35):
        actual=rows(dest)
        if set(actual)==set(wanted[k]) and all(r['id']==staged[n]['id'] and r['size']==staged[n]['size'] for n,r in actual.items()): break
        time.sleep(1)
    else: raise RuntimeError('New files still moving')
    if s['dirs'][k]['name']!=new_names[k]:
        if quark: rename(dest,new_names[k])
        else: rename(token(),dest,new_names[k])
time.sleep(3)
done(state())
""")
    verify(result,staged)


if __name__ == "__main__":
    parser=argparse.ArgumentParser(description=__doc__)
    parser.add_argument("work",type=Path)
    parser.add_argument("drive",choices=["quark","baidu"])
    parser.add_argument("old")
    parser.add_argument("action",choices=["inspect","stage","promote","verify","status"])
    args=parser.parse_args()
    drive,old,work=args.drive,args.old,args.work.resolve(strict=True)
    version=R.sb_version()
    assert old!=version
    quark=drive=="quark"
    account="0" if quark else "/"
    home="https://pan.quark.cn/list#/list/all" if quark else "https://pan.baidu.com/disk/main"
    selector="#ListHeader-file" if quark else "input[name=html5uploader]"
    old_names={k:v[1] for k,v in R.net_folders(old).items()}
    new_names={k:v[1] for k,v in R.net_folders(version).items()}
    head=Path(__file__).with_name("bh_"+drive+".py").read_text(encoding="utf-8")
    prepare_browser()
    head+=f"\nquark={quark!r}\nold_names={old_names!r}\nnew_names={new_names!r}\npublic_root={repr(R.NET_ROOT) if quark else 'ROOT'}\n"+COMMON
    if args.action=="inspect":
        assert not (work / f"{drive}-before.json").exists()
        inspect()
    else:
        before=load("before")
        head+=f"\nincoming={before['incoming']!r}\nprevious={before['previous']!r}\n"
        files=packages(work/"desktop",version)
        if args.action=="stage": stage()
        elif args.action=="promote": promote(load("staged"))
        elif args.action=="verify": verify(call("done(state())"),load("staged"))
        else:
            s=call("done(state())")
            print("public", [len(g) for g in s["public"].values()], "staged",len(s["incoming"]),"backed up",len(s["previous"]))

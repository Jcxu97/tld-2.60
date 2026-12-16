"""Pack an isolated, prefiltered sandbox release. No game or live Desktop writes."""
import argparse
import json
from pathlib import Path
import re
import shutil
import zipfile

import release as R


def strip_build_path(dll):
    data = dll.read_bytes()
    # CodeView stores an absolute PDB path after the RSDS header. Keep just the filename.
    match = re.search(rb"RSDS.{20}([A-Za-z]:[\\/][^\0]+\.pdb)\0", data, re.S | re.I)
    if match and any(s in match[1].lower() for s in (b"82077", b"tld--2.55", b"gamework")):
        name = re.split(rb"[\\/]", match[1])[-1]
        dll.write_bytes(data[:match.start(1)] + name.ljust(len(match[1]), b"\0") + data[match.end(1):])


def copy_wolf_scarf(source, destination):
    # The scarf occupies Head/Base. A fixed depth of 53 draws over Head/Mid (42).
    # Zero lets ModComponent select the normal depth for the equipped slot.
    with zipfile.ZipFile(source) as src, zipfile.ZipFile(destination, "w") as dst:
        for entry in src.infolist():
            data = src.read(entry)
            if entry.filename == "auto-mapped/wolfscarf.json":
                item = json.loads(data)
                clothing = item["ModClothingComponent"]
                if clothing["Region"] == "Head" and clothing["MaxLayer"] == "Base" and clothing.get("DrawLayer") == 53:
                    clothing["DrawLayer"] = 0
                    data = json.dumps(item, ensure_ascii=False, indent=2).encode("utf-8")
            dst.writestr(entry, data)


def prepare(work):
    src = work / "build"
    files = [src / "TLD/TldHacks.dll", src / "fixed/ModSettings.dll", src / "RR/RarityRework.dll"]
    for dll in files:
        strip_build_path(dll)
    for folder in ("sb_min", "sb_full", "ultimate"):
        stage = work / "stage" / folder
        mods = stage / "Mods"
        for dll in files[:2 if folder == "sb_min" else 3]:
            assert (mods / dll.name).is_file(), dll.name
            shutil.copy2(dll, mods)
        assert (mods / "RarityRework.dll").exists() == (folder != "sb_min")
        for entry in stage.rglob("*"):
            if entry.name in {"ModData", "TldHacks.json", "RarityRework.json", "TldHacks_Transitions.txt",
                              "DlcUnlock.dll", "PerfectPlacement.poses.txt", "ItemPickerCustomList.txt",
                              "_disabled", "ItemPicker.json"} or entry.suffix.lower() in {".pdb", ".log", ".bak"}:
                raise ValueError(f"Unexpected private file: {entry}")
        if folder != "sb_min":
            assert f"V{R.sb_version()} " in (stage / "使用说明.txt").read_text(encoding="utf-8-sig").splitlines()[0]
    scarf = work / "stage/ultimate/Mods/WolfskinScarf.modcomponent"
    if scarf.exists():
        fixed = work / "build/fixed" / scarf.name
        copy_wolf_scarf(scarf, fixed)
        with zipfile.ZipFile(fixed) as z:
            assert z.testzip() is None
            assert json.loads(z.read("auto-mapped/wolfscarf.json"))["ModClothingComponent"]["DrawLayer"] == 0
        shutil.copy2(fixed, scarf)


def ultimate(work):
    stage = work / "stage/ultimate"
    out = work / "desktop" / f"V{R.sb_version()}终极版_我自己在用的全部mods"
    out.mkdir(exist_ok=True)
    if any(out.iterdir()):
        raise FileExistsError(out)
    items = ["MelonLoader", "Mods", "Plugins", "UserData", "UserLibs", "winhttp.dll", "使用说明.txt"]
    assert set(items) == {p.name for p in stage.iterdir()}
    archive = str(work / "ultimate.bin")
    R.run([R.BZ, "c", "-fmt:7z", "-l:9", f"-p:{R.PW}", archive] + items, cwd=str(stage))
    vols = R.split(archive, str(out), "终极版材质包备份")
    shutil.copy2(stage / "使用说明.txt", out / "终极版_安装说明.txt")
    R.verify_7z(archive, str(stage), "", vols)
    print("Verified Ultimate:", len(vols), "volumes plus readme", flush=True)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("work", type=Path)
    parser.add_argument("step", choices=["prepare", "sb", "ultimate"])
    args = parser.parse_args()
    work = args.work.resolve(strict=True)
    if work == Path(R.DESK).resolve() or work == Path(R.GAME).resolve():
        raise ValueError("Use an isolated work folder")
    R.DESK = str(work / "desktop")
    R.STAGE = str(work / "stage")
    if args.step == "prepare":
        (work / "desktop").mkdir()
        prepare(work)
    elif args.step == "sb":
        assert not any(Path(R.DESK).glob("TldHacks*"))
        R.pack_sb(str(work / "build/TLD/TldHacks.dll"))
    else:
        ultimate(work)


if __name__ == "__main__":
    main()

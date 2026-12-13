"""Build the three sandbox installers from the prepared release staging folders."""
import argparse
import json
import re
import shutil
import subprocess
import tempfile
import zipfile
from pathlib import Path

from release import STAGE, sb_version


ROOT_ITEMS = ("Mods", "MelonLoader", "UserData", "Plugins", "UserLibs", "winhttp.dll")
EDITIONS = {"Minimal": "sb_min", "Full": "sb_full", "Ultimate": "ultimate"}
LAUNCHER = r"""@echo off
setlocal
set "TLD_INSTALLER=%~f0"
set "TLD_INSTALL_EDITION=@EDITION@"
set "TLD_GAME_DIR=%~1"
powershell.exe -NoProfile -Command "$t=[IO.File]::ReadAllText($env:TLD_INSTALLER); & ([scriptblock]::Create($t.Substring($t.IndexOf('#'+'INSTALL_BEGIN'))))"
set "result=%ERRORLEVEL%"
pause
exit /b %result%
#INSTALL_BEGIN
"""


def installer_bat(edition, package):
    script = Path(__file__).with_name("install-offline.ps1").read_text(encoding="utf-8")
    return (LAUNCHER.replace("@EDITION@", edition) + script.replace("@PACKAGE@", package)).replace("\n", "\r\n").encode("utf-8")


def strip_build_path(dll):
    data = dll.read_bytes()
    # CodeView stores an absolute PDB path after the RSDS header. Keep just the filename.
    match = re.search(rb"RSDS.{20}([A-Za-z]:[\\/][^\0]+\.pdb)\0", data, re.S | re.I)
    if match and any(s in match[1].lower() for s in (b"82077", b"tld--2.55", b"gamework")):
        name = re.split(rb"[\\/]", match[1])[-1]
        dll.write_bytes(data[:match.start(1)] + name.ljust(len(match[1]), b"\0") + data[match.end(1):])


def build(edition, args):
    version = sb_version()
    name = f"TLD-v{version}_{edition}"
    output = args.output / edition
    output.mkdir()
    stage = Path(STAGE) / EDITIONS[edition]
    with tempfile.TemporaryDirectory(dir=args.output, prefix=edition + "-") as folder:
        work = Path(folder)
        game = work / "game"
        game.mkdir()
        skip = shutil.ignore_patterns("ModData", "DlcUnlock.dll", "*.log", "*.pdb", "_disabled", "TLDev",
                                      "TldHacks.json", "ItemPicker.json", "RarityRework.json", "ItemRarities.json",
                                      "MapManager.json", "ItemPickerCustomList.txt", "PerfectPlacement.poses.txt",
                                      "catalog.portable.json", "cpp2il_out")

        def exclusions(folder, names):
            ignored = skip(folder, names)
            rel = Path(folder).relative_to(stage)
            if rel == Path("Mods"):
                ignored.add("FoodsByCalorieWaltz")
                ignored.update(n for n in names if n.startswith("NAudio") and (stage / "UserLibs" / n).is_file())
            if rel in (Path("Plugins"), Path("UserData")):
                ignored.add(rel.name)
            return ignored

        for item in ROOT_ITEMS:
            src = stage / item
            if src.is_dir():
                shutil.copytree(src, game / item, ignore=exclusions)
            elif src.is_file():
                shutil.copyfile(src, game / item)
        shutil.copyfile(args.tldhacks, game / "Mods" / "TldHacks.dll")
        mods = game / "Mods"
        for mod_name in ("ModComponent", "ComplexLogger", "SaveManager", "CoastalFulmar", "AfflictionsAndBuffs", "TraderMoving", "HutDoorTorch"):
            dll = mods / (mod_name + ".dll")
            if dll.exists():
                shutil.copyfile(args.fixed / dll.name, dll)
        if edition == "Full":
            # Only these recipes depend on WildFire. Preserve the original translations and item definitions.
            toolbox = "AHandyToolbox.modcomponent"
            with zipfile.ZipFile(stage / "Mods" / toolbox) as src, zipfile.ZipFile(mods / toolbox, "w") as dst:
                for entry in src.infolist():
                    if entry.filename not in ("blueprints/recycledglass.json", "blueprints/battery9v.json"):
                        dst.writestr(entry, src.read(entry))
        plugins = game / "Plugins"
        plugins.mkdir(exist_ok=True)
        shutil.copyfile(args.harmonycache, plugins / "HarmonyCache.dll")
        if edition != "Minimal":
            shutil.copyfile(args.rarity, game / "Mods" / "RarityRework.dll")
        if edition == "Ultimate":
            shutil.copyfile(args.development, mods / "TheLongDevelopment.dll")
            shutil.copyfile(args.offline, mods / "TheLongDevelopmentOffline.dll")
            content = mods / "TLDev"
            content.mkdir()
            release_path = args.content / "release.info"
            release = json.loads(release_path.read_text(encoding="utf-8-sig"))
            if not release["BuildString"].startswith("MIRED REMNANTS 2.55.1 "):
                raise ValueError(f"Unexpected Development release: {release['BuildString']}")
            for filename in release["Files"]:
                shutil.copyfile(args.content / filename, content / filename)
            shutil.copyfile(release_path, content / release_path.name)
        for folder in (mods, plugins, game / "UserLibs"):
            for dll in folder.glob("*.dll"):
                strip_build_path(dll)
        loader = game / "UserData" / "Loader.cfg"
        loader.parent.mkdir(exist_ok=True)
        cfg = loader.read_text(encoding="utf-8-sig") if loader.exists() else ""
        if re.search(r"^force_offline_generation\s*=.*$", cfg, re.M):
            cfg = re.sub(r"^force_offline_generation\s*=.*$", "force_offline_generation = true", cfg, flags=re.M)
        elif "[unityengine]" in cfg:
            cfg = cfg.replace("[unityengine]", "[unityengine]\nforce_offline_generation = true", 1)
        else:
            cfg += "\n[unityengine]\nforce_offline_generation = true\n"
        loader.write_text(cfg, encoding="utf-8")

        payload = (output if edition == "Ultimate" else work) / (name + ".7z")
        volumes = ["-v512m"] if edition == "Ultimate" else []
        subprocess.run(
            [str(args.sevenzip), "a", "-t7z", "-mx=3", "-mmt=8", "-bso0", "-bsp0",
             *volumes, str(payload), *(item for item in ROOT_ITEMS if (game / item).exists())],
            cwd=game, check=True,
        )
        readme = (
            f"TldHacks V{version} | {edition}\r\n"
            "适用游戏：Steam Windows x64 版《漫漫长夜》2.61，沙盒模式。\r\n"
            "解压安装 ZIP 后双击「TLD一键安装.bat」，装完从 Steam 启动。\r\n"
            "终极版先把所有 .7z 分卷下齐，放在解压出的安装文件夹旁边。\r\n"
            ".NET 6 x64 缺失时安装器会用包里的微软离线运行库补装。已安装则跳过。\r\n"
            "安装器备份旧模组，保留 ModData、修改器设置及传送记录、稀有度与自动拾取设置和摆放记录。其他模组请从备份按需恢复。DLC 由 Steam 管理。\r\n"
            "主页 → 一次性操作 → 消除气味，持续 60 秒，切换场景后结束。\r\n"
            + ("完整版不含 WildFire，未提供回收玻璃和 9V 电池两张配方。\r\n" if edition == "Full" else "")
        )
        with zipfile.ZipFile(output / (name + "_一键安装.zip"), "w", allowZip64=True) as z:
            z.writestr("TLD一键安装.bat", installer_bat(edition, payload.name + (".001" if volumes else "")))
            z.writestr("先看_安装说明.txt", readme.encode("utf-8-sig"))
            z.write(args.runtime, arcname=args.runtime.name)
            z.write(args.sevenzip, arcname="7zr.exe")
            if not volumes:
                z.write(payload, arcname=payload.name)
    print(edition, [(p.name, p.stat().st_size) for p in sorted(output.iterdir())], flush=True)


if __name__ == "__main__":
    p = argparse.ArgumentParser(description=__doc__)
    for key in ("output", "runtime", "sevenzip", "tldhacks", "rarity", "development", "offline", "harmonycache", "content", "fixed"):
        p.add_argument("--" + key, type=lambda s: Path(s).resolve(), required=True)
    p.add_argument("--edition", nargs="+", choices=EDITIONS, default=list(EDITIONS))
    args = p.parse_args()
    args.output.mkdir(parents=True, exist_ok=True)
    for edition in args.edition:
        build(edition, args)

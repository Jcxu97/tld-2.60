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


def installer_bat(edition):
    script = Path(__file__).with_name("install-offline.ps1").read_text(encoding="utf-8")
    return (LAUNCHER.replace("@EDITION@", edition) + script).replace("\n", "\r\n").encode("utf-8")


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
        exclusions = shutil.ignore_patterns("ModData", "DlcUnlock.dll", "*.log", "*.pdb", "_disabled", "TLDev")
        for item in ROOT_ITEMS:
            src = stage / item
            if src.is_dir():
                shutil.copytree(src, game / item, ignore=exclusions)
            elif src.is_file():
                shutil.copyfile(src, game / item)
        shutil.copyfile(args.tldhacks, game / "Mods" / "TldHacks.dll")
        plugins = game / "Plugins"
        plugins.mkdir(exist_ok=True)
        shutil.copyfile(args.harmonycache, plugins / "HarmonyCache.dll")
        if edition != "Minimal":
            shutil.copyfile(args.rarity, game / "Mods" / "RarityRework.dll")
        if edition == "Ultimate":
            mods = game / "Mods"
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
            "新版会备份原有模组并保留已有 ModData。DLC 由 Steam 管理。\r\n"
        )
        with zipfile.ZipFile(output / (name + "_一键安装.zip"), "w", allowZip64=True) as z:
            z.writestr("TLD一键安装.bat", installer_bat(edition))
            z.writestr("先看_安装说明.txt", readme.encode("utf-8-sig"))
            z.write(args.runtime, arcname=args.runtime.name)
            z.write(args.sevenzip, arcname="7zr.exe")
            if not volumes:
                z.write(payload, arcname=payload.name)
    print(edition, [(p.name, p.stat().st_size) for p in sorted(output.iterdir())], flush=True)


if __name__ == "__main__":
    p = argparse.ArgumentParser(description=__doc__)
    for key in ("output", "runtime", "sevenzip", "tldhacks", "rarity", "development", "offline", "harmonycache", "content"):
        p.add_argument("--" + key, type=lambda s: Path(s).resolve(), required=True)
    p.add_argument("--edition", nargs="+", choices=EDITIONS, default=list(EDITIONS))
    args = p.parse_args()
    args.output.mkdir(parents=True, exist_ok=True)
    for edition in args.edition:
        build(edition, args)

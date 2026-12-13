"""Generate V14 sandbox notes from the local V13.3 documents. No remote changes."""
import re
import sys
from pathlib import Path

source, out = map(Path, sys.argv[1:])
out.mkdir(parents=True, exist_ok=True)
scent = "在「主页 → 一次性操作」点「消除气味」，人物气味归零 60 秒。再点一次重新计时，读档或切换场景会提前结束。背包里的生肉、鱼等物品不变，结束后按当时携带的物品重新计算。存档修改页也有这个按钮。"
backup = "关闭游戏，重新运行对应档位的一键安装器。不要直接删除 Mods 文件夹。手动重装前先备份游戏存档、Mods\\ModData 和个人设置。随机词条等模组数据存在 Mods\\ModData 里，原版存档不能替代它。"
keep = "安装器备份旧模组，保留 Mods\\ModData、TldHacks 设置和快捷键、传送记录、稀有度设置、自动拾取设置和清单、摆放记录。其他模组和设置请从游戏目录下的「_旧版mod备份」按需恢复。"
update = "V14 只适用 Steam Windows x64 沙盒版 2.61（191146 S）。最小版、完整版各用自己的安装 ZIP。终极版要使用 V14 的安装器和全部 8 个新分卷（.001 至 .008），不要混用旧版分卷。安装器会检查游戏版本，缺少 .NET 6 x64 时用包内运行库补装。"
stack = "开启「合并取最高」后，美洲狮生皮和风干皮进背包时各自合堆，风干进度不同的皮分开存放。关闭后恢复游戏原有的耐久差限制。"
maps = "清理只隐藏现有图标，重新放入物品或关闭清理后再打开地图，图标会恢复。已标记且采空的虎鲸和未调查的动物尸体也能隐藏。"
recipes = "完整版不含 WildFire，缺少原料的回收玻璃和 9V 电池配方只在终极版提供。"
picker = "最小版和完整版不含 ItemPicker，只有终极版提供自动拾取。"


def transform(name, doc):
    if name.startswith("10_"):
        heading = "## 沙盒版 V13.3"
        return doc.replace(heading, "## 沙盒版 V14\n\n" + scent + "\n\n" + maps + stack
                           + "药品按档位和词条分堆，换附件时保留所选装备的耐久和词条。\n\n"
                           + update + keep + recipes + "\n\n" + heading, 1)
    doc = re.sub(r"^2026-12-13 同版本更新。.*$", update, doc, flags=re.M)
    doc = re.sub(r"^如果拿不准手上的文件是哪份.*\n\n", "", doc, flags=re.M)
    doc = doc.replace("## V13.3（2026-12-13 同版本更新）", "## V14")
    doc = doc.replace("2026-12-13 更新的 V13.3", "V14").replace("旧 V13.3 请", "旧版请")
    doc = doc.replace("V13.3", "V14").replace("TLD-v13.3_", "TLD-v14_")
    doc = doc.replace("安装器会备份旧模组，保留已有 ModData。", keep)
    doc = doc.replace("美洲狮生皮和风干皮进背包时各自合堆，同一堆的状态按其中最高的一张算。", stack)
    doc = doc.replace("没搜过的尸体、还有东西的容器和没拆的树枝继续显示。", "没搜过的尸体、还有东西的容器和没拆的树枝继续显示。" + maps)
    if name.startswith("00_"):
        doc = doc.replace("| 死了以后火堆少了", "| 怎么消除生肉和鱼的气味 | " + scent + " |\n| 死了以后火堆少了")
    elif name.startswith("02_"):
        doc = doc.replace("包里带的是群主自己的设置，按自己习惯重新设一遍。", "初装使用修改器默认值，重装会保留已有设置。")
        doc = re.sub(r"^直接用 V14 一键安装器。.*$", lambda _: backup, doc, flags=re.M)
    elif name.startswith("04_"):
        doc = doc.replace("# 默认键位表\n", "# 默认键位表\n\n消除气味没有默认快捷键。" + scent + "\n", 1)
    elif name.startswith("06_"):
        doc = doc.replace("## 主页\n", "## 主页\n\n" + scent + "\n", 1)
        doc = doc.replace("一次性操作。清除所有负面", "一次性操作。消除气味、清除所有负面")
        doc = doc.replace("UI 堆叠、不捡丢物。", "UI 堆叠、不捡丢物。" + stack)
        doc = doc.replace("尸体上地图、采完图标消失。", "尸体上地图、采完图标消失。" + maps)
    elif name.startswith("07_"):
        doc = doc.replace("包里有哪些 mod 按 V12.8 的三个包实际清点（2026-11-15）。", "下表按功能和前置库分别统计。")
        doc = doc.replace("19 个，另有 1 个默认停用的 ItemPicker", "19 个").replace("27 个，算上 ItemPicker 28 个", "27 个")
        doc = doc.replace("ItemPicker 自动拾取放在 Mods\\_disabled 里，默认不加载。", picker + recipes)
        doc = doc.replace("完整版里默认停用，放在 Mods\\_disabled 里，想用就挪回 Mods。", "完整版不含此模组。")
        doc = re.sub(r"^终极版 Mods 里还有几个文件不算 mod。.*$", "终极版的 NAudio 声音库放在 UserLibs，供 NorthernLightsBroadcast 使用。DLC 由 Steam 管理。", doc, flags=re.M)
        doc = doc.replace("档位不同的不合并。", "档位或词条数值不同的不合并。")
    elif name.startswith("08_"):
        doc = re.sub(r"^配置删过了、脚本跑过了.*$", lambda _: backup + "存档位置见 09。", doc, flags=re.M)
    elif name.startswith("09_"):
        doc = re.sub(r"^存档不在游戏目录里，也不在 Mods 里。.*$", lambda _: backup, doc, flags=re.M)
    elif name == "28_模组玩法_完整版.md":
        doc = doc.replace("ItemPicker 两个包都不带设置文件，都是默认值。", picker)
        doc = doc.replace("完整版默认停用（在 Mods\\_disabled 里，挪回 Mods 才用），终极版直接启用。两个包都是它自己的默认设置。", picker + "首次安装使用默认设置。")
    elif name == "缺口清单.md":
        doc = re.sub(r"^07 说 ItemPicker.*$", picker, doc, flags=re.M)
    return doc


for path in source.glob("*.md"):
    if path.name[:3] in ("00_", "01_", "02_", "04_", "06_", "07_", "08_", "09_", "10_") or path.name in ("28_模组玩法_完整版.md", "缺口清单.md"):
        data = path.read_bytes()
        text = transform(path.name, data.decode("utf-8").replace("\r\n", "\n"))
        (out / path.name).write_bytes(text.replace("\n", "\r\n" if b"\r\n" in data else "\n").encode("utf-8"))

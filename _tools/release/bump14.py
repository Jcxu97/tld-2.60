"""Update the two local staging notes from their last V13.2 headings."""
import re
from pathlib import Path

stage = Path(__file__).resolve().parents[2] / "_work/release/staging"
changes = """【V14 有哪些变化】
主页的一次性操作新增消除气味，持续 60 秒，读档或切换场景后结束。
地图清理只隐藏图标。不同词条的药品分堆，装卸附件保留所选装备的耐久和词条。
"""
steps = """【安装】
只适用 Steam Windows x64 2.61（191146 S）。关闭游戏，解压本档一键安装 ZIP，双击 TLD一键安装.bat。
安装器会备份旧模组，保留 Mods\\ModData、修改器设置、传送记录、稀有度与自动拾取设置和摆放记录。
其他模组和设置请从「_旧版mod备份」按需恢复。缺少 .NET 6 x64 时安装器用随包运行库补装。
装完从 Steam 启动，进存档后按 Tab 打开菜单。

"""
for edition in ("sb_full", "ultimate"):
    path = stage / edition / "使用说明.txt"
    raw = path.read_bytes()
    doc = raw.decode("utf-8").replace("\r\n", "\n")
    assert "TldHacks V13.2 " in doc.splitlines()[0]
    doc = doc.replace("TldHacks V13.2 ", "TldHacks V14 ", 1).replace("AKUL\nV13.2", "AKUL\nV14")
    if edition == "sb_full":
        doc = doc[:doc.index("【装完第一件事】")] + steps + doc[doc.index("【内容】"):]
        doc = doc.replace("34 个独立 mod, V13.2", "34 个独立 mod, V14").replace("更多地堡 v1.5:", "更多地堡 v1.5.1:")
        doc = re.sub(r"^   \* ItemPicker .*?\n +想用就挪回.*$", "   * ItemPicker 仅终极版提供。完整版不含 WildFire，未提供回收玻璃和 9V 电池配方。", doc, flags=re.M)
    else:
        doc = doc[:doc.index("【装之前】")] + "将 V14 的 .001 至 .008 全部放在解压后的安装文件夹旁边，不要混入旧分卷。\n" + steps + doc[doc.index("【游戏根目录在哪】"):]
    doc = doc.replace("【V13.2 有哪些变化】", changes + "\n【V13.2 有哪些变化】", 1)
    path.write_bytes(doc.replace("\n", "\r\n" if b"\r\n" in raw else "\n").encode("utf-8"))

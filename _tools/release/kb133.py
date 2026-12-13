"""Prepare the six V13.3 knowledge base documents without editing the live source."""
import re
import sys
from datetime import date
from pathlib import Path

source, out = (Path(arg).resolve() for arg in sys.argv[1:3])
volumes = int(sys.argv[3])
out.mkdir(parents=True, exist_ok=True)

intro = "当前沙盒版：TldHacks V13.3，适用 Steam Windows x64 版《漫漫长夜》2.61。"
rarity = "完整版和终极版带 RarityRework 1.3.4。服装拓展给鞋子装卸冰爪、给裤子装卸工具带、给驼鹿皮包装卸刀鞘时，新装备会继承原装备的词条。"
development = "TheLongDevelopment 是终极版的额外地图和材质模块。V13.3 带 2.55.1 的完整资源，从本地加载，启动时不用更新 Development，也不用代理。"
ultimate_access = f"两盘公开的终极版目录仅保留 {volumes} 个分卷。一键安装器属于付费内容，获取方式请私聊群主。"
protection_help = "遇到 Windows 安全中心拦截时，查看「保护历史」里的文件名和检测名，发给群主确认具体是哪一份补丁。"
hut_door_torch = "HutDoorTorch 钓鱼小屋门和壁挂火把都在同一个模组里。V13.3 终极版已带适配游戏 2.61 的 1.0.1，无需另外更新。"
upgrade = (
    "下载对应档位的 V13.3，解压一键安装 ZIP，双击 TLD一键安装.bat。"
    f"终极版安装 ZIP 需私聊群主获取，再把 .001 到 .{volumes:03d} 全部放齐。"
)
steps = (
    "游戏需要先从 Steam 安装。关闭游戏，解压对应的「一键安装.zip」，双击「TLD一键安装.bat」，装完从 Steam 启动。"
    "缺少 .NET 6 x64 时，安装器用包内的微软离线运行库补装；如弹出 Windows 管理员确认，点「是」。已安装就跳过。"
    "安装器会备份旧模组，保留已有 ModData。下载齐一档后，安装模组和首次启动不用再联网补模组依赖。安装器不修改 Windows 安全设置。DLC 由 Steam 管理。"
)
ultimate = (
    ultimate_access + "拿到一键安装 ZIP 后，"
    "把所有分卷放在同一目录，解压出的安装文件夹也放在这个目录里，然后双击里面的 BAT。不用手动解压分卷。"
)


def insert(doc, heading, content):
    assert heading in doc, heading
    return doc.replace(heading, content + "\n\n" + heading, 1)


def edit(name, transform):
    doc = (source / name).read_text(encoding="utf-8-sig")
    (out / name).write_text(transform(doc), encoding="utf-8")


def index(doc):
    doc = re.sub(r"^知识库更新日期：.*$", f"知识库更新日期：{date.today().isoformat()}。", doc, count=1, flags=re.M)
    doc = re.sub(r"^当前发布版本：.*$", intro + " " + development
        + "\n\n剧情 1 到 4 章包是 V1.7，第 5 章包是 V1.4，按 03 安装。沙盒版本历史见 10。", doc, count=1, flags=re.M)
    doc = doc.replace("默认按 V13.2 和游戏 2.61 回答。游戏 10 月 28 日更新以后旧包会报错，对方用的是 v9.9 或更早，先让他整包换 V13.2 再看。",
        "默认按 V13.3 和游戏 2.61 回答。沙盒旧包遇到启动报错或 Development 更新，先让群友换到对应档位的 V13.3。", 1)
    doc = doc.replace("下载最新的最小安装包，解压到游戏根目录覆盖即可", upgrade.rstrip("。"))
    doc = doc.replace("08 最上面一节，整包换 V13.2", "Steam 游戏是 2.61 时，按 02 重装对应档位的 V13.3，仍报错查 08。", 1)
    doc = doc.replace("| 解压要密码 | 01，密码 tld2026 |", "| 解压要密码 | V13.3 沙盒包无密码。老剧情分卷按 03，密码 tld2026。 |", 1)
    doc = doc.replace("| 装完进游戏没菜单 | 08 第一条 |", "| 装完进游戏没菜单 | 08 的「装完进游戏没有菜单」一节。 |", 1)
    doc = re.sub(r"，百度网盘「TLD HACK V2.61」放的是同样的东西（[^）]*）",
        "。百度网盘「TLD HACK V2.61」用群公告里的原分享。V13.3 最小包、完整版继续公开，终极版获取方式见 01", doc, count=1)
    doc = doc.replace("V13.2 里的 SCPlusFix++", "V13.3 里的 SCPlusFix++", 1)
    doc = re.sub(r"^\| (名字带 ？？？ .*?) \|.*$", r"| \1 | 见 07 的物品稀有度。V13.3 完整版、终极版和网盘单独版带 RarityRework 1.3.4，最小包不带。 |", doc, count=1, flags=re.M)
    doc = re.sub(r"^\| 包里有几个 mod、终极版比完整版多了啥 \|.*$", "| 包里有哪些 mod、终极版比完整版多了啥 | 见 07 的版本说明和整合模组清单。 |", doc, count=1, flags=re.M)
    doc = re.sub(r"^\| 终极版在哪下 \|.*$", f"| 终极版在哪下、怎么没有一键安装 | {ultimate_access} |", doc, flags=re.M)
    doc = re.sub(r"^7\. 远程安装和定制转私聊。.*$", "7. 安装先给 V13.3 一键安装步骤。只有群友想找人代装时，再让他私聊群主。", doc, flags=re.M)
    lines = (
        f"| Development 提示更新、要挂代理吗 | {development} 旧包请换 V13.3 终极版。 |\n"
        f"| 覆盖旧版、.NET、只用一键安装 | {steps} OLD 目录里的包不用下。 |\n"
        f"| 一键修复补丁被拦截、要关 Windows 安全中心吗 | {protection_help} |\n"
        f"| 钓鱼小屋门、壁挂火把要更新吗 | {hut_door_torch} |\n"
        f"| 衣服拆合后词条变了、读档词条变了 | {rarity} 如果只读档也会变，收集装备名及存读档步骤，见 08。 |"
    )
    return doc.replace("| 物品名字带颜色是啥 |", lines + "\n| 物品名字带颜色是啥 |", 1)


def downloads(doc):
    doc = re.sub(r"^10 月 28 日起只在这个文件夹更新.*$",
        "选网盘里标有 V13.3 的沙盒包。两个网盘的 V2.61 分享入口继续使用，OLD 和旧 V2.55 链接不用下载。",
        doc, count=1, flags=re.M)
    doc = doc.replace("按网盘上已发的版本写。", "V13.3 沙盒安装请按本页或 02，旧文档可查功能、按键和剧情。", 1)
    start = doc.index("## 解压密码")
    end = doc.index("## 包的种类和选哪个")
    doc = doc[:start] + "## 解压密码\n\nV13.3 沙盒安装包无密码。老剧情分卷沿用 tld2026，按 03 的步骤装。\n\n" + doc[end:]
    doc = doc.replace("想要群主同款。网盘里有 182 个分卷，装错了麻烦，推荐找群主远程安装", "想玩额外衣服、食物、地图和材质")
    start = doc.index("终极版在网盘 2_ 开头的文件夹里")
    end = doc.index("## 网盘里的文件", start)
    doc = doc[:start] + ultimate + "\n\n" + doc[end:]
    start = doc.index("网盘里的包为了过审改了后缀")
    end = doc.index("| 4_The Long dark", start)
    doc = doc[:start] + intro + "\n\n" + steps + "\n\n" + (
        "| 网盘位置 | 文件名 | 内容 | 怎么装 |\n"
        "|---|---|---|---|\n"
        "| 1_ 最小安装包 | TLD-v13.3_Minimal_一键安装.zip | 最小包 | 解压 ZIP，双击 BAT |\n"
        "| 1_ 完整版 | TLD-v13.3_Full_一键安装.zip | 完整版 | 解压 ZIP，双击 BAT |\n"
        f"| 2_ 终极版 | {volumes} 个 .7z 分卷 | 终极版模组文件 | 一键安装器为付费内容，获取方式请私聊群主 |\n"
    ) + doc[end:]
    doc = re.sub(r"^根目录只剩几样固定文件。.*$",
        "V13.3 的 .NET 6 x64 运行库已放进一键安装 ZIP，网盘根目录里的旧运行库不用另下。",
        doc, count=1, flags=re.M)
    doc = doc.replace("装 mod 前要先装它，装过就跳过", "旧剧情安装说明仍会用到，V13.3 沙盒版已经随包附带")
    start = doc.index("## 版本号")
    end = doc.index("## 视频教程", start)
    doc = doc[:start] + "## 版本号\n\n" + intro + "\n\n" + upgrade + "\n\n" + (
        "V13.3 整合包内置运行库和模组资源。完整版、终极版还有物品稀有度 1.3.4。历史改动见 10。\n\n"
    ) + doc[end:]
    doc = doc.replace("安装前先看安装教程视频，跟着视频装最省事。文字步骤见 02。", "旧视频可查玩法和操作。V13.3 沙盒安装步骤见 02。")
    doc = doc.replace("终极版只能远程安装。", "终极版可以按 02 的步骤一键安装。")
    return doc


def setup(doc):
    start = doc.index("沙盒就是生存模式。")
    end = doc.index("## 装完的目录长什么样")
    doc = doc[:start] + intro + "\n\n" + steps + "\n\n" + (
        "最小包与完整版只需要各自的一键安装 ZIP。终极版的安装器获取方式见下方。剧情模式看 03。"
        "\n\nSteam 游戏目录找不到时，右键库里的 The Long Dark，管理，浏览本地文件；装对后 winhttp.dll 和 tld.exe 同一层。"
        "\n\n进存档后按 Tab 打开菜单。"
    ) + "\n\n" + doc[end:]
    doc = doc.replace("← 新拖进来的", "← 一键安装器写入")
    doc = doc.replace("自己那份 MelonLoader 保留，只把 Mods 文件夹拿过去。版本要求是 MelonLoader 0.7.3。",
        "直接用 V13.3 一键安装器。它会备份原有的加载器和模组，安装这份包自带的 MelonLoader 和预生成文件，并保留 ModData。")
    doc = re.sub(r"^Steam 更新有可能覆盖掉 winhttp\.dll.*$", "Steam 更新后先确认游戏仍是 2.61。仍是 2.61 但菜单不出来时，按 08 排查，必要时重新运行同档的一键安装器。", doc, count=1, flags=re.M)
    start = doc.index("## 终极版")
    return doc[:start] + "## 终极版\n\n" + ultimate + "\n\n" + development + "\n"


def modlist(doc):
    doc = doc.replace("DlcUnlock.dll 是 DLC 补丁。", "V13.3 的 DLC 由 Steam 管理。", 1)
    doc = re.sub(r"^\| TheLongDevelopment \|.*$", f"| TheLongDevelopment | {development} |", doc, flags=re.M)
    doc = doc.replace("（182 个分卷，V12 起比以前大很多），推荐找群主远程安装", f"（网盘公开 {volumes} 个分卷，一键安装器的获取方式见 02）")
    doc = doc.replace("在完整版的基础上多了 61 个功能 mod 和 20 个物品包，加上前置一共 111 个。", "在完整版的基础上加入更多模组和物品。")
    doc = doc.replace("（182 个分卷）", f"（网盘公开 {volumes} 个分卷）")
    doc = doc.replace("装的时候推荐找群主远程。", "安装步骤见 02。")
    doc = doc.replace("现在是 1.3.3，https://www.nexusmods.com/thelongdark/mods/176 ，12 月 9 日晚重传的完整版、终极版和单独版 zip 也换成了 1.3.3，最小安装包不带它",
        "V13.3 完整版、终极版和网盘单独版已更新到 1.3.4，最小安装包不带它")
    return insert(doc, "## 每个包里有几个 mod", rarity + "\n\n" + hut_door_torch)


def troubleshooting(doc):
    doc = re.sub(r"^配置删过了、脚本跑过了.*$", "关闭游戏，重新运行对应档位的一键安装器。不要直接删除 Mods 文件夹。手动重装前先备份存档、Mods/ModData 和个人设置。存档位置见 09。", doc, flags=re.M)
    doc = doc.replace("去 01 里的新网盘链接下 V11，整包重新装一遍，装完跑一次禁用脚本", "确认 Steam 游戏是 2.61，再按 01 和 02 下载并安装同档 V13.3")
    doc = doc.replace("现在直接换 V11", "Steam 游戏是 2.61 的话，直接重装 V13.3")
    doc = doc.replace("整包换 V11，见最上面一节", "确认游戏是 2.61，整包换 V13.3")
    doc = doc.replace("换 V13.0 就好", "游戏是 2.61 时，换 V13.3")
    doc = re.sub(r"^出地堡时地堡里的家具全被收进背包.*$", "出地堡时家具被收进背包的问题已在 MoreBunkers 1.5.1 修复。V13.3 完整版和终极版自带 1.5.1。最小包用网盘选装目录的 1.5.1。已进背包的家具可以在装修模式摆回原位。", doc, count=1, flags=re.M)
    start = doc.rfind("\n## ", 0, doc.index("报 Runtime config not found")) + 1
    end = doc.index("\n## ", start)
    return doc[:start] + (
        "## 启动报 Runtime config not found 或缺少 .NET\n\n"
        "V13.3 沙盒包请重新运行一键安装器，它会检查 .NET 6 x64 并用随包安装程序补装。提示需要重启 Windows 时，重启后再次双击安装器。"
        "winhttp.dll 应与 tld.exe 同级，MelonLoader 文件夹也在这一层。"
        "\n\n## 一键修复补丁被防护程序拦截\n\n"
        + protection_help + "V13.3 一键安装器不会修改系统防护设置。"
        "\n\n## Development 启动还提示更新\n\n"
        + development + " 检查是否下载的是 V13.3 终极版，所有分卷是否齐全，并用新的一键安装器覆盖。"
        "\n\n## 衣服合成、拆分或读档后词条改变\n\n"
        + rarity + " 单纯读档后仍变化，先备份存档和 Mods/ModData。报问题时注明稀有度模组版本、装备名、"
        "装备是否进过容器或合成过，以及是 F6、回主菜单还是重启后读档。"
        "\n"
    ) + doc[end:]


def history(doc):
    heading = "## 沙盒版 V13.2（2026-12-09，当前版本）"
    return insert(doc, heading, "## 沙盒版 V13.3\n\n" + steps + "\n\n" + development + "\n\n" + rarity).replace(
        heading, "## 沙盒版 V13.2（2026-12-09）", 1)


for name, transform in (
    ("00_索引与回答口径.md", index), ("01_下载与版本.md", downloads),
    ("02_安装_沙盒.md", setup), ("07_整合模组清单.md", modlist),
    ("08_故障排查.md", troubleshooting), ("10_版本历史.md", history),
):
    edit(name, transform)

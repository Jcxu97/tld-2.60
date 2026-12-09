# HANDOFF — tld-2.61
> Last updated: 2026-12-09 22:10

## 当前目标

游戏 12-09 更新到 2.61(build 27218006),V13.2 已发版并部署回游戏 Mods,等群友和 N 网反馈。

## 已完成(本轮)

- 2.61 只坏了两个 mod:ModSettings 2.2.5(按键设置页 `LeftSide` 改名 `Left`)用 `_tools/ilfix` 的 `Literals` 表只换这个字面量;HutDoorTorch 1.0.1 的 4 个补丁参数从 bool 改成 `Il2CppSystem.Action<GearItem>`。TldHacks 自检 295/295。
- TldHacks 13.2:物品生成器加 2.61 的 20 件物品(在 `#if !STORY_EDITION` 里),商人即时交易补 `m_ExchangedCalories`、`m_ExchangedBurnAmount`(`#if !EP5_EDITION`);Astra 评审的 3 条都核实采纳。
- 20 件新物品只登记在 `tld_dlc/IronRoad/DLC02.json`,要有铁路 DLC 才刷得出来。12:15 进游戏用 TldDevQuit 的 prefab 命令核过,有 DLC 时 20 件全部取得到;主菜单按钮正常,日志 0 个异常。视频补了这句并换了线上视频、标题和字幕,资料库 00 01 10 补了说明。
- 13.2 的 TldHacks、ModSettings、HutDoorTorch 和 staging 里的 ItemScanner 1.0.5、MoreBunkers 1.5.1 已部署进游戏 Mods,换下来的在 `D:\GameWork\tld\mods_backup_20261209\*.pre132`。
- 网盘、资料库、腾讯文档、N 网 162 和 164、B站 BV1xsCaztEFn 都已发。
- 有人报 RarityRework 在 2.61 失效。用户要求只查代码不进游戏:它的 85 个挂点在新旧程序集里调用数全一致，没找到坏点。补了 2.61 的 20 件新物品档位，出 1.3.3(9e9e316),已放进游戏 Mods 和 staging 的 sb_full、ultimate。13:37 发了 N 网 176(描述源码链接已换 9e9e316),资料库 00 和 07 已同步到 astrbot。21:30 起重打并重传 V13.2 完整版和终极版(两盘都核对过大小，早上那批在两盘的 OLD 里),终极版的 DlcUnlock.dll 换成 `学习补丁_1209` 里适配 2.61 的那份;单独版 RarityRework zip 两盘也换了。最小包没动。0_DLC 解锁补丁两盘本来就是 1209 版。脚本 `_tools/release/up133.py`、`bd_prep133.py`、`solo_retire133.py`。
- 桌面 `TLD\一键安装` 的 bat 改成一次性:跑完(成功或失败)删掉自己、旁边的 7zr.exe 和空文件夹;游戏目录按 Steam 的 appmanifest_305620 找，终极版分卷按路径里的 v13.x 取最新，不再问。改前的备份在 `D:\GameWork\tld\installer_backup`。

## 下一步

- 进存档实测钓鱼小屋门和 Mod Settings 按键条目。
- 腌肉盒闪退、物品生成器家具装饰页签选不中:等用户给复现信息。

## 未决问题

- 游戏以管理员权限跑,普通 shell 关不掉。测试时临时放 `D:\GameWork\tld\devtools\TldDevQuit.dll` 进 Mods,往 `devtools\cmd.txt` 写 quit、shot、prefab 等命令,测完挪走,不进包。
- DLC 解锁补丁没有跟着更新。

## 关键文件

- `_tools/ilfix/Program.cs`(Literals)、`HutDoorTorch/src/Gear.cs`、`TldHacks/src/ItemDatabase.cs`、`TldHacks/src/CheatsPatches.cs`
- `_tools/release/bump132.py`、`pack132_nodeploy.py`、`ult132_pack.py`、`bd_prep132.py`、`bd_up132.py`、`kb132.py`、`solo_retire132.py`
- `_work/release/tencent_doc/bump132_doc.py`、`doc.txt`
- `D:\GameWork\tld\update_20261209`(旧程序集、补丁说明、反编译、脚本)

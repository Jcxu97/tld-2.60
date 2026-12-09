# HANDOFF — tld-2.61
> Last updated: 2026-12-09 10:50

## 当前目标

游戏 12-09 更新到 2.61(build 27218006),V13.2 已发版,等群友和 N 网反馈。还差进游戏实测和把新 DLL 部署回游戏 Mods。

## 已完成(本轮)

- 2.61 只坏了两个 mod:ModSettings 2.2.5(按键设置页 `LeftSide` 改名 `Left`,建按键条目空引用)用 `_tools/ilfix` 新加的 `Literals` 表只换这个字面量;HutDoorTorch 1.0.1 的 4 个补丁参数从 bool 改成 `Il2CppSystem.Action<GearItem>`。TldHacks 自检 295/295。新路径是用 UnityPy 读选项菜单 prefab 核实的,没进游戏。
- TldHacks 13.2:物品生成器加 2.61 的 20 件物品(在 `#if !STORY_EDITION` 里),商人即时交易补 `m_ExchangedCalories`、`m_ExchangedBurnAmount`(`#if !EP5_EDITION`,第五章没有这两组字段);Astra(gpt-6-2-astra)评审的 3 条都核实采纳。
- 打包:最小包、完整版 4 卷、终极版 182 卷。游戏开着锁着 DLL,用 `pack132_nodeploy.py` 不部署打包;终极版没跑 `ult_sync.ps1`,直接在 staging 换 TldHacks、ModSettings、HutDoorTorch。
- 夸克和百度根目录改名 V2.61,三个包两边核过(1/4/183);单独版 27 个 zip 换成带修好 ModSettings 的,旧的挪进 OLD。腾讯文档覆盖(读回只差链接文字,链接在页面里);资料库 00 01 06 07 10 26 同步 server,鲸鲸规则第 22 条;N 网 162 换 13.2,164 换 MoreBunkers 1.5.1;B站 BV1xsCaztEFn。

## 下一步

- 游戏关掉后把 13.2 部署回游戏 Mods:`TldHacks\src\bin\Release\TldHacks.dll`、`D:\GameWork\tld\update_20261209\ilfix_out\ModSettings.dll`、`HutDoorTorch\src\bin\Release\HutDoorTorch.dll`,再从 `staging\ultimate\Mods` 拷 ItemScanner(1.0.5)、ItemScanner.json、MoreBunkers(1.5.1)。游戏 Mods 里这两个 12-09 发现是旧版(4 月、12-02),原因没查。然后进游戏看 Mod Settings 按键条目、钓鱼小屋门、新物品能刷。
- B站 过审后跑 `STEP=verify` 和 `STEP=subfix` 补 CC 字幕。
- 腌肉盒闪退、物品生成器家具装饰页签选不中:等用户给复现信息。

## 未决问题

- 进游戏实测没做:游戏以管理员权限跑,普通 shell 关不掉也发不了键鼠,要用户自己关。
- Nexus 的 Update 按钮被预览图盖住,`update_file.py` 改成带 userGesture 的 JS 点击。
- 剧情版没重打(两个剧情副本的程序集 2.61 没变)。

## 关键文件

- `_tools/ilfix/Program.cs`(Literals)、`HutDoorTorch/src/Gear.cs`、`TldHacks/src/ItemDatabase.cs`、`TldHacks/src/CheatsPatches.cs`
- `_tools/release/bump132.py`、`pack132_nodeploy.py`、`ult132_pack.py`、`bd_prep132.py`、`bd_up132.py`、`kb132.py`、`solo_retire132.py`
- `_work/release/tencent_doc/bump132_doc.py`、`doc.txt`
- `D:\GameWork\tld\update_20261209`(旧程序集、补丁说明、反编译、脚本)

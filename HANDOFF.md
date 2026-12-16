# HANDOFF — 漫漫长夜沙盒整合包
> Last updated: 2026-12-16 15:29

## 当前目标
《霜蚀纪元》0.2.0 已发布。保留 V14.1 的原分享、安装方式和用户存档，跟进玩家反馈。

## 已完成（本轮）
- 0.2.0 源码 c1de73f，公开仓库 Jcxu97/tld-2.60 的 tldhacks-v9.5 分支。16 种材料、14 件成品和现场纸条有独立模型，背包有 30 种图标。角色穿戴与第一人称动作沿用原版。
- 原版难度框、医嘱、收藏笔记、任务页、健康、制作、烹饪和检查均已接入。修复标题重叠、虚假任务倒计时、残留操作提示及低难度终章锻造漏记。任务判定与进度由模组管理。
- 2.61 + Rarity Rework 1.5.0：57 项离线测试、103 个 Harmony 目标通过。独立桌面实机 Native 101/101、Reload 15/15、Panels 106/106、Core 70/70、Full 182/182、Fallback 47/47。28 项任务与事件、11 组首领已跑通。六轮前台命中和鼠标裁剪变化均为 0。
- 本机只新增 RarityRpg.dll。夸克与百度的终极版、功能 mods 选装目录已更新独立附加包，旧版保存在分享外。Nexus #189 主文件和中英文介绍已更新。两套 Bot 已同步，配方、采集、追踪和终章问答通过。
- 新录 B 站实机演示 BV1hDm1zQEev 已开放浏览，中文 CC 已生效。两套 Bot 均能区分新旧视频。旧视频 BV1nGm2zqEkR 仅对应 0.1.0。桌面 TLD 下的工作区保留原始验收、远端清单和视频素材。

## 下一步
- 从玩家反馈跟进物品摆放、跨场景存档和不同显示比例下的界面。
- 以后只替换同名模组文件，保留原版存档和对应的 Mods/ModData。网盘和 Nexus 使用各自的依赖清单。

## 未决问题
- 一路 Bot 主模型曾返回 HTTP 503，备用模型可用。常驻进程自动重载需结合下一次自然请求确认。
- 既有 V14.1 追魂闪退缺堆栈，保温瓶、猎刀提示、高速装填掉壳仍需复现。

## 关键文件
- RarityRpg/RarityRpg.csproj
- RarityRpg/NativeMaterials/FieldModels.cs
- RarityRpg/NativeMaterials/Models/FieldModels.bin
- RarityRpg/NativeMaterials/MaterialRuntime.cs
- RarityRpg/Quests/FieldJournal.cs
- RarityRpg/Quests/FieldNotes.cs
- RarityRpg/Immersion/NativeHealth.cs
- RarityRpg/Immersion/NativeCraft.cs
- RarityRpg/Immersion/NativeCooking.cs
- RarityRpg/README.md

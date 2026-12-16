# HANDOFF — 漫漫长夜沙盒整合包
> Last updated: 2026-12-16 12:05

## 当前目标
维护已发布的 TldHacks V14.1 与 Rarity Rework 1.5.0。后续沿用三档手动包、原分享和私有通用安装器流程。

## 已完成（本轮）
- 代码提交 7513fb9。107 款衣物和配饰各 20 组中英专名，另有 3,840 组通用名。存档、切换语言、重名序号和旧物品补名模拟通过。负山每件 +200 kg，穿脱模拟 30→230→430→230→30。相机不评级。
- 追魂、惊雷和魔法子弹同帧去重，下一帧检查目标。修正换胶卷循环、斩首归属、点火和配方用料、夜行者提示、Architect 室内风干、7 种加糖饮料装瓶和读档，以及 ModSettings 空页和狼皮围巾图层。
- 沙盒和 RR 隔离构建通过。MelonInfo 用 14.1.0、程序集 14.1.0.0。三档解压比对通过，Nexus #162 和 #176 的 DLL 与成品一致，双语更新和旧主文件归档已提交，公开 Files 页版号已回读。桌面已更新 7 项，V14 备份在 OLD\v14。
- 本机更换 TldHacks、RarityRework、ModSettings 和 WolfskinScarf，131 项存档、ModData 和设置逐字节一致。备份在 D:\GameWork\tld\mods_backup_20261216-112411-before-V14.1。
- 两盘各换 187 件，保留分享目录 ID 及旧版备份。夸克访客 1/4/182、百度访客 1/4/100，百度账号核齐 182。腾讯文档 454 行读回无差异，AstrBot 9 份和鲸鲸规则 26 已更新。第一组主模型 503，备用模型及大肥鱼模拟通过。

## 下一步
- 下一次群里有正常提问时核实 tld_kb 重载日志。容器文件和两群模拟已验，未发真实群消息。
- 下次发版查桌面流程和 docs/07-mod-release.md。通用付费单文件安装器 369,152 字节，仅留桌面一键安装/单文件版。两个版本的真实分卷隔离安装通过。只从客户本机选新版，不联网下载。

## 未决问题
- 追魂无崩溃堆栈，未确认闪退根因。保温瓶面板打不开、猎刀提示常驻及高速装填掉壳仍需准确物品、版本或复现记录。

## 关键文件
- RarityRework/RarityRework.Resources.RelicNames.tsv
- RarityRework/RarityRework.Affixes/RelicNames.cs
- RarityRework/RarityRework.Affixes/AffixStore.cs
- RarityRework/RarityRework.Patches/AnomalyPatches.cs
- TldHacks/HANDOFF.md
- _tools/ilfix/Program.cs
- _tools/release/pack_classic.py
- _tools/release/publish_classic.py
- D:\GameWork\tld\release-14.1\
- D:\Github\bili-game-pipeline\docs\07-mod-release.md

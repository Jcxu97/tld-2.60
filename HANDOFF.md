# HANDOFF — 漫漫长夜沙盒整合包
> Last updated: 2026-12-13 10:26

## 当前目标
Steam Windows x64 2.61（191146 S）沙盒 V14 本地验收，等待主线程核对后另行安排发版。

## 已完成（本轮）
- tldhacks-v9.5 以 d1b7546 单独保存 V13.3 已发的九个工作区文件，V14 后续按模块提交。
- TldHacks V14 增加 60 秒消除气味，修地图、合堆、蓝图和按键显示。RarityRework 修药品分堆、附件实例与旧记录。
- ilfix 处理 Pastel、controller 自检、巡航船和主菜单状态异常。打包过滤个人设置，完整版只去除两张缺材料的配方。
- 安装器锁定版本和档位，保留 ModData 和六份个人设置或记录，验证了文件占用和访问受限回滚。发布工具仅用本地清单验证。
- 本地三档和桌面机器人资料已准备，记录见 D:\GameWork\tld\release-14\V14-report.md。未上传、未同步线上、未推送。

## 下一步
- 主线程核对报告、三档和 KB-local，终极版一键安装 ZIP 私有，公开仅 .001 至 .008。
- 发版另等授权。重打时先用 ilfix 对 staging/ultimate/Mods 下的 ComplexLogger、SaveManager、ModComponent、CoastalFulmar 和 AfflictionsAndBuffs 生成 build/fixed，再用 release-14\pack.ps1。

## 未决问题
- 无 .NET 6、完全断网及部分手动 UI 未覆盖。过早自动读档曾有资源未就绪、F5 未写盘，保留快速存档提示。
- 仓库既有 .gitignore、HutDoorTorch 构建文件及 old_prune_baidu.py 不属于本轮提交。

## 关键文件
- TldHacks/HANDOFF.md
- RarityRework/RarityRework.Patches/AffixPatches.cs
- RarityRework/RarityRework.Patches/ClothingExpandedPatches.cs
- _tools/ilfix/ReleaseFixes.cs
- _tools/release/pack-offline.py
- _tools/release/install-offline.ps1
- _tools/release/publish-offline.py
- _tools/release/old_prune_quark.py
- _tools/release/kb14.py
- D:\GameWork\tld\release-14\V14-report.md

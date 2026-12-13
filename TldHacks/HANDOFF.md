# HANDOFF — TldHacks
> Last updated: 2026-12-13 11:08

## 当前目标
Steam Windows x64 2.61 沙盒版 V14 已正式发布，主程序集 14.0.0.0 已部署到用户游戏。

## 已完成（本轮）
- 主页和存档修改页可消除气味 60 个现实秒，计时中再次执行会重新计时，读档或换场景清除。只抵消实时气味，不修改存档标志。
- 地图仅隐藏已采空的资源图标，保留调查记录。背包合堆不混合不同风干进度的鲜皮。修复 BlueprintCleaner 和一键搜刮解绑显示。
- RarityRework 1.3.4 修正药品分堆与装卸附件时的词条记录。修复旧 Pastel 调用、controller 自检、巡航船缺碰撞体和主菜单状态异常。
- 最小版、完整版、终极版分别通过干净安装和主菜单验证。用户游戏更新 9 个 DLL，存档、Mods\ModData、设置均未变，原 DLL 备份见仓库根 HANDOFF.md。
- 夸克和百度原分享均验证 1、1、8 件。终极版安装 ZIP 仅私下提供，必须搭配全套 V14 分卷。BOT 和大肥鱼模拟群问均回答 V14，更新不用删 Mods。

## 下一步
- 收到复现材料时用隔离 lab 进入主菜单，等资源加载完毕再读档。不要把测试探针放进正式游戏目录。
- 核对气味、地图、装卸和快速存档时分别查 final-action.log、map.log、extra.log 和 cycle-final.log。

## 未决问题
- 正常连续保存、切图及重启未复现坏档。过早自动读档曾有 F5 未写入样本，保留存档风险说明。
- 未实测全部蓝图交互、家具选中和动物嗅觉距离，其他测试边界见验收报告。

## 关键文件
- TldHacks/src/ModMain.cs
- TldHacks/src/Menu.cs
- TldHacks/src/CheatsExtra.cs
- TldHacks/src/DynamicPatch.cs
- TldHacks/src/IntegratedPatches4.cs
- TldHacks/src/IntegratedPatches7.cs
- TldHacks/src/MapManagerPatches.cs
- D:\GameWork\tld\release-14\V14-report.md
- D:\GameWork\tld\release-14\deploy14.log

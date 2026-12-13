# HANDOFF — TldHacks
> Last updated: 2026-12-13 10:26

## 当前目标
沙盒 V14 已在 Steam Windows x64 2.61 本地编译并隔离验证，等待验收。

## 已完成（本轮）
- 版本 VERSION="14"，MelonInfo 和程序集 14.0.0。恢复已修复的 BlueprintCleaner Postfix，一键搜刮解绑用未绑定或 Unbound。
- 主页和存档修改页的一次性操作含消除气味。实时 60 秒，读档或换场景清除，计时中通过 GetExtraScentIntensity 抵消背包基础值。
- 地图仅隐藏采空图标，保留原有记录，补货与关闭可恢复。覆盖未调查尸体、虎鲸和单株植物。
- 仅背包本次匹配放宽耐久限制，关闭后立即恢复。不同风干进度的美洲狮鲜皮不合堆，读档保持。
- 验证根 D:\GameWork\tld\release-14。最终气味日志 final-action.log，地图 map.log，单株和家具 extra.log，20 次装卸和 F5/F6 见 cycle-final.log。

## 下一步
- 主线程按 V14-report.md 和三档安装日志核对。正式 Steam 目录未部署测试探针。
- 需要复现时，隔离 lab 进入主菜单并等资源初始化完成再加载 sandbox4。

## 未决问题
- 正常连续保存、切图及重启未复现坏档。过早自动读档有 F5 未写入样本。未实测所有蓝图交互、家具选中、动物嗅觉距离。

## 关键文件
- TldHacks/src/ModMain.cs
- TldHacks/src/Menu.cs
- TldHacks/src/MenuTweaks.cs
- TldHacks/src/CheatsExtra.cs
- TldHacks/src/DynamicPatch.cs
- TldHacks/src/IntegratedPatches4.cs
- TldHacks/src/IntegratedPatches7.cs
- TldHacks/src/MapManagerPatches.cs
- D:\GameWork\tld\release-14\V14-report.md

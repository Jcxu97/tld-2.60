# HANDOFF — TldHacks
> Last updated: 2026-12-16 11:33

## 当前目标
按 bot 和 Nexus 反馈修复沙盒版并发布 V14.1，限定代码和离线验证。

## 已完成（本轮）
- 查完 Nexus 162 的 38 条评论、2 份报告。13.0 换胶卷卡死有明确路径。2.61 的 UnloadPreviousAmmoType 会反复退回胶卷直到清空，原无限弹药阻止扣减。现在切换期间放行并暂停回填。模拟剩 5 张退回 5 张且循环退出。
- 魔法子弹记录发射时视角，下一帧检查有效目标。关闭和切场景清队列，照相机不触发。一击必杀只在开启时挂接，只改玩家来源。稀有度的斩首不再挂同一个虚方法。
- 修复旧档夜行者重复提示，给 Architect 新建室内区域补风干缓存。给 Stalker 7 种加糖饮品补原版同类 DrinkItem，读档在容器检查之前还原。模拟重复检查、关开关后读档和非饮品排除通过。
- 清除 4 条已隐藏设置的英文文案。verify_en.py 通过。_tools/ilfix 修复 ModSettings 页面创建失败后的返回和确认空值，已对 V14 副本做重复运行验证。
- 沙盒、Story、Ep5 和 ilfix 隔离编译通过。Story 有 4 条无关的未使用字段和不可达代码警告。菜单与包名 14.1，MelonInfo 14.1.0，程序集 14.1.0.0。已备份并本机更换四项，131 项保护文件逐字节相同，未启动游戏。

## 下一步
- 后续实机验证切换胶卷、魔法子弹与追魂并用、正常解锁徽章、先放皮后建房、加糖饮品装入及读档。
- 本轮已用 ilfix 修补发行版 ModSettings.dll，以后从上一版验过的发布包建立副本。ModSettings_src 是旧反编译源码。

## 未决问题
- N 网猎刀提示常驻缺少复现线索。Major Miseries 旧冲突、家具快造和腐败红叉已有修复回复。保温瓶界面打不开仍需物品 ID 和日志。

## 关键文件
- TldHacks/src/CheatsPatches.cs
- TldHacks/src/DynamicPatch.cs
- TldHacks/src/ESP.cs
- TldHacks/src/ModMain.cs
- TldHacks/src/FeatsSandbox.cs
- TldHacks/src/ArchitectCuring.cs
- TldHacks/src/CheatsExtra.cs
- TldHacks/src/IntegratedPatches6.cs
- _tools/ilfix/Program.cs
- C:\Users\82077\.t3\scratch\2026-12-16-bot-tldhack-v14-bug-bug-e85b1d82\check\ShotSim.cs

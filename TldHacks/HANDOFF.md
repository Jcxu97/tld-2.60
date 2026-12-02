# HANDOFF: TldHacks

> Last updated: 2026-12-02 12:30

## 当前目标
V13.1 已发版,等群友反馈。整体进度看仓库根目录 HANDOFF.md。

## 已完成(本轮)
1. V13.1 只改 `src/ModMain.cs` 的 VERSION,代码和 13.0 一样。这一版的改动在 ModComponent(厄难散落刷新)、RarityRework 1.2.2 和终极版新加的 4 个 mod。
2. 打包上传、腾讯文档、群资料库、N 网 162 都已同步到 13.1。

## 下一步
1. 物品生成器刷的家具(`src/Furniture.cs` SpawnNative)摆进屋后装饰页签选不中,等用户说是哪件家具再复现。

## 未决问题
1. 剧情版没重打,TldHacksStory 这一版没有改动。

## 关键文件
1. `src/ModMain.cs`、`src/Furniture.cs`
2. `../_tools/release/bump131.py`、`ult131_pack.py`、`kb131.py`

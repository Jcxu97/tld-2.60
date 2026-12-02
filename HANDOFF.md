# HANDOFF — tld-2.60
> Last updated: 2026-12-02 12:30

## 当前目标

V13.1 已发版(厄难散落刷新、RarityRework 1.2.2 装填修复、终极版加 4 个 mod),等群友和 N 网反馈。

## 已完成(本轮)

- RarityRework 1.2.2:左轮一发一发装,每发要在循环动作里走到约 0.6 秒才算装进,装填加速超过约 1.8 倍会在那之前重来,一发都装不进。`AffixPatches.cs` GunReloadSpeed 对 RoundsToReloadPerClip==1 且弹仓大于 1 的枪整段装填封顶 1.6 倍,游戏里实测 1.67 倍装满 6 发,1.9 倍 0 发。
- 新 mod CraftingSearchPinyin:给 CraftingSearch(N 网 170)的 SearchCache.Matches 加 Postfix,支持拼音全拼和首字母,汉字表直接链接 TldHacks 的 PinyinData.cs。游戏里 502 个蓝图实测,bengdai / beng dai / 绷带 命中一致,zzzq 0 条。只进终极版。
- 终极版加 BackgroundLoading(171)、CraftingSearch(170)、FatToFuel(169)和拼音附加;TldHacks 本体只改版本号 13.1。
- 打包并上传:最小包、完整版 4 卷、终极版 182 卷,夸克和百度都核过(1 / 4 / 183,无重复);两边单独版里 RarityRework zip 换新。腾讯文档覆盖并读回一致;资料库 00 01 06 07 10 26 同步 server(容器 md5 一致),鲸鲸 rules.md 加第 21 条;N 网 162 主文件换 13.1。

## 下一步

- 腌肉盒(CuringStorage)闪退:玩家没日志。代码层面查过开盒、放肉、关盒、腌好重生成、存档整条链路,没找到确定原因。交互用的腌肉盒只在场景里,Addressables 里只有外观模型,刷不出来;要玩家说在哪张图、哪一步崩,再去那里复现。可疑点是 SCPlus 让所有装饰物(包括腌肉盒)都能收进背包。
- 物品生成器刷的家具摆进屋后装饰页签选不中:等用户说是哪件家具。BasinA 实测图层和两个装饰列表都对。

## 未决问题

- 厄难补丁(mcmisery)用户决定不实测,生效时 Latest.log 有 `Spawned 'Misery' items`。
- 夸克 `release.py upload sb ul` 三个包一起传时终极版那个标签页连不上,卡 8 分钟没动;停掉后单独 `upload ul` 就好。以后 sb 和 ul 分开跑。
- 测试编 TldHacks 加 `-p:NoDeploy=true`;不要无界面启动正式游戏,也不要强杀游戏。

## 关键文件

- `RarityRework/RarityRework.Patches/AffixPatches.cs`(GunReloadSpeed)
- `CraftingSearchPinyin/src/Mod.cs`
- `_tools/release/bump131.py`、`ult131_pack.py`、`kb131.py`、`bd_prep131.py`、`bd_up131.py`、`bd_check131.py`、`qcheck131.py`、`xz131_retire.py`
- `_work/release/tencent_doc/bump131_doc.py`、`doc.txt`

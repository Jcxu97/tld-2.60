# HANDOFF — 漫漫长夜沙盒整合包
> Last updated: 2026-12-13 11:08

## 当前目标
TldHacks V14 已发布到夸克和百度，适用 Steam Windows x64 2.61（191146 S）。后续按实际反馈维护。

## 已完成（本轮）
- 两盘原目录已换成 V14，最小版和完整版各一个一键安装 ZIP。终极版公开仅 .001 至 .008，安装器 ZIP 私有。两个原链接逐档打开，均能看到 1、1、8 个文件。
- 新旧文件逐件核对名称、字节数和 ID，原目录 ID 保留。V13.3 每盘 10 件在账号根目录 TLD-V14-20261213-private/previous。
- KB-local 11 份与桌面和 /AstrBot/kb 逐字节一致，鲸鲸新增第 23 条。BOT 和大肥鱼模拟群问均答 V14、不删 Mods。BOT 主模型 503，模拟按群配置用备用模型。
- 游戏关闭时部署 9 个 V14 DLL，原件在 D:\GameWork\tld\mods_backup_20261213-110646-before-V14。131 个存档、ModData 和设置文件逐字节未变。
- bili-game-pipeline 的 games/tld.md 已在 49eddf4 更新。三档干净安装、运行验证和线上记录都在 D:\GameWork\tld\release-14。

## 下一步
- 收到安装问题时先核对游戏构建和整档版本。手动重装前备份存档、Mods\ModData 和个人设置。
- 后续重打包先用 ilfix 生成 build\fixed，再按 pack.ps1 打包。公开文件列表按 publish-offline.py，终极版不上传 ZIP。

## 未决问题
- BOT 主模型本次返回 HTTP 503，未确认恢复。无 .NET 6、物理断网和部分手动 UI 的测试边界见 V14-report.md。
- 既有 .gitignore、HutDoorTorch 构建产物和 _tools/release/old_prune_baidu.py 保留在工作区，未纳入发版提交。

## 关键文件
- TldHacks/HANDOFF.md
- _tools/release/pack-offline.py
- _tools/release/publish-offline.py
- D:\GameWork\tld\release-14\V14-report.md
- D:\GameWork\tld\release-14\quark-published.json
- D:\GameWork\tld\release-14\baidu-published.json
- D:\GameWork\tld\release-14\kb-published.log
- D:\GameWork\tld\release-14\deploy14.log
- D:\Github\bili-game-pipeline\games\tld.md

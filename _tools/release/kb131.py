# V13.1: update the group bot knowledge base. Run: python kb131.py
import os

F = os.environ.get('KB_DIR', r'C:\Users\82077\Desktop\TLD\files')


def edit(name, pairs):
    p = os.path.join(F, name)
    raw = open(p, 'rb').read()
    bom = raw.startswith(b'\xef\xbb\xbf')
    s = raw.decode('utf-8-sig')
    crlf = '\r\n' in s
    s = s.replace('\r\n', '\n')
    for a, b, *cnt in pairs:
        want = cnt[0] if cnt else 1
        assert s.count(a) == want, (name, a, s.count(a))
        s = s.replace(a, b)
    if crlf:
        s = s.replace('\n', '\r\n')
    open(p, 'wb').write((b'\xef\xbb\xbf' if bom else b'') + s.encode('utf-8'))


NEWS = ('V13.1 修了两处，终极版加了三个 mod。厄难模式里 mod 加的物品散落刷新太多（ModComponent 以前把厄难当朝圣者按 1 倍刷），'
        '现在厄难单独一档，默认 0.1 倍，在 Mod Settings 的 ModComponent 页能调；物品稀有度 1.2.2 修了左轮刷到很高的装填速度词条时'
        '装弹动作飞快但子弹装不进去，一发一发装的枪装填加速最多 1.6 倍；终极版新加 CraftingSearch 制作搜索（支持拼音全拼和首字母，'
        '比如绷带打 bengdai 或 bd）、BackgroundLoading 后台加载、FatToFuel 脂肪熬灯油。TldHacks 本体只改了版本号。')

edit('00_索引与回答口径.md', [
    ('当前发布版本：TldHacks V13.0（最小安装包、完整版、终极版，2026-11-24，',
     '当前发布版本：TldHacks V13.1（最小安装包、完整版、终极版，2026-12-02，' + NEWS + 'V13.0（2026-11-24）'),
    ('默认按 V13.0 和游戏 2.60 回答', '默认按 V13.1 和游戏 2.60 回答'),
    ('先让他整包换 V13.0 再看', '先让他整包换 V13.1 再看'),
    ('| 08 最上面一节，整包换 V13.0 |', '| 08 最上面一节，整包换 V13.1 |'),
    ('换 V13.0 里的 SCPlusFix++', '换 V13.1 里的 SCPlusFix++'),
])

edit('01_下载与版本.md', [
    ('下面按 V13.0 写', '下面按 V13.1 写'),
    ('TldHacks-v13.0', 'TldHacks-v13.1', 4),
    ('V13.0 完整版分卷', 'V13.1 完整版分卷'),
    ('V13.0 终极版分卷', 'V13.1 终极版分卷'),
    ('当前发给群里的是 TldHacks V13.0（11 月 24 日），适配游戏 2.60 版（11 月 6 日的热补丁）。',
     '当前发给群里的是 TldHacks V13.1（12 月 2 日），适配游戏 2.60 版（11 月 6 日的热补丁）。' + NEWS + 'V13.0（11 月 24 日）'),
    ('还在用旧包的先整包换成 V13.0。', '还在用旧包的先整包换成 V13.1。'),
    ('V12.9、V12.8 是正常的，让他下 V13.0。', 'V13.0、V12.9 是正常的，让他下 V13.1。'),
])

edit('06_功能清单.md', [('内容是 V13.0。', '内容是 V13.1。')])
edit('26_DLC与商人.md', [('（当前 V13.0）', '（当前 V13.1）')])

edit('07_整合模组清单.md', [
    ('在完整版的基础上多了 57 个功能 mod 和 20 个物品包，加上前置一共 107 个。',
     '在完整版的基础上多了 61 个功能 mod 和 20 个物品包，加上前置一共 111 个。'),
    ('| Better-Night-Sky | 夜空更好看 |\n',
     '| BackgroundLoading | 后台加载（V13.1 新加）。读档、切场景时切到别的窗口，游戏照样接着加载，加载完恢复原来的失去焦点暂停 |\n'
     '| Better-Night-Sky | 夜空更好看 |\n'),
    ('| CozyCushions |', '| CraftingSearch | 制作搜索（V13.1 新加）。制作界面多一个搜索框，按蓝图名字或材料找 |\n'
     '| CraftingSearchPinyin | 我们给 CraftingSearch 做的拼音附加（V13.1 新加），搜索框支持拼音全拼和首字母，比如绷带打 bengdai、beng dai 或 bd，'
     '规则和 TldHacks 物品生成器的搜索一样。要和 CraftingSearch 一起装 |\n| CozyCushions |'),
    ('| FPSBooster | 提高帧数 |\n',
     '| FPSBooster | 提高帧数 |\n'
     '| FatToFuel | 脂肪熬灯油（V13.1 新加）。烹饪 5 级以后，用锅把 1 公斤动物脂肪熬 30 分钟，得到 0.25 升灯油，数量、时间和等级在 Mod Settings 里能调 |\n'),
])

edit('10_版本历史.md', [
    ('## 沙盒版 V13.0（2026-11-24，当前版本）\n',
     '## 沙盒版 V13.1（2026-12-02，当前版本）\n\n'
     '修复版加终极版新 mod。厄难模式里 mod 加的物品（食物、衣服、工具这些）散落刷新太多，ModComponent 7.0.0 把厄难当成朝圣者那一档按 1 倍刷，'
     '现在厄难单独一档，默认 0.1 倍，在 Mod Settings 的 ModComponent 页能调。物品稀有度 1.2.2：左轮刷到很高的装填速度词条（比如神话 70%）时，'
     '装弹动作飞快但子弹装不进去，因为左轮一发一发装，每发要在动作里走到固定时间点才算装进去，播放太快会在那之前重来。'
     '现在一发一发装的枪装填加速最多 1.6 倍，步枪这类整排装的不受影响。终极版新加 CraftingSearch 制作搜索、我们做的拼音附加 CraftingSearchPinyin、'
     'BackgroundLoading 后台加载、FatToFuel 脂肪熬灯油。TldHacks 本体代码没改，只改版本号，剧情版不用换。\n\n'
     '## 沙盒版 V13.0（2026-11-24）\n'),
])
print('ok')

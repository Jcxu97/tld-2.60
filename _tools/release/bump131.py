# V13.1: Misery scattered mod item spawn rate, RarityRework 1.2.2 reload fix,
# ultimate adds BackgroundLoading, CraftingSearch (+ pinyin add-on) and FatToFuel
import os
REPO = r'D:\Github\tld--2.55'
ST = os.path.join(REPO, r'_work\release\staging')


def edit(p, pairs, bom=True):
    raw = open(p, 'rb').read()
    s = raw.decode('utf-8-sig')
    crlf = '\r\n' in s
    s = s.replace('\r\n', '\n')
    for a, b in pairs:
        assert s.count(a) == 1, (p, a, s.count(a))
        s = s.replace(a, b)
    if crlf:
        s = s.replace('\n', '\r\n')
    open(p, 'wb').write((b'\xef\xbb\xbf' if bom else b'') + s.encode('utf-8'))


NEW = '\n'.join([
    '【V13.1 有哪些变化】',
    '修复',
    '- 厄难模式里 mod 加的物品(食物、衣服、工具这些)散落刷新太多。',
    '  ModComponent 以前把厄难当成朝圣者那一档按 1 倍刷,现在厄难单独一档,默认 0.1 倍,',
    '  在 Mod Settings 的 ModComponent 里能调。',
    '- 物品稀有度更新到 1.2.2。左轮刷到很高的装填速度词条时,装弹动作飞快但子弹装不进去。',
    '  一发一发装的枪(左轮)装填加速最多 1.6 倍,步枪这类整排装的不受影响。',
    '',
    '【V13.0 有哪些变化】',
])

edit(os.path.join(REPO, r'TldHacks\src\ModMain.cs'), [('VERSION = "13.0"', 'VERSION = "13.1"')])
edit(os.path.join(ST, 'sb_full', '使用说明.txt'), [
    ('TldHacks V13.0 完整安装说明', 'TldHacks V13.1 完整安装说明'),
    ('(整合 34 个独立 mod, V13.0)', '(整合 34 个独立 mod, V13.1)'),
    ('【V13.0 有哪些变化】', NEW),
    ('AKUL\nV13.0\n', 'AKUL\nV13.1\n'),
])
edit(os.path.join(ST, 'ultimate', '使用说明.txt'), [
    ('TldHacks V13.0 终极版安装说明', 'TldHacks V13.1 终极版安装说明'),
    ('【装之前】', '\n'.join([
        '【V13.1 新加的 mod】',
        '1. CraftingSearch 制作搜索。制作界面多一个搜索框,按名字或材料找蓝图。',
        '   支持拼音全拼和首字母,比如搜绷带可以打 bengdai 或 bd。',
        '2. BackgroundLoading 后台加载。读档、切场景时切到别的窗口,游戏照样接着加载。',
        '3. FatToFuel 脂肪熬灯油。烹饪 5 级以后,用锅把 1 公斤动物脂肪熬 30 分钟,得到 0.25 升灯油。',
        'V13.1 也修了厄难模式 mod 物品刷太多、物品稀有度左轮装填词条太高时装不进子弹这两个问题。',
        '',
        '【装之前】',
    ])),
])
print('ok')

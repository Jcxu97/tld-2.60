# V13.2: game 2.61 (2026-12-09). ModSettings fixed for the new key rebinding page, 20 new Iron Road items in the
# spawner, trader instant exchange fills the new burn-time requests; carries the caffeine pill, MoreBunkers 1.5.1
# and ItemScanner 1.0.5 changes held back from 13.1. Ultimate also gets HutDoorTorch 1.0.1.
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
    '【V13.2 有哪些变化】',
    '适配游戏 2.61(12 月 9 日的铁路更新)',
    '- 模组设置(Mod Settings)修好了。2.61 改了按键设置页,原来的 ModSettings 建不出按键条目,',
    '  所有 mod 的设置页都会出问题。包里换成修好的那份。',
    '- 物品生成器加了 2.61 的 20 件新物品:捕鲸人的大衣、岛民的毛衣(三款)、老旧登山袜、',
    '  鲸肉罐头、鲸肉炖菜、鲸汤和两张食谱卡,还有一批老旧款的药品、食物、助燃剂和喷漆罐。',
    '- 商人免费即时交易:2.61 的交易单多了按燃烧小时、天数算的条目,现在也直接算交齐。',
    '修复',
    '- 物品生成器里的咖啡因片刷不出来,改成远方地域 DLC 里真正的那件。',
    '- 更多地堡更新到 1.5.1:出地堡时屋里的家具被收进背包。',
    '',
    '【V13.1 有哪些变化】',
])

edit(os.path.join(ST, 'sb_full', '使用说明.txt'), [
    ('TldHacks V13.1 完整安装说明', 'TldHacks V13.2 完整安装说明'),
    ('(整合 34 个独立 mod, V13.1)', '(整合 34 个独立 mod, V13.2)'),
    ('【V13.1 有哪些变化】', NEW),
    ('AKUL\nV13.1\n', 'AKUL\nV13.2\n'),
])
edit(os.path.join(ST, 'ultimate', '使用说明.txt'), [
    ('TldHacks V13.1 终极版安装说明', 'TldHacks V13.2 终极版安装说明'),
    ('2. 游戏要是 2.60 版(11 月 6 日的热补丁)', '2. 游戏要是 2.61 版(12 月 9 日的铁路更新)'),
    ('【V13.1 新加的 mod】', '\n'.join([
        '【V13.2 有哪些变化】',
        '适配游戏 2.61。模组设置(Mod Settings)和钓鱼小屋门(HutDoorTorch)两个 mod 被 2.61 弄坏了,已经修好换进来。',
        'ItemScanner 物品扫描换成 1.0.5,能显示物品名字和距离,按 G 开关。',
        '物品生成器加了 2.61 的 20 件新物品,其余改动和完整版一样,见完整版说明。',
        '',
        '【V13.1 新加的 mod】',
    ])),
])
print('ok')

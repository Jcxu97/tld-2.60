# MoreBunkers 1.5.1 (furniture went into the backpack on leaving a bunker): update the group bot knowledge base.
import os

F = os.environ.get('KB_DIR', r'C:\Users\82077\Desktop\TLD\files')
ZIP15 = 'MoreBunkers-v1.5_更多地堡三个新地堡_适配2.60_解压到游戏根目录.zip'
ZIP151 = 'MoreBunkers-v1.5.1_更多地堡三个新地堡_适配2.60_解压到游戏根目录.zip'
BUG = ('出地堡时地堡里的家具全被收进背包，第二次以后进新地堡容易出。MoreBunkers 1.5.1 修了（12 月 5 日，只换了选装 zip，'
       '三个包里还是 1.5，下个版本带上）。用完整版、终极版的从 3_功能mods 选装 下 ' + ZIP151 + '，解压到游戏根目录覆盖，'
       '或者只拿里面的 MoreBunkers.dll 换掉 Mods 里那个。已经进了背包的家具不会自动回去，在装修模式里摆回地堡就行。')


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


edit('00_索引与回答口径.md', [
    ('MoreBunkers v1.5（完整版和终极版已带，也有单独的选装包）',
     'MoreBunkers v1.5（完整版和终极版已带），选装包是 v1.5.1（12 月 5 日，修了出地堡时家具被收进背包）'),
    ('| 新地堡在哪、怎么进 |',
     '| 出地堡时地堡里的家具全被带走、家具跑进背包 | 08 更多地堡那节，MoreBunkers 1.5.1 修了，从选装下 v1.5.1 zip 覆盖 |\n| 新地堡在哪、怎么进 |'),
])

edit('01_下载与版本.md', [
    ('| ' + ZIP15 + ' | 更多地堡 v1.5 | 解压到游戏根目录，见 26。完整版和终极版已经带了 |',
     '| ' + ZIP151 + ' | 更多地堡 v1.5.1 | 解压到游戏根目录，见 26。完整版和终极版带的是 v1.5，出地堡时家具可能被收进背包，用这个覆盖就修好 |'),
    ('MoreBunkers 是 v1.5，TraderMoving 是 v1.0.2。',
     'MoreBunkers 包里是 v1.5，选装 zip 是 v1.5.1（12 月 5 日，修了出地堡时家具被收进背包），TraderMoving 是 v1.0.2。'),
])

edit('07_整合模组清单.md', [
    ('| MoreBunkers | 更多地堡 v1.5（10 月 26 日起进完整版）。',
     '| MoreBunkers | 更多地堡 v1.5（10 月 26 日起进完整版，选装 zip 已是 v1.5.1，修了出地堡时家具被收进背包）。'),
    ('| MoreBunkers v1.5 | 每个沙盒存档多三个布置好的地堡',
     '| MoreBunkers v1.5.1 | 每个沙盒存档多三个布置好的地堡'),
    ('| zip 解压到游戏根目录，ModSettings.dll 和 ModData.dll 已经有的选覆盖 | 完整版和终极版已经带了，不用再装。',
     '| zip 解压到游戏根目录，ModSettings.dll 和 ModData.dll 已经有的选覆盖 | 完整版和终极版带的是 v1.5，出地堡时家具被收进背包的用这个覆盖。'),
])

edit('08_故障排查.md', [
    ('从地堡传送走或回主菜单以后再进地图被挪到舱口，是 v1.0 的问题',
     BUG + '\n\n从地堡传送走或回主菜单以后再进地图被挪到舱口，是 v1.0 的问题'),
])

edit('10_版本历史.md', [
    ('## 沙盒版 V13.1（2026-12-02，当前版本）\n',
     '## MoreBunkers v1.5.1（2026-12-05，只换了选装 zip）\n\n'
     '修了出地堡时地堡里的家具全被收进背包。第二次以后进新地堡，游戏先按存档摆出家具，MoreBunkers 再摆一遍同编号的家具，'
     '游戏把后摆的那份当成玩家拿在手上，出门存档时就进了背包。三个包里还是 1.5，要修的从选装下 v1.5.1 覆盖，'
     '已经进背包的家具在装修模式里摆回去。\n\n'
     '## 沙盒版 V13.1（2026-12-02，当前版本）\n'),
])
print('ok')

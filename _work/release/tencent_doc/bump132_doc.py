# V13.2 (game 2.61). Run: python bump132_doc.py
p = r'D:\Github\tld--2.55\_work\release\tencent_doc\doc.txt'
raw = open(p, 'rb').read()
bom = raw.startswith(b'\xef\xbb\xbf')
s = raw.decode('utf-8-sig')
crlf = '\r\n' in s
s = s.replace('\r\n', '\n')


def rep(a, b):
    global s
    assert s.count(a) == 1, (a, s.count(a))
    s = s.replace(a, b)


rep('当前网盘上是 TldHacks V13.1，适配游戏 2.60 版（11 月 6 日的热补丁）。', '当前网盘上是 TldHacks V13.2，适配游戏 2.61 版（12 月 9 日的铁路更新）。')
rep('分享了「TLD V2.60 Hack」', '分享了「TLD V2.61 Hack」')
n = s.count('TldHacks-v13.1')
s = s.replace('TldHacks-v13.1', 'TldHacks-v13.2')
rep('+ 游戏要是 2.60 版。', '+ 游戏要是 2.61 版。')
rep('| MoreBunkers-v1.5_更多地堡三个新地堡_适配2.60_解压到游戏根目录.zip |', '| MoreBunkers-v1.5.1_更多地堡三个新地堡_适配2.60_解压到游戏根目录.zip |')
rep('| MoreBunkers | 更多地堡 v1.5。', '| MoreBunkers | 更多地堡 v1.5.1。')
if crlf:
    s = s.replace('\n', '\r\n')
open(p, 'wb').write((b'\xef\xbb\xbf' if bom else b'') + s.encode('utf-8'))
print('ok, v13.1 names replaced:', n)

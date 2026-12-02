# V13.1. Run: python bump131_doc.py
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


rep('当前网盘上是 TldHacks V13.0，', '当前网盘上是 TldHacks V13.1，')
n = s.count('TldHacks-v13.0')
s = s.replace('TldHacks-v13.0', 'TldHacks-v13.1')
rep('| Better-Night-Sky | 夜空更好看 |\n',
    '| BackgroundLoading | 后台加载。读档、切场景时切到别的窗口，游戏照样接着加载 |\n| Better-Night-Sky | 夜空更好看 |\n')
rep('| CozyCushions | 坐垫和椅子能坐下',
    '| CraftingSearch | 制作搜索。制作界面多一个搜索框，按蓝图名字或材料找，支持拼音全拼和首字母，比如绷带打 bengdai 或 bd（拼音是 CraftingSearchPinyin 加的） |\n| CozyCushions | 坐垫和椅子能坐下')
rep('| FPSBooster | 提高帧数 |\n',
    '| FPSBooster | 提高帧数 |\n| FatToFuel | 脂肪熬灯油。烹饪 5 级以后，用锅把 1 公斤动物脂肪熬 30 分钟，得到 0.25 升灯油 |\n')
if crlf:
    s = s.replace('\n', '\r\n')
open(p, 'wb').write((b'\xef\xbb\xbf' if bom else b'') + s.encode('utf-8'))
print('ok, v13.0 names replaced:', n)

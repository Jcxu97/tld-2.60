# V14 (game 2.61, 2026-12-15 最小包和完整版换回老格式). Run: python bump14_doc.py
p = r'D:\Github\tld--2.55\_work\release\tencent_doc\doc.txt'
raw = open(p, 'rb').read()
bom = raw.startswith(b'\xef\xbb\xbf')
s = raw.decode('utf-8-sig')
crlf = '\r\n' in s
s = s.replace('\r\n', '\n')


def rep(a, b, k=1):
    global s
    assert s.count(a) == k, (a, s.count(a))
    s = s.replace(a, b)


rep('当前网盘上是 TldHacks V13.2，', '当前网盘上是 TldHacks V14，')
n = s.count('TldHacks-v13.2')
s = s.replace('TldHacks-v13.2', 'TldHacks-v14')
rep('182 个分卷 终极版材质包备份.001 到 .182', '181 个分卷 终极版材质包备份.001 到 .181', 2)
rep('里面是 winhttp.dll、MelonLoader、Mods 三样。', '里面是 winhttp.dll、MelonLoader、Mods、Plugins、UserData 五样。')
rep('+ 把这三样拖进游戏根目录', '+ 把这五样拖进游戏根目录')
rep('把里面的 winhttp.dll、MelonLoader、Mods 三样拖进游戏根目录', '把里面的 winhttp.dll、MelonLoader、Mods、Plugins、UserData 五样拖进游戏根目录')
rep('| 存档修改的一次性操作 | 清除所有负面、修复手持、修复背包、恢复全部耐久、全开地图、恢复火堆 |',
    '| 存档修改的一次性操作 | 清除所有负面、修复手持、修复背包、恢复全部耐久、全开地图、恢复火堆、消除气味（人物气味归零 60 秒，读档或切换场景会提前结束，主页的一次性操作里也有） |')
rep('| ItemPicker | 完整版里默认停用，放在 Mods\\_disabled 里，想用就挪回 Mods。终极版里直接启用，用它自己的默认设置 |',
    '| ItemPicker | V14 起只有终极版带，直接启用，用它自己的默认设置 |')
rep('| ItemPicker | 按交互键报错，已修（完整版里默认停用） |', '| ItemPicker | 按交互键报错，已修（V14 起只在终极版里） |')
assert 'v13.2' not in s and 'V13.2' not in s, [l for l in s.splitlines() if '13.2' in l][:3]
if crlf:
    s = s.replace('\n', '\r\n')
open(p, 'wb').write((b'\xef\xbb\xbf' if bom else b'') + s.encode('utf-8'))
print('ok, v13.2 names replaced:', n)

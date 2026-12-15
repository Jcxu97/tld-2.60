"""V14 最小包和完整版改回 V13.2 的老格式(2026-12-15 用户要求,不再发一键安装)。

来源是 V14 发版时验证过的 TLD-v14_Minimal.7z / TLD-v14_Full.7z 解出来的内容
(D:\\GameWork\\tld\\release-14-classic\\src\\<档>\\payload),staging 里的 DLL 比它旧,不用。
"""
import os
import shutil
import zipfile

import release as R

v = '14'
SRC = r'D:\GameWork\tld\release-14-classic\src'
WORK = r'D:\GameWork\tld\release-14-classic'
smin, sfull = os.path.join(SRC, 'Minimal', 'payload'), os.path.join(SRC, 'Full', 'payload')
n = R.sb_names(v)
NOTE = os.path.join(R.STAGE, 'sb_full', '使用说明.txt')
OLD_NOTE = os.path.join(R.DESK, 'V13.2完整版_带其他mods例如地图', R.sb_names('13.2')['full'], '使用说明.txt')

# 1. staging 的完整版说明:安装段换回 V13.2 的手动解压写法
doc = open(NOTE, encoding='utf-8-sig').read()
if '【安装】' in doc:
    old = open(OLD_NOTE, encoding='utf-8-sig').read().replace('\r\n', '\n')
    block = old[old.index('【装完第一件事】'):old.index('【内容】')]
    block = block.replace('winhttp.dll / MelonLoader/ / Mods/ 三样', 'winhttp.dll / MelonLoader/ / Mods/ / Plugins/ / UserData/ 五样')
    assert '五样' in block
    doc = doc[:doc.index('【安装】')] + block + doc[doc.index('【内容】'):]
    open(NOTE, 'w', encoding='utf-8-sig', newline='\n').write(doc)
assert '一键安装' not in doc

# 2. 桌面 V13.2 的包挪进 OLD\v13.2
R.retire_old_sb(v)
os.makedirs(n['full_dir'], exist_ok=True)

# 3. 最小包
cn, en = os.path.join(R.DESK, n['min_cn']), os.path.join(R.DESK, n['min_en'])
R.zip_dir(cn, smin)
R.verify_zip(cn, smin)
shutil.copy2(cn, en)
dll = os.path.join(smin, 'Mods', 'TldHacks.dll')
assert R.md5(dll) == R.md5(os.path.join(sfull, 'Mods', 'TldHacks.dll'))
shutil.copy2(dll, os.path.join(R.DESK, 'TldHacks.dll'))
with zipfile.ZipFile(os.path.join(R.DESK, n['dll_zip']), 'w', zipfile.ZIP_DEFLATED) as z:
    z.write(dll, 'TldHacks.dll')

# 4. 完整版:payload + 使用说明.txt,7z 加密 20MB 分卷,另留一份 zip 和解开的文件夹(和 V13.2 一样)
named = os.path.join(WORK, '_named', n['full'])
if os.path.exists(named):
    shutil.rmtree(named)
shutil.copytree(sfull, named)
shutil.copy2(NOTE, os.path.join(named, '使用说明.txt'))
binp = os.path.join(R.DESK, '游戏材质包_backup.bin')
R.bz_c(binp, named)
fz = os.path.join(n['full_dir'], n['full'] + '.zip')
R.zip_dir(fz, named, n['full'] + '/')
R.verify_zip(fz, named, n['full'] + '/')
vols = R.split(binp, n['full_dir'], '材质包备份')
R.verify_7z(binp, named, n['full'], vols)
unpacked = os.path.join(n['full_dir'], n['full'])
if os.path.exists(unpacked):
    shutil.rmtree(unpacked)
shutil.copytree(named, unpacked)
print(f'v{v}: {n["min_cn"]} {os.path.getsize(cn)} bytes; {len(vols)} volumes in {n["full_dir"]}')
for p in vols:
    print(os.path.basename(p), os.path.getsize(p))

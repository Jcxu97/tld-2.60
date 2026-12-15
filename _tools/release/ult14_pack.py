# V14 ultimate pack, old encrypted layout: password 7z, 20 MB volumes 终极版材质包备份.NNN on the desktop.
# Source is the verified V14 release package extracted to release-14\enc\stage (pack-offline.py output).
import hashlib, os, shutil, sys, tempfile
sys.path.insert(0, r'D:\Github\tld--2.55\_tools\release')
import release as R

v = '14'
S = r'D:\GameWork\tld\release-14\enc\stage'
readme = sys.argv[1]
desk_old = os.path.join(R.DESK, 'V13.2终极版_我自己在用的全部mods')
out = os.path.join(R.DESK, f'V{v}终极版_我自己在用的全部mods')
items = ['MelonLoader', 'Mods', 'Plugins', 'UserData', 'UserLibs', 'winhttp.dll', '使用说明.txt']

shutil.copy2(readme, os.path.join(S, '使用说明.txt'))
if os.path.exists(desk_old):
    dst = os.path.join(R.DESK, 'OLD', 'v13.2')
    os.makedirs(dst, exist_ok=True)
    shutil.move(desk_old, dst)
    print('moved to OLD:', desk_old)
os.makedirs(out, exist_ok=True)

work = os.path.join(R.REPO, '_work', 'release')
binp = os.path.join(work, '终极版材质包.bin')
if os.path.exists(binp):
    os.remove(binp)
R.run([R.BZ, 'c', '-fmt:7z', '-l:9', f'-p:{R.PW}', binp] + items, cwd=S)
vols = R.split(binp, out, '终极版材质包备份')
shutil.copy2(readme, os.path.join(out, '终极版_安装说明.txt'))

with tempfile.TemporaryDirectory(dir=work) as t:
    R.bz_x(binp, t)
    want = {}
    for it in items:
        p = os.path.join(S, it)
        if os.path.isdir(p):
            want.update({it + '/' + k: h for k, h in R.tree_hashes(p).items()})
        else:
            want[it] = R.md5(p)
    got = R.tree_hashes(t)
    assert got == want, f'differs: {len(got)} vs {len(want)}'
h = hashlib.md5()
for p in vols:
    h.update(open(p, 'rb').read())
assert h.hexdigest() == R.md5(binp), 'volumes do not join'
os.remove(binp)
print(f'ultimate v{v}: {len(vols)} volumes, {len(want)} files verified, in {out}')

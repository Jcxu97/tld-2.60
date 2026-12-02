# V13.1 extras: move the old RarityRework solo zip into OLD on Quark and Baidu, so solo_upload.py puts the 1.2.2 zip
# in its place without a "(1)" duplicate. Run: python xz131_retire.py quark | baidu, then python solo_upload.py quark | baidu
import json, os, subprocess, sys, time
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import release as R

NAME = 'RarityRework_物品稀有度重制_适配2.60_解压到游戏根目录.zip'
SOLO_TOP = '我们修好的mod_单独版_适配2.60'
stamp = time.strftime('%m%d-%H%M')

if sys.argv[1] == 'quark':
    SUB = '2a0f0b00d603426985a5f93326c2166d'
    r = R.bh(f"""
top = [i for i in ls({json.dumps(SUB)}) if i['dir'] and i['name'] == {json.dumps(SOLO_TOP, ensure_ascii=False)}][0]['fid']
stale = [i for i in ls(top) if not i['dir'] and i['name'] == {json.dumps(NAME, ensure_ascii=False)}]
if stale:
    box = mkdir({json.dumps(R.NET_OLD)}, {json.dumps(stamp + ' 单独版替换下来的', ensure_ascii=False)})
    mv([i['fid'] for i in stale], box)
close_tab()
done([i['name'] for i in stale])
""")
else:
    head = open(os.path.join(R.HERE, 'bh_baidu.py'), encoding='utf-8').read()
    path = '/TLD HACK V2.60/3_功能mods 选装/' + SOLO_TOP + '/' + NAME
    code = head + f"""
goto('https://pan.baidu.com/disk/main')
time.sleep(5)
have = [i['name'] for i in ls({json.dumps(path.rsplit('/', 1)[0], ensure_ascii=False)})]
moved = []
if {json.dumps(NAME, ensure_ascii=False)} in have:
    bd = token()
    box = OLD + '/' + {json.dumps(stamp + ' v13.0 单独版替换下来的', ensure_ascii=False)}
    mkdir(bd, box)
    mv(bd, [{json.dumps(path, ensure_ascii=False)}], box)
    moved.append({json.dumps(NAME, ensure_ascii=False)})
close_tab()
done(moved)
"""
    p = subprocess.run(['browser-harness'], input=code, capture_output=True, text=True, encoding='utf-8',
                       errors='replace', timeout=300, creationflags=R.NO_WINDOW)
    r = [l for l in p.stdout.splitlines() if l.startswith('RESULT:')] or [p.stdout[-1500:] + p.stderr[-1500:]]
print('moved to OLD:', r)

# V13.2: move the solo zips that carry the old ModSettings (and the solo readme) into OLD on both drives, so
# solo_upload.py puts the repacked ones in without "(1)" copies. Run: python solo_retire132.py quark | baidu
import json, os, subprocess, sys, time

HERE = os.path.dirname(os.path.abspath(__file__))
LOCAL = r'C:\Users\82077\Desktop\TLD\零散MODS\我们修好的mod_单独版_适配2.60'
TOP = os.path.basename(LOCAL)
NO_WINDOW = 0x08000000
names = sorted(f for f in os.listdir(LOCAL) if f.endswith('.zip')) + ['先看这个_单独版说明.txt']
stamp = time.strftime('%m%d-%H%M') + ' 单独版换ModSettings替换下来的'


def bh(head, code):
    r = subprocess.run(['browser-harness'], input=head + code, capture_output=True, text=True,
                       encoding='utf-8', errors='replace', timeout=600, creationflags=NO_WINDOW)
    for line in r.stdout.splitlines():
        if line.startswith('RESULT:'):
            return json.loads(line[7:])
    raise RuntimeError(r.stdout[-1500:] + r.stderr[-1500:])


if sys.argv[1] == 'quark':
    head = open(os.path.join(HERE, 'bh_quark.py'), encoding='utf-8').read()
    print(bh(head, f"""
goto('https://pan.quark.cn/list#/list/all')
time.sleep(3)
want = set({json.dumps(names, ensure_ascii=False)})
top = [i for i in ls('2a0f0b00d603426985a5f93326c2166d') if i['dir'] and i['name'] == {json.dumps(TOP, ensure_ascii=False)}][0]['fid']
stale = [i for i in ls(top) if not i['dir'] and (i['name'] in want or any(i['name'].startswith(n[:-4] + '(') for n in want))]
box = mkdir('7c837ffcf20e43e7914f7f31516b91eb', {json.dumps(stamp, ensure_ascii=False)}) if stale else None
mv([i['fid'] for i in stale], box)
left = [i['name'] for i in ls(top) if not i['dir']]
close_tab()
done(dict(moved=len(stale), left=left))
"""))
else:
    head = open(os.path.join(HERE, 'bh_baidu.py'), encoding='utf-8').read()
    top = '/TLD HACK V2.61/3_功能mods 选装/' + TOP
    print(bh(head, f"""
goto('https://pan.baidu.com/disk/main')
time.sleep(5)
bd = token()
want = set({json.dumps(names, ensure_ascii=False)})
stale = [i['path'] for i in ls({json.dumps(top, ensure_ascii=False)}) if not i['dir'] and i['name'] in want]
box = OLD + '/' + {json.dumps(stamp, ensure_ascii=False)}
if stale:
    mkdir(bd, box)
    mv(bd, stale, box)
time.sleep(2)
left = [i['name'] for i in ls({json.dumps(top, ensure_ascii=False)}) if not i['dir']]
close_tab()
done(dict(moved=len(stale), left=left))
"""))

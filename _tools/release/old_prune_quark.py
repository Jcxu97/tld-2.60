# Quark OLD: keep one package per old game version (V2.55 = TldHacks v9.9, V2.60 = v13.1), delete the rest.
# Deleted files go to the Quark recycle bin. Run: browser-harness < old_prune_quark.py   (QGO=1 to act)
import os, re
exec(open(r'D:\Github\tld--2.55\_tools\release\bh_quark.py', encoding='utf-8').read())
goto('https://pan.quark.cn/list#/list/all')
time.sleep(3)
OLD = '7c837ffcf20e43e7914f7f31516b91eb'
K55, K60 = 'V2.55整合包_TldHacks v9.9', 'V2.60整合包_TldHacks v13.1'
items = list({i['fid']: i for i in ls(OLD)}.values())
sources = [i for i in items if i['dir'] and i['name'] not in (K55, K60)]


def files_of(i):
    return [j['name'] for j in ls(i['fid'])] if i['dir'] else [i['name']]


v99 = [i for i in items if not i['dir'] and 'v9.9' in i['name']]
v131 = [i for i in sources if i['name'].startswith('1209-0917') or any('v13.1' in n for n in files_of(i))]
keep = {i['fid'] for i in v99 + v131} | {i['fid'] for i in items if i['name'] in (K55, K60)}
drop = [i for i in items if i['fid'] not in keep]
plan = dict(v99=[i['name'] for i in v99], v131=[(i['name'], len(files_of(i))) for i in v131], drop=[i['name'] for i in drop])
if os.environ.get('QGO') == '1':
    have = {i['name']: i['fid'] for i in items if i['dir']}
    f55 = have.get(K55) or mkdir(OLD, K55)
    if v99:
        mv([i['fid'] for i in v99], f55)
    f60 = have.get(K60) or mkdir(OLD, K60)
    for d in v131:
        if d['fid'] in (f55, f60):
            continue
        files = list(dict.fromkeys(j['fid'] for j in ls(d['fid'])))
        if files:
            mv(files, f60)
        if not ls(d['fid']):
            drop.append(d)
    targets = {i['fid'] for i in drop} - {f55, f60}
    if targets:
        q('file/delete', dict(action_type=2, filelist=sorted(targets), exclude_fids=[]))
    time.sleep(3)
    plan['after'] = {i['name']: len(ls(i['fid'])) if i['dir'] else i['size'] for i in ls(OLD)}
close_tab()
done(plan)

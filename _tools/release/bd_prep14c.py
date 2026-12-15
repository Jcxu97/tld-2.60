# V14 改回老格式: 把百度最小包、完整版两个文件夹里的一键安装 zip(和同前缀旧包)挪进 OLD。Run: browser-harness < bd_prep14c.py
exec(open(r'D:\Github\tld--2.55\_tools\release\bh_baidu.py', encoding='utf-8').read())
goto('https://pan.baidu.com/disk/main')
time.sleep(5)
folders = {'min': '1_TldHacks-v14最小安装包_只有修改器', 'full': '1_TldHacks-v14完整版_带其他mods例如地图'}
retire = {'min': ['TldHacks-v', 'TLD-v'], 'full': ['材质包备份.', 'TLD-v']}


def names(d):
    eval_js("window.__n=null;fetch('/api/list?dir='+encodeURIComponent(%s)+'&num=100&page=1&order=name&web=1',{credentials:'include'}).then(r=>r.json()).then(j=>window.__n=JSON.stringify((j.list||[]).map(f=>[f.server_filename,f.isdir,f.size])))" % json.dumps(d))
    for _ in range(240):
        v = eval_js('window.__n')
        if v:
            return json.loads(v)
        time.sleep(0.25)
    raise RuntimeError('list timeout ' + d)


before = {k: names(ROOT + '/' + f) for k, f in folders.items()}
bd = token()
box = OLD + '/' + time.strftime('%m%d-%H%M') + ' 一键安装版 替换下来的'
stale = [ROOT + '/' + folders[k] + '/' + n for k, items in before.items() for n, isdir, _ in items
         if not isdir and any(n.startswith(p) for p in retire[k])]
if stale:
    mkdir(bd, box)
    mv(bd, stale, box)
time.sleep(2)
after = {k: names(ROOT + '/' + f) for k, f in folders.items()}
close_tab()
done(dict(before=before, moved=stale, box=box if stale else None, after=after))

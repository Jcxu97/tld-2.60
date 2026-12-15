"""2026-12-15 V14 最小包、完整版换回老格式(手动解压),知识库里这两档的一键安装说法改回去。终极版部分不动。"""
import os
import shutil

KB = r'C:\Users\82077\Desktop\TLD\files'
BAK = r'D:\GameWork\tld\release-14-classic\KB-before'

reinstall_old = r'关闭游戏，重新运行对应档位的一键安装器。不要直接删除 Mods 文件夹。手动重装前先备份'
reinstall_new = r'关闭游戏，按 02 的步骤把同档 V14 包重新解压覆盖一遍。不要直接删除 Mods 文件夹。重装前先备份'

steps = r'''## 步骤

1. 关掉游戏。
2. 最小包是普通 zip「TldHacks-v14-最小安装包_只带修改mod！解压到游戏根目录.zip」，直接解压，没有密码。完整版是 4 个分卷「材质包备份.001」到「.004」，下齐放同一个文件夹，右键 .001 用 Bandizip 或 7-Zip 打开，密码 tld2026。
3. 最小包解出来就是下面五样。完整版先进到解出来的那个长名字文件夹里面。把这五样拖到游戏根目录，选覆盖。
   - winhttp.dll
   - MelonLoader 文件夹
   - Mods 文件夹
   - Plugins 文件夹
   - UserData 文件夹
4. 拖的是文件夹里面的东西，不要把那个长名字的文件夹本身拖进去。装对了以后 winhttp.dll 和 tld.exe 是同一级。根目录还有旧包留下的 version.dll 要删掉，两个只留一个。
5. 装完完整版，进 Mods 文件夹双击 `disable_integrated_mods.bat` 跑一次，见 07。最小包里没有这个 bat，用网盘根目录那份，放进 Mods 再双击。
6. 从 Steam 启动游戏。包里带了按 2.61 生成好的程序集，第一次启动黑框里刷字是正常的，一般不用等几分钟。
7. 进存档后按 Tab 打开菜单。

'''

EDITS = {
    '00_索引与回答口径.md': [
        (r'最小包、完整版各下本档的一键安装 ZIP。',
         r'最小包是一个普通 zip，完整版是 4 个分卷（材质包备份.001 到 .004，密码 tld2026），都按 02 手动解压到游戏根目录。12 月 15 日这两档换回了老格式，网盘没有安装 BAT。'),
        (r'7. TLD 最小包和完整版用包内的 BAT。',
         r'7. TLD 最小包和完整版按 02 手动解压到游戏根目录，网盘里没有安装 BAT。'),
        (r'最小包和完整版解压各自 ZIP，双击 TLD一键安装.bat。',
         r'最小包和完整版按 02 的步骤解压到游戏根目录覆盖。'),
        (r'最小包、完整版 ZIP 无密码。', r'最小包 zip 无密码，完整版分卷密码 tld2026。'),
    ],
    '01_下载与版本.md': [
        (r'最小包、完整版的一键安装 ZIP 无密码。', r'最小包 zip 无密码，完整版分卷密码 tld2026。'),
        (r'最小包、完整版选一个，解压下面对应的 ZIP，双击「TLD一键安装.bat」。',
         r'最小包、完整版选一个，按 02 的步骤解压到游戏根目录。'),
        (r'| 1_ 最小安装包 | TLD-v14_Minimal_一键安装.zip | 最小包 | 解压 ZIP，双击 BAT |',
         r'| 1_ 最小安装包 | TldHacks-v14-最小安装包_只带修改mod！解压到游戏根目录.zip | 最小包 | 解压到游戏根目录，无密码，见 02 |'),
        (r'| 1_ 完整版 | TLD-v14_Full_一键安装.zip | 完整版 | 解压 ZIP，双击 BAT |',
         r'| 1_ 完整版 | 材质包备份.001 到 .004 | 完整版 4 个分卷 | 下齐后只点 .001 打开，密码 tld2026，见 02 |'),
        (r'用一键安装器时，缺少 .NET 6 x64 会用随包运行库补装。手动装终极版时，按说明先装 .NET 6 x64，装过跳过。',
         r'最小包、完整版和手动装的终极版，都要先装网盘根目录的 .NET 运行库（0_前置！必须下载安装！那个 exe），装过跳过。'),
        (r'最小包、完整版各下本档的一键安装 ZIP。', r'最小包下一个 zip，完整版下齐 4 个分卷。'),
    ],
    '02_安装_沙盒.md': [
        (r'- 最小包、完整版：解压对应的 V14 一键安装 ZIP，双击「TLD一键安装.bat」。',
         r'- 最小包、完整版：按下面的「步骤」手动解压到游戏根目录。最小包是一个普通 zip，完整版是 4 个分卷。'),
        (r'一键安装器会检查 .NET 6 x64，缺少时用包内的微软离线运行库补装，按 Windows 提示确认。旧模组备份到游戏目录下的「_旧版mod备份」，保留 Mods\ModData、TldHacks 设置和快捷键、传送记录、稀有度设置、自动拾取设置和清单、摆放记录。其他模组和设置从备份按需恢复。',
         r'装之前先装网盘根目录的 .NET 运行库（0_前置！必须下载安装！那个 exe），装过就跳过。从 TldHacks 旧版升级直接覆盖，Mods\ModData 和设置会留着。以前装过别的 mod 或别人整合包的，先把游戏根目录的 Mods、MelonLoader、UserData、UserLibs、Plugins 和 version.dll、winhttp.dll 挪到别处备份再装，免得新旧混在一起，要留的 Mods\ModData 和设置再从备份放回 Mods。'),
        (r'进存档后按菜单快捷键打开 TldHacks（默认 Tab）。' + '\n\n## 装完的目录长什么样',
         r'进存档后按菜单快捷键打开 TldHacks（默认 Tab）。' + '\n\n' + steps + '## 装完的目录长什么样'),
        ('  winhttp.dll              ← 一键安装器写入\n  MelonLoader\\             ← 一键安装器写入\n  Mods\\                    ← 一键安装器写入\n',
         '  winhttp.dll              ← 新拖进来的\n  MelonLoader\\             ← 新拖进来的\n  Plugins\\                 ← 新拖进来的\n  UserData\\                ← 新拖进来的\n  Mods\\                    ← 新拖进来的\n'),
        (r'已装好 V14 的不需要为 12 月 14 日重新分卷而重装。',
         r'已装好 V14 的不需要为 12 月 14 日重新分卷而重装。12 月 15 日最小包、完整版换回老格式，里面的文件和 12 月 13 日的一键安装版一样，已装好的也不用重装。'),
        (reinstall_old, reinstall_new),
        (r'必要时重新运行同档的一键安装器。', r'必要时按上面的步骤把同档包重新解压覆盖一遍。'),
    ],
    '08_故障排查.md': [
        (r'缺失时关游戏，用同档安装器重装或按 02 检查手动解压位置。', r'缺失时关游戏，按 02 把同档包重新解压覆盖，检查解压位置。'),
        (r'V14 沙盒包请重新运行一键安装器，它会检查 .NET 6 x64 并用随包安装程序补装。提示需要重启 Windows 时，重启后再次双击安装器。',
         r'装网盘根目录的 .NET 运行库（0_前置！必须下载安装！那个 exe），提示需要重启 Windows 就重启再进游戏。'),
        (reinstall_old, reinstall_new),
    ],
    '09_存档安全.md': [(reinstall_old, reinstall_new)],
    '10_版本历史.md': [
        (r'### 2026-12-14 终极版重新分卷',
         r'### 2026-12-15 最小包、完整版换回老格式' + '\n\n'
         + r'版本仍为 V14，里面的文件和 12 月 13 日发的一样，已装好的不用重装。两盘不再放一键安装 ZIP。最小包换回普通 zip「TldHacks-v14-最小安装包_只带修改mod！解压到游戏根目录.zip」，完整版换回 4 个分卷「材质包备份.001」到「.004」，密码 tld2026，都按 02 手动解压到游戏根目录。'
         + '\n\n### 2026-12-14 终极版重新分卷'),
        (r'最小版、完整版各用自己的安装 ZIP。', r'最小版、完整版当时各用自己的一键安装 ZIP（12 月 15 日已换回老格式，见上）。'),
    ],
}

os.makedirs(BAK, exist_ok=True)
for name, edits in EDITS.items():
    p = os.path.join(KB, name)
    raw = open(p, 'rb').read()
    crlf = b'\r\n' in raw
    text = raw.decode('utf-8').replace('\r\n', '\n')
    if not os.path.exists(os.path.join(BAK, name)):
        shutil.copy2(p, os.path.join(BAK, name))
    for old, new in edits:
        n = text.count(old)
        assert n == 1, (name, n, old[:40])
        text = text.replace(old, new)
    open(p, 'wb').write((text.replace('\n', '\r\n') if crlf else text).encode('utf-8'))
    print('edited', name, len(edits))

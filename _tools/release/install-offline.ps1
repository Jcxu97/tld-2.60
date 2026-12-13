$ErrorActionPreference = 'Stop'
$launcher = Split-Path -Parent $env:TLD_INSTALLER
$edition = $env:TLD_INSTALL_EDITION
$packageName = '@PACKAGE@'

function Install-Runtime {
    $dotnet = Join-Path $env:ProgramW6432 'dotnet\dotnet.exe'
    function Has-Runtime {
        return (Test-Path -LiteralPath $dotnet) -and (@(& $dotnet --list-runtimes | Where-Object { $_ -match '^Microsoft\.NETCore\.App 6\.0\.\d+ ' }).Count -gt 0)
    }

    if (Has-Runtime) { Write-Host '.NET 6 x64 已安装，跳过。'; return }
    $installer = Join-Path $launcher 'dotnet-runtime-6.0.36-win-x64.exe'
    if (-not (Test-Path -LiteralPath $installer -PathType Leaf)) { throw '缺少包内的 .NET 6 x64 安装文件，请完整解压一键安装目录。' }
    Write-Host '正在安装包内的 .NET 6 x64 运行库。'
    $result = Start-Process -FilePath $installer -ArgumentList '/install','/quiet','/norestart' -Verb RunAs -Wait -PassThru
    if ($result.ExitCode -in 3010,1641) { throw '运行库需要重启 Windows。重启后再次运行安装器。' }
    if ($result.ExitCode -ne 0 -or -not (Has-Runtime)) { throw ".NET 6 x64 未安装成功，退出码：$($result.ExitCode)。" }
}

function Move-Root($source, $target) {
    # Windows PowerShell Move-Item can move a directory file by file when a child is locked.
    if ([IO.Directory]::Exists($source)) { [IO.Directory]::Move($source, $target) }
    else { [IO.File]::Move($source, $target) }
}

function Find-Game {
    $steam = (Get-ItemProperty 'HKCU:\Software\Valve\Steam' -Name SteamPath -ErrorAction SilentlyContinue).SteamPath
    if (-not $steam) { return }
    $libraries = @($steam)
    $vdf = Join-Path $steam 'steamapps\libraryfolders.vdf'
    if (Test-Path -LiteralPath $vdf) {
        $libraries += [regex]::Matches([IO.File]::ReadAllText($vdf), '"path"\s+"([^"]+)"') |
            ForEach-Object { $_.Groups[1].Value -replace '\\\\','\' }
    }
    foreach ($library in $libraries) {
        $manifest = Join-Path $library 'steamapps\appmanifest_305620.acf'
        if (-not (Test-Path -LiteralPath $manifest)) { continue }
        $match = [regex]::Match([IO.File]::ReadAllText($manifest), '"installdir"\s+"([^"]+)"')
        if ($match.Success) {
            $candidate = Join-Path $library ('steamapps\common\' + $match.Groups[1].Value)
            if (Test-Path -LiteralPath (Join-Path $candidate 'tld.exe')) { return $candidate }
        }
    }
}

try {
    $file = Join-Path $launcher $packageName
    $parent = Split-Path -Parent $launcher
    if ($edition -eq 'Ultimate' -and $parent) {
        $other = Join-Path $parent $packageName
        if (Test-Path -LiteralPath $other -PathType Leaf) {
            if (Test-Path -LiteralPath $file -PathType Leaf) { throw "找到两套分卷，请只保留一套：$file 和 $other" }
            $file = $other
        }
    }
    if (-not (Test-Path -LiteralPath $file -PathType Leaf)) { throw "未找到 $packageName，请完整解压对应版本的安装包。" }
    $pack = Get-Item -LiteralPath $file
    $zip = Join-Path $launcher '7zr.exe'
    if (-not (Test-Path -LiteralPath $zip -PathType Leaf)) { throw '缺少随包附带的 7zr.exe，请完整解压一键安装目录。' }
    $game = $env:TLD_GAME_DIR
    if (-not $game) { $game = Find-Game }
    if (-not $game) { $game = (Read-Host '请输入含有 tld.exe 的游戏目录').Trim('"') }
    if (-not $game -or -not (Test-Path -LiteralPath (Join-Path $game 'tld.exe') -PathType Leaf) -or
        -not (Test-Path -LiteralPath (Join-Path $game 'GameAssembly.dll') -PathType Leaf)) { throw '未找到游戏本体，请确认游戏目录。' }
    $game = (Resolve-Path -LiteralPath $game).Path
    $versionFile = Join-Path $game 'tld_Data\StreamingAssets\version.txt'
    $actual = if (Test-Path -LiteralPath $versionFile -PathType Leaf) { [IO.File]::ReadAllText($versionFile).Trim() } else { '缺少 version.txt' }
    if ($actual -ne '2.61 191146 S') { throw "仅适用 Steam 2.61 191146 S。当前目录：$game，检测结果：$actual" }
    if (Get-Process -Name tld -ErrorAction SilentlyContinue) { throw '请退出游戏后再次运行安装器。' }

    Install-Runtime
    Write-Host "开始解压：$($pack.Name)"
    $stage = Join-Path $game ('_TLD待安装-' + [Guid]::NewGuid())
    New-Item -ItemType Directory -Path $stage | Out-Null
    try {
        & $zip x -y -bso0 -bsp0 "-o$stage" -- $pack.FullName | Out-Host
        if ($LASTEXITCODE -ne 0) { throw '解压失败。请确认所有分卷都已下齐，且同一目录里没有混入旧分卷。' }
        $required = @('Mods\TldHacks.dll','winhttp.dll','MelonLoader\net6\MelonLoader.runtimeconfig.json')
        foreach ($item in $required) {
            if (-not (Test-Path -LiteralPath (Join-Path $stage $item) -PathType Leaf)) { throw "整合包缺少 $item。" }
        }
        $rootsToInstall = @('Mods','MelonLoader','UserData','UserLibs','Plugins','winhttp.dll')
        $backup = Join-Path $game ('_旧版mod备份\' + (Get-Date -Format 'yyyyMMdd-HHmmss-fff'))
        $saved = [Collections.Generic.List[string]]::new()
        $added = [Collections.Generic.List[string]]::new()
        try {
            foreach ($name in $rootsToInstall + @('version.dll','version.dll.old')) {
                $original = Join-Path $game $name
                if (-not (Test-Path -LiteralPath $original)) { continue }
                if (-not (Test-Path -LiteralPath $backup)) { New-Item -ItemType Directory -Path $backup | Out-Null }
                Move-Root $original (Join-Path $backup $name)
                $saved.Add($name)
            }
            foreach ($entry in 'ModData','TldHacks.json','TldHacks_Transitions.txt','RarityRework.json','ItemPicker.json','ItemPickerCustomList.txt','PerfectPlacement.poses.txt') {
                $old = Join-Path $backup "Mods\$entry"
                if (Test-Path -LiteralPath $old) { Copy-Item -LiteralPath $old -Destination (Join-Path $stage 'Mods') -Recurse -Force }
            }
            foreach ($name in $rootsToInstall) {
                $incoming = Join-Path $stage $name
                if (-not (Test-Path -LiteralPath $incoming)) { continue }
                Move-Root $incoming (Join-Path $game $name)
                $added.Add($name)
            }
        } catch {
            foreach ($name in $added) { Move-Root (Join-Path $game $name) (Join-Path $stage $name) }
            foreach ($name in $saved) { Move-Root (Join-Path $backup $name) (Join-Path $game $name) }
            throw
        }
        Write-Host "安装成功：$($pack.Name)。现在可以从 Steam 启动游戏。" -ForegroundColor Green
        if ($saved.Count) { Write-Host "旧模组备份：$backup" }
    } finally {
        $cleanup = (Resolve-Path -LiteralPath $stage).Path
        if ((Split-Path -Parent $cleanup) -eq $game -and (Split-Path -Leaf $cleanup).StartsWith('_TLD待安装-')) {
            Remove-Item -LiteralPath $cleanup -Recurse -Force
        }
    }
} catch {
    Write-Host $_.Exception.Message -ForegroundColor Red
    exit 1
}

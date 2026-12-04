[CmdletBinding()]
param(
    [Parameter(Mandatory = $true)]
    [string]$BuildPath,

    [Parameter(Mandatory = $true)]
    [string]$OutputDirectory
)

$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
Add-Type -AssemblyName System.IO.Compression.FileSystem

$buildRoot = (Resolve-Path -LiteralPath $BuildPath).Path
$infoPath = Join-Path $buildRoot 'build-info.json'
$info = Get-Content -LiteralPath $infoPath -Raw | ConvertFrom-Json
if ($info.developmentBuild -ne $false -or $info.platform -ne 'Windows-x64' -or
    $info.version -notmatch '^\d+\.\d+\.\d+$' -or $info.sourceCommit -notmatch '^[0-9a-f]{40}$') {
    throw '配布用Windowsビルドのbuild-info.jsonが必要です。'
}

foreach ($required in @('TankTown.exe', 'UnityPlayer.dll', 'TankTown_Data', 'MonoBleedingEdge')) {
    if (!(Test-Path -LiteralPath (Join-Path $buildRoot $required))) {
        throw "必要な配布ファイルがありません: $required"
    }
}

$outputRoot = [System.IO.Path]::GetFullPath($OutputDirectory)
[System.IO.Directory]::CreateDirectory($outputRoot) | Out-Null
$packageName = "TankTown-v$($info.version)-Windows-x64"
$archivePath = Join-Path $outputRoot "$packageName.zip"
$checksumPath = "$archivePath.sha256"
if ((Test-Path -LiteralPath $archivePath) -or (Test-Path -LiteralPath $checksumPath)) {
    throw "同じバージョンの配布物が既に存在します: $archivePath"
}

$stagingRoot = Join-Path $outputRoot (".staging-" + [Guid]::NewGuid().ToString('N'))
$gameRoot = Join-Path $stagingRoot 'TankTown'
[System.IO.Directory]::CreateDirectory($gameRoot) | Out-Null
$allowed = @('TankTown.exe', 'UnityPlayer.dll', 'TankTown_Data', 'MonoBleedingEdge',
    'D3D12', 'UnityCrashHandler64.exe', 'WinPixEventRuntime.dll', 'build-info.json', 'microbit-controller.json', '接続診断.cmd')
foreach ($name in $allowed) {
    $sourcePath = Join-Path $buildRoot $name
    if (Test-Path -LiteralPath $sourcePath) {
        Copy-Item -LiteralPath $sourcePath -Destination $gameRoot -Recurse
    }
}

foreach ($relative in @('docs/microbit-controller.md', 'docs/control-tuning.md', 'docs/card-menu.md', 'docs/NotoFonts-LICENSE.txt', 'hardware/microbit/main.py')) {
    $sourcePath = Join-Path $buildRoot $relative
    if (!(Test-Path -LiteralPath $sourcePath)) { throw "コントローラーの配布ファイルがありません: $relative" }
    $destination = Join-Path $gameRoot $relative
    [System.IO.Directory]::CreateDirectory([System.IO.Path]::GetDirectoryName($destination)) | Out-Null
    Copy-Item -LiteralPath $sourcePath -Destination $destination
}
if (!(Test-Path -LiteralPath (Join-Path $gameRoot 'microbit-controller.json'))) {
    throw 'コントローラー設定ファイルがありません。'
}
if (!(Test-Path -LiteralPath (Join-Path $gameRoot '接続診断.cmd'))) {
    throw '接続診断の起動ファイルがありません。'
}

$instructions = @"
TANK TOWN v$($info.version) / Windows 64bit

遊び方
1. ZIPを右クリックして「すべて展開」してください。
2. TankTownフォルダ内のTankTown.exeを起動します。Unityは不要です。
3. ハンドルの左右、A/Dまたは左右矢印でカードを回し、中央の街を選びます。
4. 砲撃ボタン、SpaceまたはEnterで中央のカードを決定します。
   タイトル・遊び方・リザルト・一時停止は同じカード操作です。

前進: 自動
左右のハンドル: A / D、または左右矢印
砲撃・所持しているレーザーや巨大爆弾を使用: Space / J / K
一時停止: Esc
詳しい操作: タイトルの「あそびかた」
BGM・効果音の大きさ: タイトルの「せってい」（ハンドルで大きさを変え、ボタンで次へ）
リザルト: 左右で「もういちど」「きろく」「タイトルへ」を選び、ボタンで決定
終了: Alt+F4（標準は全画面表示）

Bluetoothハンドル（Windowsにペアリング済みのBLE UART／Bluetooth COMが対象）
1. WindowsのBluetooth設定からコントローラーをペアリングします。
2. コントローラー側で「角度,ピエゾ値」と改行を続けて送信してください。
3. ゲームは自動でBLE UARTとBluetooth COMを探し、受信するとハンドルと砲撃に反映します。
4. F7で操作感の調整画面を開き、感度や砲撃の閾値を変更できます。
   画面の先頭でメニュー感度を調整し、下部の「適用」または「適用して保存」を押してください。
   調整画面を開いている間もゲームと制限時間は進みます。
   設定の詳しい説明はdocs/control-tuning.mdを参照してください。
   初期値: 角度の送信値±1023で最大旋回、砲撃350以上、再受付180以下。
詳しくはdocs/microbit-controller.mdを参照してください。
既存の送信プログラムはそのまま使ってください。同梱main.pyは旧USB方式専用です。

旋回・砲撃ができないとき
1. ゲームを閉じて、接続診断.cmdを起動します（ゲーム中のF8でも診断を開けます）。
2. 受信bytes・有効行・最後の文字列・ピエゾの値と砲撃判定を確認します。
3. 「診断をコピー」の内容と送信側のコードを開発者に伝えてください。

TankTown_Data、UnityPlayer.dll、MonoBleedingEdgeなどは起動に必要です。
exeだけ取り出さず、同梱フォルダごと保持してください。
更新は新しいZIPを別フォルダへ展開してください。
ランキングは同じPC・Windowsユーザーなら引き継ぎます。

音楽: 魔王魂（https://maou.audio/）、甘茶の音楽工房（https://amachamusic.chagasi.com/）
効果音: 効果音ラボ（https://soundeffect-lab.info/）

最新バージョン: https://github.com/Negi310/mission2026-game/releases/latest
ソース: $($info.sourceCommit)
Unity: $($info.unityVersion)
"@
$encoding = New-Object System.Text.UTF8Encoding($false)
[System.IO.File]::WriteAllText((Join-Path $gameRoot '遊び方.txt'), $instructions, $encoding)
[System.IO.Compression.ZipFile]::CreateFromDirectory($stagingRoot, $archivePath,
    [System.IO.Compression.CompressionLevel]::Optimal, $false)
$archiveHash = (Get-FileHash -LiteralPath $archivePath -Algorithm SHA256).Hash.ToLowerInvariant()
[System.IO.File]::WriteAllText($checksumPath, "$archiveHash  $packageName.zip`n", $encoding)

# 展開された各ファイルは、後の起動検証に使えるよう残す。
[pscustomobject]@{
    Archive = $archivePath
    Checksum = $checksumPath
    StagingDirectory = $stagingRoot
    Version = $info.version
    SourceCommit = $info.sourceCommit
    Bytes = (Get-Item -LiteralPath $archivePath).Length
    SHA256 = $archiveHash
}

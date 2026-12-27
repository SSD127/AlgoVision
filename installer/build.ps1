# AlgoVision kurulum dosyasini uretir: installer/Output/AlgoVision_Setup.exe
# Gerekenler: .NET 9 SDK, DevExpress 26.1, Inno Setup 6 ve kurulu services/PolyMetric/.venv (setup.ps1).
$ErrorActionPreference = 'Stop'
$root  = Split-Path $PSScriptRoot
$stage = Join-Path $env:TEMP 'AlgoVisionSetup'
$app   = Join-Path $stage 'app'
$venv  = Join-Path $root 'services\PolyMetric\.venv'

if (-not (Test-Path "$venv\Scripts\python.exe")) { throw 'Once services/PolyMetric/setup.ps1 calistirilmali.' }
$iscc = @("$env:LOCALAPPDATA\Programs\Inno Setup 6\ISCC.exe", "${env:ProgramFiles(x86)}\Inno Setup 6\ISCC.exe") | Where-Object { Test-Path $_ } | Select-Object -First 1
if (-not $iscc) { throw 'Inno Setup 6 bulunamadi (https://jrsoftware.org/isinfo.php).' }

function Copy-Tree($from, $to, [string[]]$options) {
    robocopy $from $to /E /NFL /NDL /NJH /NJS /NP /MT:8 @options | Out-Null
    if ($LASTEXITCODE -ge 8) { throw "Kopyalanamadi: $from" }
}

if (Test-Path $stage) { Remove-Item $stage -Recurse -Force }

# 1. Uygulama: .NET calisma zamani dahil
dotnet publish "$root\src\AlgoVision.UI\AlgoVision.UI.csproj" -c Release -r win-x64 --self-contained true -p:DebugType=none -o $app -v q --nologo
if ($LASTEXITCODE -ne 0) { throw 'Yayimlama basarisiz.' }

# 2. API anahtari ve gelistirme veritabani pakete girmez
Get-ChildItem $app -Recurse -File | Where-Object { $_.Name -like 'appsettings.*' -or $_.Name -like '*.db*' } | Remove-Item -Force

# 3. PolyMetric ve tasinabilir Python (.venv baska bilgisayarda calismaz)
$service = "$app\services\PolyMetric"
$python  = "$service\python"
$base    = ((Get-Content "$venv\pyvenv.cfg") -match '^home\s*=')[0].Split('=', 2)[1].Trim()
Copy-Tree "$root\services\PolyMetric\backend" "$service\backend" @('/XD', '__pycache__', 'tests', '.pytest_cache', '/XF', '*.env', '.env')
Copy-Item "$root\services\PolyMetric\README.md" $service
Copy-Tree $base $python @('/XD', '__pycache__', 'Doc', 'include', 'libs', 'site-packages', 'idlelib', 'ensurepip', 'tkinter', 'test', 'Scripts', 'tcl')
Copy-Tree "$venv\Lib\site-packages" "$python\Lib\site-packages" @('/XD', '__pycache__', 'pip', 'pip-*', 'pytest', '_pytest', 'pytest-*', 'pygments', 'pygments-*')

# Onceden derlenmis .pyc dosyalari ilk acilisi hizlandirir. Kurulum dosya saatini degistirebilir; bu yuzden saat denetimi yok.
& "$python\python.exe" -m compileall -q -j 4 --invalidation-mode unchecked-hash "$python\Lib" "$service\backend"
if ($LASTEXITCODE -ne 0) { throw 'Python dosyalari derlenemedi.' }

# 4. Internetsiz deneme icin ornek projeler
Copy-Tree "$root\samples" "$app\samples" @()

# 5. Kurulum dosyasi
& $iscc /Q "/DStage=$app" "$PSScriptRoot\AlgoVision.iss"
if ($LASTEXITCODE -ne 0) { throw 'Inno Setup derlemesi basarisiz.' }
Get-Item "$PSScriptRoot\Output\AlgoVision_Setup.exe" | Select-Object FullName, @{ n = 'MB'; e = { [math]::Round($_.Length / 1MB, 1) } }

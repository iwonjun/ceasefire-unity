# GitHub Release에서 Unity가 읽는 생성물(메시, 텍스처, 프리팹)을 받아 제자리에 푼다.
# 저장소를 새로 받은 뒤 한 번 실행한다. GitHub CLI(gh)에 로그인돼 있어야 한다.
#   powershell -ExecutionPolicy Bypass -File Tools/restore_generated.ps1
param([string]$Tag = "")
$ErrorActionPreference = "Stop"
$root = Split-Path $PSScriptRoot -Parent
Set-Location $root
if (-not $Tag) { $Tag = (Get-Content "Tools/generated_release.txt" -TotalCount 1).Trim() }
$target = "Unity/Assets/Game/Generated"
if (Test-Path "$target/Surfaces.asset") {
    Write-Host "이미 있습니다: $target  (다시 받으려면 이 폴더를 먼저 지우십시오)"; exit 0
}
New-Item -ItemType Directory -Force "Downloads" | Out-Null
Write-Host "받는 중: Release $Tag / Unity_Generated.zip"
gh release download $Tag -p "Unity_Generated.zip" -D "Downloads" --clobber
if ($LASTEXITCODE -ne 0) { throw "내려받지 못했습니다. gh auth status를 확인하십시오." }
$want = (Get-Content "Tools/generated_release.txt")[1].Trim()
$have = (Get-FileHash "Downloads/Unity_Generated.zip" -Algorithm SHA256).Hash.ToLower()
if ($want -ne $have) { throw "파일이 다릅니다. 기대 $want, 실제 $have" }
& "$env:SystemRoot\System32\tar.exe" -xf "Downloads/Unity_Generated.zip" -C "Unity/Assets/Game"
if ($LASTEXITCODE -ne 0) { throw "압축을 풀지 못했습니다." }
Write-Host "끝났습니다. Unity Hub에서 Unity 폴더를 여십시오."

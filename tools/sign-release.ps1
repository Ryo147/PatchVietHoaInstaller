# Gộp các bước phát hành sau khi đã push tag: đợi CI -> tải -> ký -> upload .sig -> ghi chú.
# Dùng:  .\tools\sign-release.ps1 4.4.3
# Cần: gh đã đăng nhập (gh auth login), file khoa-bi-mat.txt ở thư mục gốc repo (hoặc -Key <đường dẫn>).
# Ghi chú phát hành lấy từ release-notes/<tag>.txt nếu có file đó.
param(
    [Parameter(Mandatory)][string]$Tag,
    [string]$Key = 'khoa-bi-mat.txt',
    [string]$Repo = 'Ryo147/PatchVietHoaInstaller'
)
$ErrorActionPreference = 'Stop'
$keyPath = (Resolve-Path $Key).Path   # báo lỗi rõ nếu thiếu khoá
Set-Location (Split-Path $PSScriptRoot -Parent)
$assets = @('PatchVietHoaInstaller_win-x64.exe', 'PatchVietHoaInstaller_linux-x64.zip')
function Step($m) { Write-Host "==> $m" -ForegroundColor Cyan }
function Check($what) { if ($LASTEXITCODE -ne 0) { throw "Lỗi ở bước: $what" } }

Step "Đợi release $Tag có đủ file (CI build xong)"
$ready = $false
for ($i = 0; $i -lt 60 -and -not $ready; $i++) {
    $ErrorActionPreference = 'Continue'
    $names = @(gh release view $Tag -R $Repo --json assets -q '.assets[].name' 2>$null)
    $code = $LASTEXITCODE
    $ErrorActionPreference = 'Stop'
    if ($code -eq 0 -and -not ($assets | Where-Object { $names -notcontains $_ })) { $ready = $true }
    else { Write-Host "  chưa có, đợi 20 giây..."; Start-Sleep 20 }
}
if (-not $ready) { throw "Sau 20 phút release $Tag vẫn chưa đủ file. Kiểm tra tab Actions." }

Step "Tải file về thư mục dist (xoá dist cũ)"
if (Test-Path dist) { Remove-Item -Recurse -Force dist }
foreach ($a in $assets) { gh release download $Tag -R $Repo -D dist --pattern $a; Check "tải $a" }

Step "Ký"
dotnet run --project tools/ReleaseSigner -c Release -- sign $keyPath $Tag ($assets | ForEach-Object { "dist/$_" })
Check "ký"

Step "Upload chữ ký"
gh release upload $Tag ($assets | ForEach-Object { "dist/$_.sig" }) -R $Repo --clobber
Check "upload .sig"

$notes = "release-notes/$Tag.txt"
if (Test-Path $notes) {
    Step "Cập nhật ghi chú phát hành"
    gh release edit $Tag -R $Repo --notes-file $notes
    Check "ghi chú"
} else { Write-Host "Không có $notes, giữ ghi chú tự sinh." }

Step "Xong. Mở trang Releases kiểm tra đủ 4 file (.exe, .zip, 2 file .sig)."

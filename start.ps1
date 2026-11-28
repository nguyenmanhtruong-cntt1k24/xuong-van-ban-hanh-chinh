param([switch]$Build)
$ErrorActionPreference = 'Stop'
Set-Location -LiteralPath $PSScriptRoot
if (-not $env:ConnectionStrings__DefaultConnection) {
    throw 'Cần đặt biến ConnectionStrings__DefaultConnection trỏ tới database SQL Server đã chuẩn bị. Xem README.md.'
}
if ($Build) {
    Push-Location frontend
    try {
        & npm.cmd ci
        if ($LASTEXITCODE -ne 0) { throw 'Không cài được frontend.' }
        & npm.cmd run build
        if ($LASTEXITCODE -ne 0) { throw 'Frontend build thất bại.' }
    } finally { Pop-Location }
}
Write-Host 'Khởi chạy API tại http://localhost:5080. Giữ cửa sổ này mở.'
Write-Host 'Chạy frontend trong terminal thứ hai theo README.md.'
& dotnet run --project backend --urls http://localhost:5080
if ($LASTEXITCODE -ne 0) { throw 'Backend đã dừng với lỗi.' }

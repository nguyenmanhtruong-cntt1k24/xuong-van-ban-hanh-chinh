param(
    [string]$Server = 'localhost\SQL2025',
    [string]$Database = 'XuongVanBanDotnet_20261127_Verified',
    [int]$Port = 5080,
    [switch]$Rebuild
)
$ErrorActionPreference = 'Stop'
Set-Location -LiteralPath $PSScriptRoot
if ($Port -lt 1024 -or $Port -gt 65535) { throw 'Cổng cần từ 1024 đến 65535.' }
if (-not $env:ConnectionStrings__DefaultConnection) {
    # Windows Authentication: no password is stored in the script.
    $sqlConfig = [System.Data.SqlClient.SqlConnectionStringBuilder]::new()
    $sqlConfig['Data Source'] = $Server
    $sqlConfig['Initial Catalog'] = $Database
    $sqlConfig['Integrated Security'] = $true
    $sqlConfig['Encrypt'] = $true
    $sqlConfig['TrustServerCertificate'] = $true
    $env:ConnectionStrings__DefaultConnection = $sqlConfig.ConnectionString
}
$runtimeDirectory = Join-Path $PSScriptRoot 'local-runtime'
if ($Rebuild -or -not (Test-Path -LiteralPath (Join-Path $runtimeDirectory 'VanBan.Api.dll')) -or -not (Test-Path -LiteralPath (Join-Path $runtimeDirectory 'wwwroot/index.html'))) {
    if ($Rebuild -or -not (Test-Path -LiteralPath (Join-Path $PSScriptRoot 'frontend/dist/index.html'))) {
    Push-Location frontend
    try {
        if (-not (Test-Path -LiteralPath 'node_modules/vite/bin/vite.js')) {
        & npm.cmd install --prefer-offline
        if ($LASTEXITCODE -ne 0) { throw 'Không cài được thư viện frontend.' }
        }
        & npm.cmd run build
        if ($LASTEXITCODE -ne 0) { throw 'Frontend build thất bại.' }
    } finally { Pop-Location }
    }
    & dotnet publish backend/VanBan.Api.csproj -c Release -o $runtimeDirectory
    if ($LASTEXITCODE -ne 0) { throw 'Backend build thất bại.' }
    $webRoot = Join-Path $runtimeDirectory 'wwwroot'
    New-Item -ItemType Directory -Path $webRoot -Force | Out-Null
    Copy-Item -Path (Join-Path $PSScriptRoot 'frontend/dist/*') -Destination $webRoot -Recurse -Force
}
Write-Host ('Mở http://localhost:' + $Port + '. Giữ cửa sổ này mở; Ctrl+C để dừng.')
Push-Location -LiteralPath $runtimeDirectory
try {
    & dotnet ./VanBan.Api.dll --urls ('http://127.0.0.1:' + $Port)
    if ($LASTEXITCODE -ne 0) { throw 'Ứng dụng dừng với lỗi.' }
} finally { Pop-Location }

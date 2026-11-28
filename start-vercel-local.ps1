param(
    [string]$Server = 'localhost\SQL2025',
    [string]$Database = 'XuongVanBanDotnet_20261127_Online',
    [ValidateRange(1024,65535)][int]$Port = 5082,
    [string[]]$PublicOrigins = @('https://xuong-van-ban-hanh-chinh.vercel.app','https://xuong-van-ban-hanh-chinh-nguyenmanhtruong-cntt1k24s-projects.vercel.app'),
    [string]$CloudflaredPath = '',
    [switch]$Resume
)
$ErrorActionPreference = 'Stop'
Set-Location -LiteralPath $PSScriptRoot
foreach ($origin in $PublicOrigins) {
    $uri = $null
    if (-not [Uri]::TryCreate($origin,[UriKind]::Absolute,[ref]$uri) -or $uri.Scheme -ne 'https' -or $uri.UserInfo -or $uri.Query -or $uri.Fragment -or $uri.AbsolutePath -ne '/' -or $origin.EndsWith('/') -or $uri.IsLoopback) { throw 'PublicOrigins phải là HTTPS origin chính xác, không đường dẫn hoặc dấu / cuối.' }
}
if ($PublicOrigins.Count -eq 0) { throw 'Cần ít nhất một public origin.' }
$privateRoot = Join-Path $PSScriptRoot 'private'
New-Item -ItemType Directory -Path $privateRoot -Force | Out-Null
$latestPath = Join-Path $privateRoot 'vercel-local-latest.json'
if (Test-Path -LiteralPath $latestPath) {
    $previous = Get-Content -LiteralPath $latestPath -Raw -Encoding UTF8 | ConvertFrom-Json
    if ($previous.owner -ne 'vanban-dotnet-vercel-launcher-v1') { throw 'File trạng thái không thuộc launcher; không ghi đè.' }
    if ($Resume) {
        $backendProcess = Get-CimInstance Win32_Process -Filter ('ProcessId=' + [int]$previous.backendPid)
        $tunnelProcess = Get-CimInstance Win32_Process -Filter ('ProcessId=' + [int]$previous.tunnelPid)
        $expectedDll = Join-Path $previous.runtime 'VanBan.Api.dll'
        if (-not $backendProcess -or -not $tunnelProcess -or -not $backendProcess.CommandLine.Contains($expectedDll) -or -not $backendProcess.CommandLine.Contains(('http://127.0.0.1:' + $previous.port)) -or -not [string]::Equals($tunnelProcess.ExecutablePath,$previous.cloudflared,[StringComparison]::OrdinalIgnoreCase) -or -not $tunnelProcess.CommandLine.Contains(('http://127.0.0.1:' + $previous.port))) { throw 'PID/command/path không còn khớp state; không nhận lại tiến trình.' }
        $resumeHeaders=@{'X-Local-Backend-Token'=$previous.secret;'Origin'=$previous.publicOrigins[0]}
        $resumeHealth=Invoke-RestMethod -Uri ('http://localhost:' + $previous.port + '/api/health') -Headers $resumeHeaders -TimeoutSec 8
        if ($resumeHealth.status -ne 'ready' -or $resumeHealth.engine -ne 'sqlserver') { throw 'Backend cũ chưa sẵn sàng; không tạo tiến trình mới.' }
        for ($attempt=0;$attempt -lt 90;$attempt++) {
            $resumeLog=if (Test-Path -LiteralPath $previous.tunnelError) { Get-Content -LiteralPath $previous.tunnelError -Raw } else { '' }
            if ($resumeLog) {
                $resumeMatch=[Regex]::Match($resumeLog,'https://[a-z0-9-]+\.trycloudflare\.com')
                if ($resumeMatch.Success) {
                    $previous.tunnelUrl=$resumeMatch.Value
                    $resumeJson=$previous | ConvertTo-Json -Depth 5
                    [IO.File]::WriteAllText($previous.statePath,$resumeJson,[Text.UTF8Encoding]::new($false))
                    [IO.File]::WriteAllText($latestPath,$resumeJson,[Text.UTF8Encoding]::new($false))
                    Write-Output ('Đã nhận lại backend/tunnel hiện hữu: ' + $previous.tunnelUrl)
                    Write-Output ('State riêng tư: ' + $previous.statePath)
                    return
                }
            }
            Start-Sleep -Seconds 1
        }
        throw 'Chưa thấy URL tunnel của tiến trình hiện tại; không tạo hoặc dừng tiến trình.'
    }
    foreach ($processId in @($previous.backendPid,$previous.tunnelPid)) {
        if ($processId -and (Get-Process -Id $processId -ErrorAction SilentlyContinue)) { throw 'Có tiến trình của lần chạy trước còn hoạt động. Kiểm tra PID/command/path từ file trạng thái; script không tự dừng tiến trình.' }
    }
}
if ($Resume) { throw 'Không có state hiện hữu để nhận lại.' }
$listener = [System.Net.Sockets.TcpListener]::new([System.Net.IPAddress]::Loopback,$Port)
try { $listener.Start() } catch { throw ('Cổng ' + $Port + ' đang dùng; không chạm tiến trình hiện tại.') } finally { $listener.Stop() }
if (-not $CloudflaredPath) {
    $candidate = Get-ChildItem -LiteralPath (Join-Path (Split-Path $PSScriptRoot -Parent) 'tools-local') -Filter 'cloudflared-*.exe' | Sort-Object Name -Descending | Select-Object -First 1
    if (-not $candidate) { throw 'Không tìm thấy cloudflared chính thức trong tools-local.' }
    $CloudflaredPath = $candidate.FullName
}
$CloudflaredPath = (Resolve-Path -LiteralPath $CloudflaredPath).Path
$dotnet = (Get-Command dotnet -ErrorAction Stop).Source
$stamp = (Get-Date -Format 'yyyyMMdd-HHmmss') + '-' + [Guid]::NewGuid().ToString('N').Substring(0,8)
$runtime = Join-Path $privateRoot ('vercel-runtime-' + $stamp)
& $dotnet publish (Join-Path $PSScriptRoot 'backend/VanBan.Api.csproj') -c Release -o $runtime
if ($LASTEXITCODE -ne 0) { throw 'Publish backend thất bại.' }
$bytes = [byte[]]::new(32)
$rng = [System.Security.Cryptography.RandomNumberGenerator]::Create()
try { $rng.GetBytes($bytes) } finally { $rng.Dispose() }
$secret = ([BitConverter]::ToString($bytes)).Replace('-','').ToLowerInvariant()
$sqlConfig = [System.Data.SqlClient.SqlConnectionStringBuilder]::new()
$sqlConfig['Data Source'] = $Server
$sqlConfig['Initial Catalog'] = $Database
$sqlConfig['Integrated Security'] = $true
$sqlConfig['Encrypt'] = $true
$sqlConfig['TrustServerCertificate'] = $true
$sqlConfig['Connect Timeout'] = 8
$statePath = Join-Path $privateRoot ('vercel-state-' + $stamp + '.json')
$state = [ordered]@{
    owner='vanban-dotnet-vercel-launcher-v1';created=(Get-Date).ToUniversalTime().ToString('o');database=$Database;server=$Server;port=$Port
    publicOrigins=$PublicOrigins;secret=$secret;backendPid=$null;tunnelPid=$null;tunnelUrl=$null
    runtime=$runtime;cloudflared=$CloudflaredPath
    backendLog=(Join-Path $privateRoot ('backend-' + $stamp + '.log'))
    backendError=(Join-Path $privateRoot ('backend-' + $stamp + '-error.log'))
    tunnelLog=(Join-Path $privateRoot ('tunnel-' + $stamp + '.log'))
    tunnelError=(Join-Path $privateRoot ('tunnel-' + $stamp + '-error.log'))
    statePath=$statePath
}
function Save-OwnState {
    $json = $state | ConvertTo-Json -Depth 5
    [IO.File]::WriteAllText($statePath,$json,[Text.UTF8Encoding]::new($false))
    [IO.File]::WriteAllText($latestPath,$json,[Text.UTF8Encoding]::new($false))
}
Save-OwnState
$environmentNames = @('ConnectionStrings__DefaultConnection','ASPNETCORE_ENVIRONMENT','DOTNET_ENVIRONMENT','ASPNETCORE_FORWARDEDHEADERS_ENABLED','Tunnel__Enabled','Tunnel__Secret','Tunnel__Host') + @(Get-ChildItem Env: | Where-Object Name -like 'Tunnel__PublicOrigins__*' | ForEach-Object Name) + @(for ($i=0;$i -lt $PublicOrigins.Count;$i++) { 'Tunnel__PublicOrigins__' + $i })
$savedEnvironment = @{}
foreach ($name in ($environmentNames | Select-Object -Unique)) { $savedEnvironment[$name] = [Environment]::GetEnvironmentVariable($name,'Process'); [Environment]::SetEnvironmentVariable($name,$null,'Process') }
try {
    $env:ConnectionStrings__DefaultConnection=$sqlConfig.ConnectionString
    $env:ASPNETCORE_ENVIRONMENT='Production';$env:DOTNET_ENVIRONMENT='Production'
    $env:Tunnel__Enabled='true';$env:Tunnel__Secret=$secret;$env:Tunnel__Host=('localhost:' + $Port)
    for ($i=0;$i -lt $PublicOrigins.Count;$i++) { [Environment]::SetEnvironmentVariable(('Tunnel__PublicOrigins__' + $i),$PublicOrigins[$i],'Process') }
    $backend = Start-Process -FilePath $dotnet -ArgumentList @(('"' + (Join-Path $runtime 'VanBan.Api.dll') + '"'),'--urls',('http://127.0.0.1:' + $Port)) -WorkingDirectory $runtime -WindowStyle Hidden -RedirectStandardOutput $state.backendLog -RedirectStandardError $state.backendError -PassThru
    $state.backendPid=$backend.Id;Save-OwnState
} finally { foreach ($name in $savedEnvironment.Keys) { [Environment]::SetEnvironmentVariable($name,$savedEnvironment[$name],'Process') } }
$headers = @{'X-Local-Backend-Token'=$secret;'Origin'=$PublicOrigins[0]}
$ready=$false
for ($attempt=0;$attempt -lt 20;$attempt++) {
    if ($backend.HasExited) { throw ('Backend đã dừng. Xem log riêng trong ' + $statePath) }
    try {
        $health=Invoke-RestMethod -Uri ('http://localhost:' + $Port + '/api/health') -Headers $headers -TimeoutSec 4
        if ($health.status -eq 'ready' -and $health.engine -eq 'sqlserver') { $ready=$true;break }
    } catch { }
    Start-Sleep -Milliseconds 500
}
if (-not $ready) { throw ('Backend chưa sẵn sàng. Giữ nguyên PID để kiểm tra; state: ' + $statePath) }
$tunnel = Start-Process -FilePath $CloudflaredPath -ArgumentList @('tunnel','--no-autoupdate','--protocol','http2','--url',('http://127.0.0.1:' + $Port),'--http-host-header',('localhost:' + $Port)) -WorkingDirectory $PSScriptRoot -WindowStyle Hidden -RedirectStandardOutput $state.tunnelLog -RedirectStandardError $state.tunnelError -PassThru
$state.tunnelPid=$tunnel.Id;Save-OwnState
for ($attempt=0;$attempt -lt 90;$attempt++) {
    if ($tunnel.HasExited) { throw ('Cloudflared đã dừng. Kiểm tra log ở state: ' + $statePath) }
    if (Test-Path -LiteralPath $state.tunnelError) {
        $log=Get-Content -LiteralPath $state.tunnelError -Raw
        if ($log) {
            $match=[Regex]::Match($log,'https://[a-z0-9-]+\.trycloudflare\.com')
            if ($match.Success) { $state.tunnelUrl=$match.Value;Save-OwnState;break }
        }
    }
    Start-Sleep -Seconds 1
}
if (-not $state.tunnelUrl) { throw ('Chưa lấy được URL tunnel. Không tự dừng tiến trình; xem state: ' + $statePath) }
Write-Output ('Backend SQL Server sẵn sàng tại loopback cổng ' + $Port + '.')
Write-Output ('Tunnel URL: ' + $state.tunnelUrl)
Write-Output ('State riêng tư (chứa secret; không chia sẻ): ' + $statePath)
Write-Output 'Cập nhật URL và secret vào biến môi trường SERVER-SIDE của proxy Vercel rồi redeploy. Không đưa secret vào VITE_ hoặc trình duyệt.'

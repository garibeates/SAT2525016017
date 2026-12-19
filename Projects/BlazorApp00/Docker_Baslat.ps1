$ErrorActionPreference = 'Stop'
$project = $PSScriptRoot
$workspace = Split-Path (Split-Path $project -Parent) -Parent
$csproj = Join-Path $project 'BlazorApp00.csproj'
$conf = Get-Content -LiteralPath (Join-Path $project 'appsettings.json') -Raw -Encoding UTF8 | ConvertFrom-Json
$connection = if($conf.ConnectionStrings){$conf.ConnectionStrings.DefaultConnection}else{$null}
foreach ($line in @(& dotnet user-secrets list --project $csproj 2>$null)) {
    if ($line -match '^\s*ConnectionStrings:DefaultConnection\s*=\s*(.*)$') { $connection = $Matches[1] }
}
if ($env:ConnectionStrings__DefaultConnection) { $connection = $env:ConnectionStrings__DefaultConnection }
if ([string]::IsNullOrWhiteSpace($connection)) { throw 'Yerel SQL baglantisi bulunamadi.' }
$source = [System.Data.SqlClient.SqlConnectionStringBuilder]::new($connection)
if ($source["Initial Catalog"] -ne 'BlazorApp') { throw 'Kaynak veritabani BlazorApp olmali.' }
if ($source["Integrated Security"]) { throw 'Docker icin SQL kullanici adi/parola ile baglanti gerekir. Mevcut yerel ayar degistirilmedi.' }

if (!(Get-Command docker -ErrorAction SilentlyContinue)) { throw 'Docker Desktop kurulumu bulunamadi.' }
& docker info --format '{{.ServerVersion}}' 2>$null
if ($LASTEXITCODE -ne 0) { throw 'Docker Desktop acik degil. Docker Desktop uygulamasini acip motor hazir olunca bu betigi tekrar calistirin.' }

# Existing database: backup/restore only to a new target. Never drop or overwrite A or B.
$master = [System.Data.SqlClient.SqlConnectionStringBuilder]::new($connection)
$master["Initial Catalog"] = 'master'
$sql = New-Object System.Data.SqlClient.SqlConnection($master.ToString())
$newB = $false
try {
    $sql.Open()
    $cmd = $sql.CreateCommand()
    $cmd.CommandText = "SELECT DB_ID(N'BlazorApp00B')"
    $result=$cmd.ExecuteScalar()
    if ($null -eq $result -or $result -eq [DBNull]::Value) {
        Write-Host 'BlazorApp veritabani B icin guvenli sekilde kopyalaniyor...' -ForegroundColor Cyan
        $script = Get-Content -LiteralPath (Join-Path $workspace 'DbScripts\BlazorApp00\15_1_Copy_Database.sql') -Raw -Encoding UTF8
        foreach ($batch in [regex]::Split($script,'(?im)^\s*GO\s*(?:--[^\r\n]*)?\s*$')) {
            if ([string]::IsNullOrWhiteSpace($batch)) { continue }
            $cmd.CommandTimeout=0
            $cmd.CommandText=$batch
            [void]$cmd.ExecuteNonQuery()
        }
        $newB=$true
    } else {
        Write-Host 'B veritabani zaten var; mevcut B verileri korunuyor.'
    }
    # Confirm target connectivity/schema and get non-sensitive counts.
    $cmd.CommandText="SELECT (SELECT COUNT(*) FROM [BlazorApp].School.Student), (SELECT COUNT(*) FROM [BlazorApp00B].School.Student)"
    $reader=$cmd.ExecuteReader()
    if ($reader.Read()) { Write-Host ("SQL ogrenci sayisi A: {0}, B: {1}" -f $reader.GetValue(0),$reader.GetValue(1)) }
    $reader.Close()
} finally { $sql.Dispose() }

$a = Join-Path $workspace 'Files\BlazorApp00A'
$b = Join-Path $workspace 'Files\BlazorApp00B'
foreach($folder in @('App_Data','Languages','StaticFiles','Logs')) {
    New-Item -ItemType Directory -Path (Join-Path $a $folder),(Join-Path $b $folder) -Force | Out-Null
    if ($newB) {
        # Copy from A, keep target file if it already exists. No database files are copied.
        $from = Join-Path $a $folder
        $to = Join-Path $b $folder
        & robocopy $from $to /E /XC /XN /XO /NFL /NDL /NJH /NJS /NC /NS /NP | Out-Null
        if ($LASTEXITCODE -ge 8) { throw "B dosya kopyasi basarisiz: $folder" }
    }
}
$dockerA = [System.Data.SqlClient.SqlConnectionStringBuilder]::new($connection)
# The existing SQL Server is exposed at Windows localhost,1445.
# Translate localhost/127.0.0.1 to Docker's host address, preserving an explicit port.
$server=$source["Data Source"]
if ($server -match '^(?:tcp:)?(?:localhost|127\.0\.0\.1|\.|\(local\))(?:,(\d+))?$') {
    $port=if($Matches[1]){$Matches[1]}else{'1433'}
    $dockerA["Data Source"]="host.docker.internal,$port"
} elseif ($server -match '^(?:tcp:)?host\.docker\.internal(?:,(\d+))?$') {
    $dockerA["Data Source"]=$server
} elseif ($server -match '\\') {
    throw 'SQL named instance icin Docker TCP portu el ile belirtilmelidir. Baglanti degistirilmedi.'
}
$dockerA["Initial Catalog"]='BlazorApp'
$dockerB = [System.Data.SqlClient.SqlConnectionStringBuilder]::new($dockerA.ToString())
$dockerB["Initial Catalog"]='BlazorApp00B'
$oldA=$env:BLAZOR_A_CONNECTION
$oldB=$env:BLAZOR_B_CONNECTION
Push-Location $project
try {
    $env:BLAZOR_A_CONNECTION=$dockerA.ToString()
    $env:BLAZOR_B_CONNECTION=$dockerB.ToString()
    & docker build -t blazorapp00:local .
    if ($LASTEXITCODE -ne 0) { throw 'Docker imaji olusturulamadi.' }
    & docker compose up -d --no-build
    if ($LASTEXITCODE -ne 0) { throw 'Docker A/B servisleri baslatilamadi.' }
    & docker compose ps
    if ($LASTEXITCODE -ne 0) { throw 'Docker servis durumu okunamadi.' }
    Write-Host 'A: http://localhost:8001' -ForegroundColor Green
    Write-Host 'B: http://localhost:8002' -ForegroundColor Green
    $ready=$true
    foreach($port in @(8001,8002)){
        $ok=$false
        for($attempt=0;$attempt -lt 8;$attempt++){
            try{
                $response=Invoke-WebRequest -Uri "http://localhost:$port/" -UseBasicParsing -TimeoutSec 4
                if($response.StatusCode -eq 200){$ok=$true;break}
            }catch{}
            Start-Sleep -Seconds 2
        }
        if(-not $ok){$ready=$false;Write-Warning "Port $port HTTP kontrolu henuz basarili degil."}
    }
    if($ready){
        & (Join-Path $project 'IsPlani_Durum.ps1') -Gorevler @(28)
        Write-Host 'A ve B HTTP acilis kontrolu basarili.' -ForegroundColor Green
    }
    Write-Host 'Tarayicidan iki siteyi acip giris ve kayit listesini kontrol edin. Container baslatilmasi tek basina kabul testi degildir.' 
} finally {
    Pop-Location
    $env:BLAZOR_A_CONNECTION=$oldA
    $env:BLAZOR_B_CONNECTION=$oldB
    Remove-Variable connection,source,dockerA,dockerB -ErrorAction SilentlyContinue
}



param([ValidateSet('BlazorApp17','BlazorApp00','BlazorApp')][string]$Database='BlazorApp17')
$ErrorActionPreference='Stop'
$OutputEncoding=New-Object System.Text.UTF8Encoding($false)
$workspace=Split-Path (Split-Path $PSScriptRoot -Parent) -Parent
$db=$Database
$container='mssql_1445'
$bak="${db}_full_$(Get-Date -Format yyyyMMdd_HHmmss_fff).bak"
$dir=Join-Path $workspace "DbScripts\BlazorApp17"
$backups=Join-Path $workspace "Backups\$db"
$csproj=Join-Path $PSScriptRoot 'BlazorApp17.csproj'
function Invoke-Docker([string[]]$a){
 & docker @a
 if($LASTEXITCODE -ne 0){throw "Docker adimi basarisiz: $($a[0])"}
}
$running=@(& docker ps --format '{{.Names}}')
if($LASTEXITCODE -ne 0){throw 'Docker Desktop acik olmali.'}
if($container -notin $running){throw 'Hocanin mssql_1445 konteyneri bulunamadi. SQL Server konteynerini baslatin.'}
$site=if($db -eq "BlazorApp"){"blazorapp00"}else{$db.ToLowerInvariant()}
$active=@($running | Where-Object { $_ -in @("$site-A","$site-B") })
if($active.Count -gt 0){throw "Once hedef A/B konteynerlerini durdurun: docker stop $site-A $site-B"}
$processNames=if($db -eq 'BlazorApp17'){@('BlazorApp17')}else{@('BlazorApp00','BlazorApp')}
if(Get-Process -Name $processNames -ErrorAction SilentlyContinue){throw 'Once hedef yerel dotnet run uygulamasini Ctrl+C ile durdurun.'}
$config=Get-Content (Join-Path $PSScriptRoot 'appsettings.json') -Raw -Encoding UTF8|ConvertFrom-Json
$connection=$config.ConnectionStrings.DefaultConnection
foreach($line in @(& dotnet user-secrets list --project $csproj 2>$null)){
 if($line -match '^\s*ConnectionStrings:DefaultConnection\s*=\s*(.*)$'){$connection=$Matches[1]}
}
$b=New-Object System.Data.SqlClient.SqlConnectionStringBuilder -ArgumentList ([string]$connection)
if($b['Initial Catalog'] -ne 'BlazorApp17' -or $b['Data Source'] -notmatch '^(tcp:)?(localhost|127\.0\.0\.1|\.)(,1445)$'){throw 'Bu bakim yalniz BlazorApp17 ve localhost,1445 icin hazirlanmistir. SQL baglantisini kontrol edin.'}
if($b['Integrated Security'] -or [string]$b['User ID'] -ne 'sa'){throw 'Hocanin Docker SQL Server sa baglantisi gerekli.'}
$oldPassword=$env:SQLCMDPASSWORD
$env:SQLCMDPASSWORD=[string]$b['Password']
function Sql([string]$name){
 Write-Host "`n=== $name ===" -ForegroundColor Cyan
 Get-Content -LiteralPath (Join-Path $dir $name) -Raw -Encoding UTF8 | & docker exec -i -e SQLCMDPASSWORD $container /opt/mssql-tools18/bin/sqlcmd -S localhost,1433 -U sa -C -b -t 0 -f 65001 -d master -v "Database=$db" "BackupFile=$bak"
 if($LASTEXITCODE -ne 0){throw "SQL adimi basarisiz: $name. Devam edilmedi."}
}
$transcriptStarted=$false
try{
 Write-Host "UYARI: $db uygulamasi ve SQL sorgu pencereleri kapali olmali. Restore yedek sonrasi degisiklikleri geri alir."
 if((Read-Host "Bakim ve yedek testi icin $db yazin") -cne $db){throw 'Islem iptal edildi.'}
 New-Item -ItemType Directory -Path $backups -Force|Out-Null
 $transcript=Join-Path $backups ("Yonerge16_"+(Get-Date -Format yyyyMMdd_HHmmss_fff)+".txt")
 Start-Transcript -LiteralPath $transcript | Out-Null
 $transcriptStarted=$true
 Write-Host "YONERGE 16: $db | SQL Server localhost,1445 | $(Get-Date -Format 'yyyy-MM-dd HH:mm:ss')"
 $preflight="IF DB_ID(N'$db') IS NULL THROW 50001, 'Expected database does not exist; do not substitute another database', 1; IF OBJECT_ID(N'$db.dbo.TestTable') IS NOT NULL THROW 50002, 'TestTable already exists; do not take another backup', 1;"
 Invoke-Docker @('exec','-e','SQLCMDPASSWORD',$container,'/opt/mssql-tools18/bin/sqlcmd','-S','localhost,1433','-U','sa','-C','-b','-d','master','-Q',$preflight)
 New-Item -ItemType Directory -Path $backups -Force|Out-Null
 Invoke-Docker @('exec','-u','0',$container,'install','-d','-o','mssql','-g','mssql','-m','700','/var/opt/mssql/backup','/var/opt/mssql/backup/restore')
 Write-Host '--- Bakim oncesi veri ve log boyutlari (MB) ---'
 $sizes="SELECT name,type_desc,size/128.0 AS SizeMB FROM [$db].sys.database_files ORDER BY type,file_id;"
 Invoke-Docker @('exec','-e','SQLCMDPASSWORD',$container,'/opt/mssql-tools18/bin/sqlcmd','-S','localhost,1433','-U','sa','-C','-b','-d','master','-Q',$sizes)
 Sql '16_1_Shrink_Data.sql'
 Sql '16_2_Shrink_Log.sql'
 Sql '16_3_Backup_Database.sql'
 $local=Join-Path $backups $bak
 Invoke-Docker @('cp',"${container}:/var/opt/mssql/backup/$bak",$local)
 Invoke-Docker @('cp',$local,"${container}:/var/opt/mssql/backup/restore/$bak")
 Invoke-Docker @('exec','-u','0',$container,'chown','mssql:mssql',"/var/opt/mssql/backup/restore/$bak")
 Invoke-Docker @('exec','-u','0',$container,'chmod','640',"/var/opt/mssql/backup/restore/$bak")
 Write-Host "Yerel yedek: $local" -ForegroundColor Green
 # Restore öncesinde deneme tablosunu oluşturma izni al; onay yoksa tablo oluşturulmaz.
 if((Read-Host 'TestTable ve ayni yedekten RESTORE icin RESTORE yazin') -cne 'RESTORE'){Write-Host 'Yedek tamamlandi; restore testi yapilmadi.';return}
 Sql '16_5_Insert_Restore_Test.sql'
 Sql '16_6_Select_Restore_Test.sql'
 $verifyBefore="IF NOT EXISTS(SELECT 1 FROM [$db].dbo.TestTable WHERE Id=1) OR NOT EXISTS(SELECT 1 FROM [$db].dbo.TestTable WHERE Id=2) OR NOT EXISTS(SELECT 1 FROM [$db].dbo.TestTable WHERE Id=3) OR (SELECT COUNT(*) FROM [$db].dbo.TestTable) <> 3 THROW 50003, 'Expected restore test rows 1,2,3 are missing', 1;"
 Invoke-Docker @('exec','-e','SQLCMDPASSWORD',$container,'/opt/mssql-tools18/bin/sqlcmd','-S','localhost,1433','-U','sa','-C','-b','-d','master','-Q',$verifyBefore)
 Sql '16_4_Restore_Database.sql'
 Sql '16_6_Select_Restore_Test.sql'
 $verifyAfter="IF OBJECT_ID(N'$db.dbo.TestTable',N'U') IS NOT NULL THROW 50004, 'Restore test table still exists', 1; IF NOT EXISTS(SELECT 1 FROM sys.databases WHERE name=N'$db' AND state_desc='ONLINE' AND user_access_desc='MULTI_USER') THROW 50005, 'Database not ONLINE/MULTI_USER', 1; SELECT N'PASS: TestTable yok; ONLINE / MULTI_USER' AS Result;"
 Invoke-Docker @('exec','-e','SQLCMDPASSWORD',$container,'/opt/mssql-tools18/bin/sqlcmd','-S','localhost,1433','-U','sa','-C','-b','-d','master','-Q',$verifyAfter)
 Write-Host 'PASS: SHRINK veri + log / BACKUP + VERIFYONLY / RESTORE + CHECKDB / TestTable yok.' -ForegroundColor Green
 Write-Host "Kontrol ciktisi: $transcript"
}finally{
 $env:SQLCMDPASSWORD=$oldPassword
 Remove-Variable connection,b -ErrorAction SilentlyContinue
 if($transcriptStarted){Stop-Transcript | Out-Null}
}


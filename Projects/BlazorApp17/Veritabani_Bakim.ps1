$ErrorActionPreference='Stop'
$OutputEncoding=New-Object System.Text.UTF8Encoding($false)
$workspace=Split-Path (Split-Path $PSScriptRoot -Parent) -Parent
$db='BlazorApp17'
$container='mssql_1445'
$bak="${db}_full_$(Get-Date -Format yyyyMMdd_HHmmss).bak"
$dir=Join-Path $workspace "DbScripts\$db"
$backups=Join-Path $workspace "Backups\$db"
$csproj=Join-Path $PSScriptRoot 'BlazorApp17.csproj'
function Invoke-Docker([string[]]$a){
 & docker @a
 if($LASTEXITCODE -ne 0){throw "Docker adimi basarisiz: $($a[0])"}
}
$running=@(& docker ps --format '{{.Names}}')
if($LASTEXITCODE -ne 0){throw 'Docker Desktop acik olmali.'}
if($container -notin $running){throw 'Hocanin mssql_1445 konteyneri bulunamadi. SQL Server konteynerini baslatin.'}
if('blazorapp17-A' -in $running -or 'blazorapp17-B' -in $running){throw 'Once yalniz BlazorApp17 A/B konteynerlerini durdurun: docker stop blazorapp17-A blazorapp17-B'}
$config=Get-Content (Join-Path $PSScriptRoot 'appsettings.json') -Raw -Encoding UTF8|ConvertFrom-Json
$connection=$config.ConnectionStrings.DefaultConnection
foreach($line in @(& dotnet user-secrets list --project $csproj 2>$null)){
 if($line -match '^\s*ConnectionStrings:DefaultConnection\s*=\s*(.*)$'){$connection=$Matches[1]}
}
$b=New-Object System.Data.SqlClient.SqlConnectionStringBuilder -ArgumentList ([string]$connection)
if($b['Initial Catalog'] -ne $db -or $b['Data Source'] -notmatch '^(tcp:)?(localhost|127\.0\.0\.1|\.)(,1445)$'){throw 'Bu bakim yalniz BlazorApp17 ve localhost,1445 icin hazirlanmistir. SQL baglantisini kontrol edin.'}
if($b['Integrated Security'] -or [string]$b['User ID'] -ne 'sa'){throw 'Hocanin Docker SQL Server sa baglantisi gerekli.'}
$oldPassword=$env:SQLCMDPASSWORD
$env:SQLCMDPASSWORD=[string]$b['Password']
function Sql([string]$name){
 Write-Host "`n=== $name ===" -ForegroundColor Cyan
 Get-Content -LiteralPath (Join-Path $dir $name) -Raw -Encoding UTF8 | & docker exec -i -e SQLCMDPASSWORD $container /opt/mssql-tools18/bin/sqlcmd -S localhost,1433 -U sa -C -b -t 0 -f 65001 -d master -v "Database=$db" "BackupFile=$bak"
 if($LASTEXITCODE -ne 0){throw "SQL adimi basarisiz: $name. Devam edilmedi."}
}
try{
 Write-Host 'UYARI: BlazorApp17 uygulamasi ve sorgu pencereleri kapali olmali. Restore yedek sonrasi degisiklikleri geri alir.'
 if((Read-Host 'Bakim ve yedek testi icin BlazorApp17 yazin') -cne $db){throw 'Islem iptal edildi.'}
 $preflight="IF DB_ID(N'BlazorApp17') IS NULL THROW 50001, 'Database not found', 1; IF OBJECT_ID(N'BlazorApp17.dbo.TestTable') IS NOT NULL THROW 50002, 'TestTable already exists; do not take another backup', 1;"
 Invoke-Docker @('exec','-e','SQLCMDPASSWORD',$container,'/opt/mssql-tools18/bin/sqlcmd','-S','localhost,1433','-U','sa','-C','-b','-d','master','-Q',$preflight)
 New-Item -ItemType Directory -Path $backups -Force|Out-Null
 Invoke-Docker @('exec','-u','0',$container,'install','-d','-o','mssql','-g','mssql','-m','700','/var/opt/mssql/backup','/var/opt/mssql/backup/restore')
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
 Sql '16_4_Restore_Database.sql'
 Sql '16_6_Select_Restore_Test.sql'
 Write-Host 'Yedek/restore komutlari tamamlandi. ONLINE / MULTI_USER, CHECKDB ve TestTable yok sonucunu kontrol edin.' -ForegroundColor Green
}finally{
 $env:SQLCMDPASSWORD=$oldPassword
 Remove-Variable connection,b -ErrorAction SilentlyContinue
}

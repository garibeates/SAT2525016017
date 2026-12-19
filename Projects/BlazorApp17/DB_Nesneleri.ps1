# Salt okunur katalog sorgularini CSV dosyalarina aktarir.
$ErrorActionPreference='Stop'
$project=$PSScriptRoot
$workspace=Split-Path (Split-Path $project -Parent) -Parent
$conf=Get-Content -LiteralPath (Join-Path $project 'appsettings.json') -Raw -Encoding UTF8 | ConvertFrom-Json
$connection=if($conf.ConnectionStrings){$conf.ConnectionStrings.DefaultConnection}else{$null}
foreach($line in @(& dotnet user-secrets list --project (Join-Path $project 'BlazorApp17.csproj') 2>$null)) {
    if($line -match '^\s*ConnectionStrings:DefaultConnection\s*=\s*(.*)$'){$connection=$Matches[1]}
}
if($env:ConnectionStrings__DefaultConnection){$connection=$env:ConnectionStrings__DefaultConnection}
if([string]::IsNullOrWhiteSpace($connection)){throw 'SQL baglantisi bulunamadi.'}
$builder=New-Object System.Data.SqlClient.SqlConnectionStringBuilder -ArgumentList $connection
if($builder['Initial Catalog'] -ne 'BlazorApp17'){throw 'Beklenen kaynak BlazorApp17.'}
$sql=New-Object System.Data.SqlClient.SqlConnection -ArgumentList $connection
$script=Get-Content -LiteralPath (Join-Path $workspace 'DbScripts\BlazorApp17\XX_0_DB_Objects.sql') -Encoding UTF8 -Raw
$script=[regex]::Replace($script,'(?im)^\s*GO\s*$',';')
$names=@('Tables','PKs','Indexes','FKs','Triggers','Uniques','Views','View_Indexes','Types','Procedures','Functions','Checks','Defaults','Identity_Columns','Computed_Columns','Sequences','Synonyms','Rules')
$out=Join-Path $workspace ('Documents\BlazorApp17\Reports & Presentations\DB_Objects')
New-Item -ItemType Directory -Path $out -Force | Out-Null
$summary=@("Database: BlazorApp17","Captured: $(Get-Date -Format 'yyyy-MM-dd HH:mm:ss')","")
try{
    $sql.Open()
    $cmd=$sql.CreateCommand()
    $cmd.CommandText=$script
    $cmd.CommandTimeout=120
    $reader=$cmd.ExecuteReader()
    $index=0
    do {
        if($reader.FieldCount -le 0){continue}
        $name=if($index -lt $names.Count){$names[$index]}else{"Result_$index"}
        $columns=@(for($c=0;$c -lt $reader.FieldCount;$c++){$reader.GetName($c)})
        $rows=New-Object 'System.Collections.Generic.List[object]'
        while($reader.Read()){
            $row=[ordered]@{}
            for($c=0;$c -lt $reader.FieldCount;$c++){
                $row[$columns[$c]]=if($reader.IsDBNull($c)){''}else{$reader.GetValue($c)}
            }
            $rows.Add([pscustomobject]$row)
        }
        $path=Join-Path $out ("{0:D2}_{1}.csv" -f ($index+1),$name)
        if($rows.Count -gt 0){$rows | Export-Csv -LiteralPath $path -NoTypeInformation -Encoding UTF8}
        else {('"'+($columns -join '","')+'"') | Set-Content -LiteralPath $path -Encoding UTF8}
        $summary+=("{0:D2} {1}: {2} satir" -f ($index+1),$name,$rows.Count)
        $index++
    }while($reader.NextResult())
    $reader.Close()
    $cmd.CommandText='SELECT COUNT(*) FROM Giving.Volunteer'
    $summary+=("Volunteer count: "+$cmd.ExecuteScalar())
    $cmd.CommandText='SELECT COUNT(*) FROM Giving.VolunteerTeam'
    $summary+=("VolunteerTeam count: "+$cmd.ExecuteScalar())
    foreach($table in @('Donor','Campaign','Donation','Receipt','Assignment','Participation','VolunteerProfile')){
        $cmd.CommandText="SELECT COUNT(*) FROM Giving.$table"
        $summary+=("$table count: "+$cmd.ExecuteScalar())
    }
    $summary|Set-Content -LiteralPath (Join-Path $out '00_Ozet.txt') -Encoding UTF8
    Write-Host "SQL nesne dokumu: $out" -ForegroundColor Green
}finally{$sql.Dispose()}

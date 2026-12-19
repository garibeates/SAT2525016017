param([int[]]$Gorevler)
$ErrorActionPreference='Stop'
$workspace=Split-Path (Split-Path $PSScriptRoot -Parent) -Parent
$file=Join-Path $workspace 'WorkPlan_BlazorApp00_Existing_Project_Changes.txt'
if(!(Test-Path -LiteralPath $file)){return}
$now=Get-Date -Format 'dd.MM.yyyy HH:mm'
$text=Get-Content -LiteralPath $file -Raw -Encoding UTF8
foreach($n in $Gorevler){
    $number='{0:D2}' -f $n
    $pattern="(?m)^\[ \] ($number\.[^\r\n]*)(\r?\n[^\r\n]*Planlanan Tarih[^\r\n]*\r?\nTamamlanan Tarih\s*:\s*)dd\.MM\.yyyy HH:mm"
    # Existing plan's completed dates remain intact; use actual local verification time.
    $text=[regex]::Replace($text,$pattern,('[x] ${1}${2}'+$now))
}
[IO.File]::WriteAllText($file,$text,(New-Object System.Text.UTF8Encoding($true)))


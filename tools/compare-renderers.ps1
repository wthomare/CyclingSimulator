[CmdletBinding()]
param(
    [string]$Executable,
    [switch]$Development,
    [switch]$Smoke,
    [ValidateRange(1,3)][int]$Passes = 3
)
$ErrorActionPreference = 'Stop'
if (!$PSBoundParameters.ContainsKey('Executable')) {
    $Executable = Join-Path $PSScriptRoot 'CyclingSimulator.exe'
}
if (!(Test-Path -LiteralPath $Executable -PathType Leaf)) { throw 'CyclingSimulator.exe introuvable.' }
Add-Type -AssemblyName System.Windows.Forms
$screens = [Windows.Forms.Screen]::AllScreens.Count
$cpu = (Get-CimInstance Win32_Processor | Select-Object -First 1).Name
$video = $false
if ($Smoke -and !$Development) { throw "Smoke tests require -Development." }
if (!$Development) {
    if ($screens -lt 2) { throw 'Connecter le second ecran avant le test cible.' }
    $video = (Read-Host 'Lancer la video 1080p sur le second ecran puis saisir VIDEO') -ceq 'VIDEO'
    if (!$video) { return }
}
$dir = Join-Path $env:LOCALAPPDATA 'CyclingSimulator\logs'
[IO.Directory]::CreateDirectory($dir) | Out-Null
$report = Join-Path $dir ('rendu-' + [guid]::NewGuid().ToString('N') + '.json')
$rows = @()
$recommendation = 'Mesure incomplete'
try {
    for ($pass = 1; $pass -le $Passes; $pass++) {
        $methods = if ($pass % 2 -eq 1) { 'mobile','gl_compatibility' } else { 'gl_compatibility','mobile' }
        foreach ($method in $methods) {
            $id = [guid]::NewGuid().ToString('N')
            Write-Host "Passage $pass/$Passes - $method (65 s)"
            $mode = if ($Development) { '--windowed' } else { '--fullscreen' }
            $arguments = @($mode,'--resolution','1920x1080','--rendering-method',$method,'--audio-driver','Dummy','--','--benchmark',"--bench-id=$id")
            if ($Smoke) { $arguments += "--bench-smoke" }
            $child = Start-Process -FilePath $Executable -ArgumentList $arguments -PassThru
            try {
                if (!$child.WaitForExit(120000)) { $child.Kill(); throw "Delai depasse pour $method" }
                if ($child.ExitCode -ne 0) { throw "Echec du moteur $method ($($child.ExitCode))" }
            } finally { $child.Dispose() }
            $file = Join-Path $dir "bench-$id.json"
            if (!(Test-Path -LiteralPath $file)) { throw "Banc interrompu ou resultat absent pour $method" }
            $row = Get-Content -LiteralPath $file -Encoding utf8 -Raw | ConvertFrom-Json
            if ($row.renderer -ne $method -or $row.width -ne 1920 -or $row.height -ne 1080 -or $row.frames -le 0) {
                throw "Moteur, resolution ou compteur de frames inattendu pour $method"
            }
            if (!$Smoke -and $row.sample_seconds -lt 60) { throw 'Echantillon trop court.' }
            $row | Add-Member -NotePropertyName pass -NotePropertyValue $pass
            $rows += $row
            Write-Host ("{0:N1} FPS, p95 {1:N3} ms, ecart max capteurs {2:N1} ms" -f $row.fps,$row.p95_ms,$row.worker_gap_ms)
        }
    }
    $onTarget = $video -and $cpu -match '\bN100\b' -and @($rows | Where-Object { $_.gpu -notmatch 'A380' }).Count -eq 0
    if (!$onTarget -or $Passes -lt 3) { $recommendation = 'Essai de developpement ou partiel. Choix cible en attente.' }
    else {
        $eligible = foreach ($group in ($rows | Group-Object renderer)) {
            $fail = @($group.Group | Where-Object {
                $_.p95_ms -gt 16.7 -or $_.fps -lt 59.9 -or $_.startup_ms -ge 5000 -or
                $_.peak_ram_bytes -ge 1500000000 -or $_.peak_render_bytes -le 0 -or $_.peak_render_bytes -ge 1500000000 -or
                !$_.trainer_active -or $_.worker_gap_ms -gt 2000
            })
            if ($fail.Count -eq 0) {
                [pscustomobject]@{ renderer=$group.Name; worst_p95=($group.Group.p95_ms | Measure-Object -Maximum).Maximum }
            }
        }
        $best = $eligible | Sort-Object worst_p95,renderer | Select-Object -First 1
        $recommendation = if ($best) { "Moteur propose : $($best.renderer) (p95 maximal des trois passages)." } else { 'Aucun moteur satisfait tous les seuils mesures.' }
    }
} finally {
    [pscustomobject]@{ cpu=$cpu; screens=$screens; video1080p_declared=$video; result=$recommendation; runs=$rows } |
        ConvertTo-Json -Depth 4 | Set-Content -LiteralPath $report -Encoding UTF8
    Write-Host $recommendation
    Write-Host "Rapport : $report"
}

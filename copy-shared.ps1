# Copia il file condiviso del motore comune dell'IA (CorbolAi.cs, l'originale è qui in corbolPrompt) nelle altre app
# Corbol che lo usano, e controlla che le copie siano identiche. Le app sono cartelle accanto a corbolPrompt.
#   pwsh -File copy-shared.ps1          copia e controlla
#   pwsh -File copy-shared.ps1 -Check   controlla soltanto (esce con 1 se una copia è diversa)
param([switch]$Check)

$apps = @('corbolIp')   # le app che usano già CorbolAi.cs (le altre si aggiungono qui quando passano al motore comune)
$root = Split-Path -Parent $PSScriptRoot
$src = Join-Path $PSScriptRoot 'CorbolAi.cs'
$hash = (Get-FileHash $src -Algorithm SHA256).Hash
$bad = 0
foreach ($a in $apps) {
    $dst = Join-Path (Join-Path $root $a) 'CorbolAi.cs'
    if (-not $Check) { Copy-Item $src $dst -Force }
    if (-not (Test-Path $dst) -or (Get-FileHash $dst -Algorithm SHA256).Hash -ne $hash) {
        Write-Host "DIVERSO: $dst"
        $bad++
    } else {
        Write-Host "uguale:  $dst"
    }
}
if ($bad -gt 0) { exit 1 }

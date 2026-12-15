# Copia i file condivisi (l'originale è qui in corbolPrompt) nelle altre app Corbol e controlla che le copie siano identiche.
# Le app sono cartelle accanto a corbolPrompt.
#   - CorbolAi.cs   (motore comune dell'IA): le app che lo usano già
#   - CorbolAiForm.cs (la finestra delle impostazioni dell'assistente): le stesse app
#   - CorbolLink.cs (le app si parlano): tutte le app Corbol e CorbolSuite
#   pwsh -File copy-shared.ps1          copia e controlla
#   pwsh -File copy-shared.ps1 -Check   controlla soltanto (esce con 1 se una copia è diversa)
param([switch]$Check)

$shared = [ordered]@{
    'CorbolAi.cs'   = @('corbolIp', 'corbolSys', 'corbolSup', 'corbolImg', 'corbolMusic', 'corbolFile', 'corbol3D', 'corbolZ', 'corbolPad', 'corbolCalc', 'corbolSuite')   # le altre si aggiungono qui quando passano al motore comune
    'CorbolAiForm.cs' = @('corbolIp', 'corbolSys', 'corbolSup', 'corbolImg', 'corbolMusic', 'corbolFile', 'corbol3D', 'corbolZ', 'corbolPad', 'corbolCalc', 'corbolSuite')
    'CorbolLink.cs' = @('corbol3D', 'corbolCalc', 'corbolFile', 'corbolImg', 'corbolIp', 'corbolMusic', 'corbolPad', 'corbolSup', 'corbolSys', 'corbolZ', 'corbolSuite')
}
$root = Split-Path -Parent $PSScriptRoot
$bad = 0
foreach ($file in $shared.Keys) {
    $src = Join-Path $PSScriptRoot $file
    $hash = (Get-FileHash $src -Algorithm SHA256).Hash
    foreach ($a in $shared[$file]) {
        $dir = Join-Path $root $a
        if (-not (Test-Path $dir)) { Write-Host "manca la cartella: $dir"; continue }
        $dst = Join-Path $dir $file
        if (-not $Check) { Copy-Item $src $dst -Force }
        if (-not (Test-Path $dst) -or (Get-FileHash $dst -Algorithm SHA256).Hash -ne $hash) {
            Write-Host "DIVERSO: $dst"
            $bad++
        } else {
            Write-Host "uguale:  $dst"
        }
    }
}
if ($bad -gt 0) { exit 1 }

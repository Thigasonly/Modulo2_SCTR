# Monitor ao vivo dos pacotes UDP que chegam numa placa de rede (usa o tshark do Wireshark, sem precisar de admin).
# Uso:  .\monitor_portas.ps1                    -> portas do grupo na placa ZeroTier
#       .\monitor_portas.ps1 -Portas 5001       -> só uma porta
#       .\monitor_portas.ps1 -Placa Ethernet    -> outra placa (nome como aparece em "tshark -D")
# Ctrl+C para parar.
param(
    [string]$Placa = "ZeroTier",
    [int[]]$Portas = @(5000, 5001, 5002, 5004, 53002, 53003, 53006)
)

$tshark = "C:\Program Files\Wireshark\tshark.exe"

# O número da placa no tshark pode mudar, então procura pelo nome
$linha = & $tshark -D 2>$null | Where-Object { $_ -match [regex]::Escape($Placa) } | Select-Object -First 1
if (-not $linha) {
    Write-Host "Placa '$Placa' não encontrada. Placas disponíveis:" -ForegroundColor Red
    & $tshark -D
    exit 1
}
$indice = ($linha -split '\.')[0]

# Filtro de captura: só UDP nas portas pedidas
$filtro = ($Portas | ForEach-Object { "udp port $_" }) -join " or "

Write-Host "Placa : $linha" -ForegroundColor Cyan
Write-Host "Portas: $($Portas -join ', ')" -ForegroundColor Cyan
Write-Host "Verde = 99/1 | Vermelho = 99/2 | Amarelo = 100/10 e 100/11 | Magenta = 200/x | Cinza = outros" -ForegroundColor Cyan
Write-Host ""

$contagem = @{} # pacotes recebidos por porta

# -l: tshark solta cada pacote na hora (sem buffer); cada linha vira um pacote na tela
# 2>$null: esconde o contador que o tshark escreve no stderr e que se misturava às linhas
& $tshark -i $indice -l -f $filtro -T fields -E separator=/t `
    -e frame.time_epoch -e ip.src -e ip.dst -e udp.dstport -e udp.payload 2>$null |
ForEach-Object {
    $campos = $_ -split "`t", 5
    if ($campos.Count -lt 5) { return }
    $epoca, $origem, $destino, $porta, $hex = $campos

    $contagem[$porta] = 1 + [int]$contagem[$porta]
    $hora = [DateTimeOffset]::FromUnixTimeMilliseconds([long]([double]$epoca * 1000)).LocalDateTime.ToString("HH:mm:ss.fff")

    # Payload vem em hexadecimal; converte para o texto do JSON
    $texto = ""
    if ($hex) {
        $bytes = [System.Runtime.Remoting.Metadata.W3cXsd2001.SoapHexBinary]::Parse($hex).Value
        $texto = [Text.Encoding]::UTF8.GetString($bytes)
    }

    $cor = "Gray"
    if     ($texto -match '"99/2"')            { $cor = "Red" }
    elseif ($texto -match '"99/1"')            { $cor = "Green" }
    elseif ($texto -match '"100/1[01]"')       { $cor = "Yellow" }
    elseif ($texto -match '"200/[1-4]"')       { $cor = "Magenta" }

    Write-Host ("{0}  {1,-15} -> {2}:{3,-5} #{4,-6} {5}" -f $hora, $origem, $destino, $porta, $contagem[$porta], $texto) -ForegroundColor $cor
}

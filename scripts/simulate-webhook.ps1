param(
    [Parameter(Mandatory = $true)][string]$OrderCode,
    [Parameter(Mandatory = $true)][decimal]$Amount,
    [string]$TransactionId = ("DEMO-" + [DateTimeOffset]::UtcNow.ToUnixTimeMilliseconds()),
    [string]$BaseUrl = "http://localhost:5495",
    [string]$Secret = $env:Payments__WebhookSecret
)

if ([string]::IsNullOrWhiteSpace($Secret)) {
    Write-Error "Thieu Payments__WebhookSecret. Hay dat bien moi truong truoc khi chay."
    exit 1
}

$ts = [DateTimeOffset]::UtcNow.ToUnixTimeSeconds()
$bodyObj = @{
    transactionId = $TransactionId
    amount = $Amount
    description = "BASAU $OrderCode"
    occurredAt = [DateTimeOffset]::UtcNow.ToString("o")
}
$rawBody = ($bodyObj | ConvertTo-Json -Compress)
$signingInput = "$ts.$rawBody"

$hmac = New-Object System.Security.Cryptography.HMACSHA256
$hmac.Key = [System.Text.Encoding]::UTF8.GetBytes($Secret)
$hashBytes = $hmac.ComputeHash([System.Text.Encoding]::UTF8.GetBytes($signingInput))
$signature = ([System.BitConverter]::ToString($hashBytes) -replace "-", "").ToLowerInvariant()

$headers = @{
    "X-Webhook-Timestamp" = "$ts"
    "X-Webhook-Signature" = $signature
}

$resp = Invoke-RestMethod -Uri "$BaseUrl/api/payments/webhook" -Method Post -ContentType "application/json; charset=utf-8" -Headers $headers -Body $rawBody
$resp | ConvertTo-Json -Depth 5

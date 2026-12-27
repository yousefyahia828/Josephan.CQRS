# Runs the idempotency scenarios against the running sample. Works with Windows PowerShell 5.1.
param([string]$BaseUrl = 'http://localhost:5080')

$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Net.Http
$client = New-Object System.Net.Http.HttpClient
$script:failures = 0

function Start-Order($key, $product, $quantity, $query) {
    $message = New-Object System.Net.Http.HttpRequestMessage([System.Net.Http.HttpMethod]::Post, "$BaseUrl/orders$query")
    if ($key) { $message.Headers.Add('Idempotency-Key', $key) }
    $json = @{ product = $product; quantity = $quantity } | ConvertTo-Json
    $message.Content = New-Object System.Net.Http.StringContent($json, [Text.Encoding]::UTF8, 'application/json')
    $client.SendAsync($message)
}

function Wait-Order($task) {
    $response = $task.GetAwaiter().GetResult()
    @{ Status = [int]$response.StatusCode; Body = $response.Content.ReadAsStringAsync().GetAwaiter().GetResult() }
}

function Get-Count($product) {
    $json = $client.GetStringAsync("$BaseUrl/orders?product=$product").GetAwaiter().GetResult()
    ([regex]::Matches($json, '"id"')).Count
}

function Check($name, $condition) {
    if ($condition) { Write-Host "PASS  $name" -ForegroundColor Green }
    else { Write-Host "FAIL  $name" -ForegroundColor Red; $script:failures++ }
}

function New-Id { [guid]::NewGuid().ToString() }

# 1. Same key twice
$key = New-Id; $product = "book-$(New-Id)"
$first = Wait-Order (Start-Order $key $product 1 '')
$second = Wait-Order (Start-Order $key $product 1 '')
Check 'same key twice: both 201 with the same response' ($first.Status -eq 201 -and $second.Status -eq 201 -and $first.Body -eq $second.Body)
Check 'same key twice: one order' ((Get-Count $product) -eq 1)

# 2. Same key at the same time
$key = New-Id; $product = "book-$(New-Id)"
$running = Start-Order $key $product 1 '?delayMs=4000'
Start-Sleep -Milliseconds 1500
$other = Wait-Order (Start-Order $key $product 1 '')
$done = Wait-Order $running
Check 'in parallel: first 201, second 409' ($done.Status -eq 201 -and $other.Status -eq 409)
Check 'in parallel: one order' ((Get-Count $product) -eq 1)

# 3. Same key, different body
$key = New-Id; $product = "book-$(New-Id)"
$null = Wait-Order (Start-Order $key $product 1 '')
$changed = Wait-Order (Start-Order $key $product 2 '')
Check 'different body: 422' ($changed.Status -eq 422)

# 4. Failure, then retry
$key = New-Id; $product = "book-$(New-Id)"
$failed = Wait-Order (Start-Order $key $product 1 '?fail=true')
Check 'failure: 500 and the order is rolled back' ($failed.Status -eq 500 -and (Get-Count $product) -eq 0)
$retry = Wait-Order (Start-Order $key $product 1 '')
Check 'retry: 201 and one order' ($retry.Status -eq 201 -and (Get-Count $product) -eq 1)

# 5. No header
$missing = Wait-Order (Start-Order $null 'book' 1 '')
Check 'no header: 400' ($missing.Status -eq 400)

if ($script:failures) { Write-Host "$($script:failures) check(s) failed." -ForegroundColor Red; exit 1 }
Write-Host 'All scenarios passed.' -ForegroundColor Green

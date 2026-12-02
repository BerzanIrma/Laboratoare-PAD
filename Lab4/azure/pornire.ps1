# Porneste aplicatiile Lab 4 din Azure Container Apps.
# Rulare (din folderul Lab4):  powershell -ExecutionPolicy Bypass -File .\azure\pornire.ps1
# Ordinea conteaza: intai Consul, apoi API-urile (se inregistreaza in Consul la pornire),
# apoi Gateway-ul si SyncService.

$rg = "pad-lab4"

Write-Host "1/4 Pornesc Consul ..."
az containerapp update -g $rg -n consul --min-replicas 1 -o none
Write-Host "    Astept 30 de secunde sa porneasca Consul ..."
Start-Sleep -Seconds 30

Write-Host "2/4 Pornesc api-a si api-b (cate 2 copii) ..."
az containerapp update -g $rg -n api-a --min-replicas 2 -o none
az containerapp update -g $rg -n api-b --min-replicas 2 -o none

# Repornim API-urile, ca sa se inregistreze sigur in Consul-ul abia pornit
foreach ($app in "api-a", "api-b") {
    $rev = az containerapp show -g $rg -n $app --query properties.latestRevisionName -o tsv
    az containerapp revision restart -g $rg -n $app --revision $rev -o none
}

Write-Host "3/4 Pornesc gateway si sync ..."
az containerapp update -g $rg -n gateway --min-replicas 1 -o none
az containerapp update -g $rg -n sync --min-replicas 1 -o none

Write-Host "4/4 Astept 30 de secunde, apoi testez Gateway-ul ..."
Start-Sleep -Seconds 30

$gw = az containerapp show -g $rg -n gateway --query properties.configuration.ingress.fqdn -o tsv
1..4 | ForEach-Object {
    curl.exe -s -D - -o NUL "https://$gw/hotels?offset=0&limit=2" | Select-String "HTTP/|x-instance"
}

Write-Host ""
Write-Host "Gata. Gateway: https://$gw"

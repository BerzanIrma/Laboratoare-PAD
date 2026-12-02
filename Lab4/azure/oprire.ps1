# Opreste aplicatiile Lab 4 din Azure Container Apps, ca sa nu consume credit.
# Rulare (din folderul Lab4):  powershell -ExecutionPolicy Bypass -File .\azure\oprire.ps1
# Aplicatiile scad la 0 copii. Cele cu adresa (gateway, api-a, api-b, consul) se opresc
# dupa cateva minute fara cereri; sync se opreste imediat.

$rg = "pad-lab4"
$apps = "gateway", "api-a", "api-b", "sync", "consul"

foreach ($app in $apps) {
    Write-Host "Opresc $app ..."
    az containerapp update -g $rg -n $app --min-replicas 0 -o none
}

Write-Host ""
Write-Host "Gata. In 5-10 minute toate aplicatiile ajung la 0 copii."
Write-Host "Verificare: az containerapp list -g $rg --query `"[].{Nume:name, Copii:properties.template.scale.minReplicas}`" -o table"

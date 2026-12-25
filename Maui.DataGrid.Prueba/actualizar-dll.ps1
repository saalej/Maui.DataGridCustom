# Compila la libreria para Windows y deja la DLL donde la referencia la prueba.
$ErrorActionPreference = 'Stop'
$marco = 'net9.0-windows10.0.19041.0'
$libreria = Join-Path $PSScriptRoot '..\Maui.DataGrid\Maui.DataGrid.csproj'

dotnet build $libreria -c Release -p:CheckEolWorkloads=false
if ($LASTEXITCODE -ne 0) { throw 'No se pudo compilar la libreria.' }

$destino = Join-Path $PSScriptRoot 'Libs'
New-Item -ItemType Directory -Force $destino | Out-Null
Copy-Item (Join-Path $PSScriptRoot "..\Maui.DataGrid\bin\Release\$marco\Maui.DataGrid.dll") $destino -Force
Write-Host "DLL actualizada en $destino"

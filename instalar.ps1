# Instala GlucoPC para el usuario actual (no necesita permisos de administrador)
param([switch]$Desinstalar)
$ErrorActionPreference = 'Stop'
$dest = Join-Path $env:LOCALAPPDATA 'Programs\GlucoPC'
$exe = Join-Path $dest 'GlucoPC.exe'
$menu = Join-Path ([Environment]::GetFolderPath('Programs')) 'GlucoPC.lnk'
$desk = Join-Path ([Environment]::GetFolderPath('Desktop')) 'GlucoPC.lnk'
$startup = Join-Path ([Environment]::GetFolderPath('Startup')) 'GlucoPC.lnk'
$run = 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Run'

Get-Process GlucoPC -ErrorAction SilentlyContinue | Stop-Process -Force
Start-Sleep -Milliseconds 500

if ($Desinstalar) {
    Remove-ItemProperty -Path $run -Name GlucoPC -ErrorAction SilentlyContinue
    Remove-Item $menu, $desk, $startup -ErrorAction SilentlyContinue
    Remove-Item $dest -Recurse -Force -ErrorAction SilentlyContinue
    Write-Host 'GlucoPC desinstalado. Tu configuracion sigue en' (Join-Path $env:APPDATA 'GlucoPC')
    return
}

New-Item -ItemType Directory -Force $dest | Out-Null
Copy-Item (Join-Path $PSScriptRoot 'GlucoPC.exe') $exe -Force
Copy-Item (Join-Path $PSScriptRoot 'LEEME.md') $dest -Force -ErrorAction SilentlyContinue
if ($PSScriptRoot -ne $dest) { Copy-Item (Join-Path $PSScriptRoot 'instalar.ps1'), (Join-Path $PSScriptRoot 'Desinstalar.bat') $dest -Force }

$sh = New-Object -ComObject WScript.Shell
foreach ($p in @($menu, $desk)) {
    $l = $sh.CreateShortcut($p)
    $l.TargetPath = $exe
    $l.WorkingDirectory = $dest
    $l.Description = 'GlucoPC - glucosa en pantalla'
    $l.IconLocation = "$exe,0"
    $l.Save()
}
# Arrancar al encender el PC (minimizado: solo overlay + icono de bandeja).
# Acceso en la carpeta Inicio (Administrador de tareas > Aplicaciones de arranque) + entrada Run de respaldo.
$l = $sh.CreateShortcut($startup)
$l.TargetPath = $exe; $l.Arguments = '/min'; $l.WorkingDirectory = $dest; $l.IconLocation = "$exe,0"; $l.Save()
Set-ItemProperty -Path $run -Name GlucoPC -Value ('"' + $exe + '" /min')
Remove-ItemProperty -Path 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\Run' -Name GlucoPC -ErrorAction SilentlyContinue
Remove-ItemProperty -Path 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\StartupFolder' -Name GlucoPC.lnk -ErrorAction SilentlyContinue
try { ie4uinit.exe -show } catch { }

Start-Process $exe
Write-Host "GlucoPC instalado en $dest"

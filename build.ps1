# Compila o Snoop WinZones (C# 5, .NET Framework 4.x, sem dependencias externas).
# Gera dist\SnoopWinZones.exe com icone, logo embutido e manifest de administrador.
$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $MyInvocation.MyCommand.Path
$csc = "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if (-not (Test-Path $csc)) { $csc = "$env:WINDIR\Microsoft.NET\Framework\v4.0.30319\csc.exe" }
$out = Join-Path $root "dist\SnoopWinZones.exe"
New-Item -ItemType Directory -Force -Path (Join-Path $root "dist") | Out-Null
& $csc /nologo /codepage:65001 /target:winexe /optimize+ /out:$out `
  /win32icon:"$root\assets\app.ico" `
  /win32manifest:"$root\src\app.manifest" `
  /resource:"$root\assets\logo-512.png,SnoopWinZones.logo.png" `
  /resource:"$root\assets\qr-pix.png,SnoopWinZones.qr-pix.png" `
  /resource:"$root\assets\pix-payload.txt,SnoopWinZones.pix-payload.txt" `
  /r:System.dll /r:System.Core.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll `
  "$root\src\SnoopWinZones.cs"
if ($LASTEXITCODE -ne 0) { throw "falha ao compilar (exit $LASTEXITCODE)" }
Get-Item $out | Select-Object FullName, Length, LastWriteTime

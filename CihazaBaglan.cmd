@echo off
if exist "%~dp0MHS-5200A.exe" (
  start "" "%~dp0MHS-5200A.exe" --connect-com4
) else (
  start "" "%~dp0bin\Release\net10.0-windows\MHS5200A.Studio.exe" --connect-com4
)

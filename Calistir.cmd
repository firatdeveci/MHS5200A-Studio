@echo off
if exist "%~dp0MHS-5200A.exe" (
  start "" "%~dp0MHS-5200A.exe"
) else (
  start "" "%~dp0bin\Release\net10.0-windows\MHS5200A.Studio.exe"
)

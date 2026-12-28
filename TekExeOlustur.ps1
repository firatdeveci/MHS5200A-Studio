param([string]$OutputDirectory=$PSScriptRoot)
$ErrorActionPreference='Stop'
$project=Join-Path $PSScriptRoot 'MHS5200A.Studio.csproj'
$publishFolder=Join-Path $PSScriptRoot 'bin\Release\SingleExe'
dotnet publish $project -c Release -r win-x64 --self-contained true -p:PublishProfile=SingleExe -p:NuGetAudit=false -o $publishFolder
if($LASTEXITCODE -ne 0){throw 'Tek EXE yayını başarısız.'}
New-Item -ItemType Directory -Path $OutputDirectory -Force | Out-Null
$binary=Join-Path $publishFolder 'MHS5200A.Studio.exe'
Copy-Item -LiteralPath $binary -Destination (Join-Path $OutputDirectory 'MHS-5200A.exe') -Force
Copy-Item -LiteralPath $binary -Destination (Join-Path $PSScriptRoot 'MHS-5200A.exe') -Force
Write-Output (Join-Path $OutputDirectory 'MHS-5200A.exe')

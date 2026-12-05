$ErrorActionPreference = 'Stop'
$projectPath = Join-Path $PSScriptRoot 'source/Any2XInput.csproj'
$outputPath = Join-Path $PSScriptRoot 'app'
dotnet publish $projectPath -c Release -r win-x64 --self-contained true -o $outputPath -p:PublishSingleFile=false
if ($LASTEXITCODE -ne 0) { throw 'Build failed' }
Write-Output "Built $outputPath/Any2XInput.exe"

<#
.SYNOPSIS
Publishes the production desktop app without symbols or development content.
.PARAMETER SelfContained
Includes only the .NET runtime selected by the desktop project's framework references for MSIX packaging.
#>
param([string]$OutputDirectory = (Join-Path $PSScriptRoot '../artifacts/publish/desktop'),
    [ValidatePattern('^\d+\.\d+\.\d+$')][string]$Version = '0.1.0',
    [switch]$SelfContained)
$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot 'Enter-Development.ps1')
$repo = Split-Path $PSScriptRoot -Parent
$OutputDirectory = [IO.Path]::GetFullPath($OutputDirectory)
if ((Test-Path -LiteralPath $OutputDirectory) -and @(Get-ChildItem -LiteralPath $OutputDirectory -Force).Count -gt 0) { throw '发布暂存目录非空。正式安装请使用 New-LiveLingoPackage.ps1 和包内 Install.ps1，固定安装名称 desktop。' }
$log = Join-Path $env:TEMP ('desktop-publish-' + [guid]::NewGuid().ToString('N') + '.log')
dotnet restore (Join-Path $repo 'src/LiveLingo.Desktop.Windows/LiveLingo.Desktop.Windows.csproj') --locked-mode --disable-build-servers -r win-x64 "-p:SelfContained=$($SelfContained.IsPresent.ToString().ToLowerInvariant())" *> $log
if ($LASTEXITCODE -ne 0) { Select-String -LiteralPath $log -Pattern '\berror\b'; throw "Locked restore failed; log=$log" }
dotnet publish (Join-Path $repo 'src/LiveLingo.Desktop.Windows/LiveLingo.Desktop.Windows.csproj') -c Release -r win-x64 --no-restore --disable-build-servers --self-contained $SelfContained.IsPresent.ToString().ToLowerInvariant() "-p:Version=$Version" -p:PublishTrimmed=false -p:PublishAot=false -p:PublishSingleFile=false -p:CopyOutputSymbolsToPublishDirectory=false -p:PublishDocumentationFiles=false -o $OutputDirectory -v:q *> $log
$result = $LASTEXITCODE
Select-String -LiteralPath $log -Pattern '\berror\b'
if ($result -ne 0) { throw "PublishExit=$result; log=$log" }
$required = @('LiveLingo.Desktop.Windows.exe', 'scripts/Get-LiveLingoRuntimeProfile.ps1', 'workers/qwen_asr/service.py', 'tools/model_eval/common.py', 'tools/model_eval/prepare_model.py', 'tools/model_eval/download.py')
foreach ($profile in @('win-x64-cpu', 'win-x64-rocm', 'win-x64-cu128', 'win-x64-cu130')) {
    $required += "runtime-profiles/$profile/profile.json", "runtime-profiles/$profile/requirements.lock"
}
foreach ($relative in $required) { if (-not (Test-Path -LiteralPath (Join-Path $OutputDirectory $relative) -PathType Leaf)) { throw "发布依赖缺失：$relative" } }
Write-Output "PublishExit=0; Executable=$(Join-Path $OutputDirectory 'LiveLingo.Desktop.Windows.exe')"

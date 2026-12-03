<#
.SYNOPSIS
Selects a fresh local ASR profile using installed display drivers. Outputs one profile ID.
#>
#requires -Version 5.1

function Select-LiveLingoRuntimeProfile {
    <# .SYNOPSIS Matches a driver and device against the architectures shipped by the pinned wheels. #>
    param([string]$NvidiaDevice, [object[]]$RadeonDevices, [string]$ProcessorName)
    if ($NvidiaDevice -match '^\s*(\d+\.\d+)\s*,\s*(\d+\.\d+)\s*$') {
        $driver = [version]$Matches[1]
        $capability = [version]$Matches[2]
        $modern = $capability -eq [version]'7.5' -or $capability.Major -in @(8, 9, 10, 12)
        if ($modern -and $driver -ge [version]'580.0') { return 'win-x64-cu130' }
        if (($modern -or $capability -eq [version]'7.0') -and $driver -ge [version]'572.61') { return 'win-x64-cu128' }
    }
    foreach ($gpu in $RadeonDevices) {
        $version = $gpu.DriverVersion -as [version]
        if ($gpu.ConfigManagerErrorCode -ne 0 -or $gpu.PNPDeviceID -notlike 'PCI\VEN_1002&*' -or $version -lt [version]'32.0.23027.2005') { continue }
        $name = ($gpu.Name -replace '\(TM\)|[\u2122\u00ae]', '').Trim()
        if ($name -match '^(?:AMD )?Radeon (?:RX (?:9070(?: XT)?|9060 XT|7900 XTX|7700)|AI PRO R9700|PRO W7900(?: Dual Slot)?)$') { return 'win-x64-rocm' }
        if ($name -match '^(?:AMD )?Radeon (?:(?:8060S|8050S|890M|880M)(?: Graphics)?|Graphics)$' -and
            $ProcessorName -match '\bRyzen AI (?:Max\+ 395|Max (?:390|385)|9 HX (?:375|370|475|470)|9 (?:365|465))\b') { return 'win-x64-rocm' }
    }
    return 'win-x64-cpu'
}

function Get-LiveLingoRuntimeProfile {
    <# .SYNOPSIS Queries the default NVIDIA GPU, then checks active AMD display adapters if needed. #>
    $smi = Join-Path ([Environment]::SystemDirectory) 'nvidia-smi.exe'
    if (!(Test-Path -LiteralPath $smi -PathType Leaf)) { $smi = Join-Path $env:ProgramFiles 'NVIDIA Corporation\NVSMI\nvidia-smi.exe' }
    if (Test-Path -LiteralPath $smi -PathType Leaf) {
        $info = New-Object Diagnostics.ProcessStartInfo
        $info.FileName = $smi
        $info.Arguments = '-i 0 --query-gpu=driver_version,compute_cap --format=csv,noheader,nounits'
        $info.UseShellExecute = $false
        $info.CreateNoWindow = $true
        $info.RedirectStandardOutput = $true
        $info.RedirectStandardError = $true
        $process = New-Object Diagnostics.Process
        $process.StartInfo = $info
        try {
            if ($process.Start()) {
                $output = $process.StandardOutput.ReadToEndAsync()
                $errorOutput = $process.StandardError.ReadToEndAsync()
                if (!$process.WaitForExit(3000)) { $process.Kill(); $process.WaitForExit() }
                elseif ($process.ExitCode -eq 0) {
                    $null = $errorOutput.GetAwaiter().GetResult()
                    $profile = Select-LiveLingoRuntimeProfile -NvidiaDevice $output.GetAwaiter().GetResult()
                    if ($profile -ne 'win-x64-cpu') { return $profile }
                }
            }
        } catch [System.ComponentModel.Win32Exception], [System.InvalidOperationException], [System.IO.IOException] {
            # A missing or unavailable NVIDIA driver does not preclude a working AMD device.
        } finally { $process.Dispose() }
    }
    try {
        $adapters = @(Get-CimInstance Win32_VideoController -Property Name,DriverVersion,PNPDeviceID,ConfigManagerErrorCode -OperationTimeoutSec 2 -ErrorAction Stop |
            Where-Object { $_.PNPDeviceID -like 'PCI\VEN_1002&*' -and $_.ConfigManagerErrorCode -eq 0 })
        $processor = ''
        if ($adapters.Name -match 'Graphics|8060S|8050S|890M|880M') {
            $processor = (Get-CimInstance Win32_Processor -Property Name -OperationTimeoutSec 2 -ErrorAction SilentlyContinue | Select-Object -First 1).Name
        }
        return Select-LiveLingoRuntimeProfile -RadeonDevices $adapters -ProcessorName $processor
    } catch { return 'win-x64-cpu' }
}

if ($MyInvocation.InvocationName -ne '.') { Get-LiveLingoRuntimeProfile }

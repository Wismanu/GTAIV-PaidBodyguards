$ErrorActionPreference = 'Stop'
$scriptDir = Split-Path -Parent $MyInvocation.MyCommand.Path
$gtaDir = Split-Path -Parent $scriptDir
$csc = 'C:\Windows\Microsoft.NET\Framework\v4.0.30319\csc.exe'
$hookDll = Join-Path $gtaDir 'ScriptHookDotNet.asi'
$outDll = Join-Path $scriptDir 'PaidBodyguards.net.dll'
$srcPattern = Join-Path $scriptDir 'src\PaidBodyguards*.cs'

if (-not (Test-Path $csc)) {
    throw "No se encontro csc.exe en: $csc"
}
if (-not (Test-Path $hookDll)) {
    throw "No se encontro ScriptHookDotNet.asi en: $hookDll"
}

Push-Location $scriptDir
try {
    & $csc /nologo /warn:4 /optimize+ /target:library /out:$outDll `
        /r:System.dll `
        /r:System.Windows.Forms.dll `
        /r:System.Drawing.dll `
        /r:$hookDll `
        'src\PaidBodyguards*.cs'

    if ($LASTEXITCODE -ne 0) {
        exit $LASTEXITCODE
    }

    $dllInfo = Get-Item $outDll
    Write-Host "Compilacion exitosa: $($dllInfo.Name) ($($dllInfo.Length) bytes)"
}
finally {
    Pop-Location
}

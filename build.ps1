param([switch]$Test)
$ErrorActionPreference='Stop'
Push-Location $PSScriptRoot
try {
    $compiler="$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
    if(!(Test-Path $compiler)){ throw 'Requires 64-bit Windows 10/11 and .NET Framework 4.x' }
    $kind=if($Test){'exe'}else{'winexe'}
    $output=if($Test){'Verify.exe'}else{'SteakDesk.exe'}
    & $compiler /nologo /codepage:65001 /platform:x64 "/target:$kind" "/out:$output" /r:System.Drawing.dll /r:System.Windows.Forms.dll Store.cs Main.cs Extras.cs Reservations.cs Program.cs
    if($LASTEXITCODE){throw 'Compilation failed'}
    if($Test){
        & .\Verify.exe --test
        if($LASTEXITCODE){throw 'Verification failed'}
    }
} finally {Pop-Location}

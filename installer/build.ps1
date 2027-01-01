$ErrorActionPreference="Stop"
Push-Location "$PSScriptRoot/.."
try {
    $out="bin/release-payload"
    dotnet publish MortyTV.csproj -c Release -r win-x64 --self-contained true -p:ReleaseSetup=true -o $out
    if($LASTEXITCODE){throw "Publish failed"}
    $runtime=(Get-Content "$out/MortyTV.deps.json" -Raw | ConvertFrom-Json).libraries.PSObject.Properties.Name | Where-Object {$_ -like "*Microsoft.NETCore.App.Runtime.win-x64/*"} | Select-Object -First 1
    $ver=$runtime.Split("/")[-1]
    $nuget=(dotnet nuget locals global-packages --list).Split(" ",2)[1]
    Copy-Item "$nuget/microsoft.netcore.app.runtime.win-x64/$ver/LICENSE.TXT" "$out/DotNet-License.txt"
    Copy-Item "$nuget/microsoft.netcore.app.runtime.win-x64/$ver/THIRD-PARTY-NOTICES.TXT" "$out/DotNet-Notices.txt"
    Copy-Item "$nuget/microsoft.windowsdesktop.app.runtime.win-x64/$ver/LICENSE" "$out/Desktop-License.txt"
    Copy-Item installer/SDL*.txt $out
    $compiler=@("$env:LOCALAPPDATA/Programs/Inno Setup 6/ISCC.exe","${env:ProgramFiles(x86)}/Inno Setup 6/ISCC.exe") | Where-Object {Test-Path $_} | Select-Object -First 1
    if(!$compiler){throw "Inno Setup 6 required"}
    & $compiler /Qp installer/MortyTV.iss
    if($LASTEXITCODE){throw "Inno Setup failed"}
} finally {Pop-Location}

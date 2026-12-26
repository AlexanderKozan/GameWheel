[CmdletBinding()]
param([string] $Tag)

$ErrorActionPreference = 'Stop'
$env:DOTNET_CLI_TELEMETRY_OPTOUT = '1'
Push-Location (Split-Path $PSScriptRoot -Parent)
try {
    $project = 'GameWheelApp/GameWheel.App.csproj'
    $version = ([xml](Get-Content $project -Raw)).Project.PropertyGroup.Version
    if ($version -notmatch '^\d+\.\d+\.\d+-alpha\.\d+$') { throw "Invalid alpha version $version" }
    if ($Tag -and $Tag -cne "v$version") { throw "Expected tag v$version" }

    dotnet build GameWheel.slnx -c Release -m:1 --disable-build-servers
    if ($LASTEXITCODE) { throw 'Build failed' }
    dotnet test GameWheel.slnx -c Release --no-build -m:1
    if ($LASTEXITCODE) { throw 'Tests failed' }

    $name = "GameWheel-v$version-win-x64"
    $output = "artifacts/$name"
    $zip = "$output.zip"
    New-Item -ItemType Directory -Path $output -Force | Out-Null
    dotnet publish $project -c Release -r win-x64 --self-contained true -m:1 --disable-build-servers `
        -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true `
        -p:DebugType=None -p:DebugSymbols=false -o $output
    if ($LASTEXITCODE) { throw 'Publish failed' }

    Copy-Item docs/tester/*.txt -Destination $output -Force
    $files = 'GameWheel.exe','settings.json','demo.json','skyrim.json','dragon-age.json','README-DE.txt','README-EN.txt','Feedback.txt'
    $paths = foreach ($file in $files) { Join-Path $output $file }
    foreach ($file in $paths) {
        if (!(Test-Path -LiteralPath $file -PathType Leaf)) { throw "Missing $file" }
    }
    Compress-Archive -LiteralPath $paths -DestinationPath $zip -Force
    $hash = (Get-FileHash -LiteralPath $zip -Algorithm SHA256).Hash.ToLowerInvariant()
    "$hash  $name.zip" | Set-Content "$zip.sha256" -Encoding ascii
    Write-Output "$zip  SHA256 $hash"
}
finally {
    Pop-Location
}

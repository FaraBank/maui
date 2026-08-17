Push-Location $PSScriptRoot

try {
    dotnet nswag run nswag.json

    if ($LASTEXITCODE -ne 0) {
        throw "NSwag failed."
    }
}
finally {
    Pop-Location
}
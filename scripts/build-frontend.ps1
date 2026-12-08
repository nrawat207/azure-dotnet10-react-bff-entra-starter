$ErrorActionPreference = 'Stop'

$repositoryRoot = Resolve-Path (Join-Path $PSScriptRoot '..')
$frontendPath = Join-Path $repositoryRoot 'src\frontend\starter-web'
$wwwrootPath = Join-Path $repositoryRoot 'src\backend\Starter.Bff\wwwroot'

Push-Location $frontendPath
try {
    npm ci
    if ($LASTEXITCODE -ne 0) {
        throw "npm ci failed with exit code $LASTEXITCODE."
    }

    npm run build
    if ($LASTEXITCODE -ne 0) {
        throw "npm run build failed with exit code $LASTEXITCODE."
    }
}
finally {
    Pop-Location
}

New-Item -ItemType Directory -Path $wwwrootPath -Force | Out-Null
Copy-Item (Join-Path $frontendPath 'dist\*') $wwwrootPath -Recurse -Force

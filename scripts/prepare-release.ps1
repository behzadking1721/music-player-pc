# Release Preparation Script
# Usage: .\scripts\prepare-release.ps1 -Version "1.0.0"

param(
    [Parameter(Mandatory=$true)]
    [string]$Version,
    
    [Parameter(Mandatory=$false)]
    [switch]$CreateTag = $false,
    
    [Parameter(Mandatory=$false)]
    [switch]$DryRun = $false
)

$ErrorActionPreference = "Stop"

Write-Host "🚀 Preparing release v$Version" -ForegroundColor Green

# Validate version format
if ($Version -notmatch '^\d+\.\d+\.\d+$') {
    Write-Error "Version must be in format Major.Minor.Patch (e.g., 1.0.0)"
    exit 1
}

# Check if working directory is clean
$gitStatus = git status --porcelain
if ($gitStatus -and -not $DryRun) {
    Write-Error "Working directory is not clean. Please commit or stash changes first."
    exit 1
}

# Update version in project files
Write-Host "📝 Updating version in project files..." -ForegroundColor Yellow

$projectFile = "MusicPlayerPC/MusicPlayerPC.csproj"
if (Test-Path $projectFile) {
    $content = Get-Content $projectFile -Raw
    $content = $content -replace '<Version>.*</Version>', "<Version>$Version</Version>"
    $content = $content -replace '<AssemblyVersion>.*</AssemblyVersion>', "<AssemblyVersion>$Version.0</AssemblyVersion>"
    $content = $content -replace '<FileVersion>.*</FileVersion>', "<FileVersion>$Version.0</FileVersion>"
    
    if (-not $DryRun) {
        Set-Content $projectFile $content
        Write-Host "✅ Updated $projectFile" -ForegroundColor Green
    } else {
        Write-Host "🔍 Would update $projectFile" -ForegroundColor Cyan
    }
}

# Build and test
Write-Host "🔨 Building and testing..." -ForegroundColor Yellow

if (-not $DryRun) {
    dotnet restore
    dotnet build --configuration Release
    dotnet test --configuration Release --no-build
    
    if ($LASTEXITCODE -ne 0) {
        Write-Error "Build or tests failed"
        exit 1
    }
    
    Write-Host "✅ Build and tests passed" -ForegroundColor Green
} else {
    Write-Host "🔍 Would run: dotnet restore, build, and test" -ForegroundColor Cyan
}

# Create and push tag
if ($CreateTag) {
    $tagName = "v$Version"
    
    if (-not $DryRun) {
        git add .
        git commit -m "chore: bump version to $Version"
        git tag -a $tagName -m "Release $Version"
        
        Write-Host "✅ Created tag $tagName" -ForegroundColor Green
        Write-Host "📤 Push with: git push origin main --tags" -ForegroundColor Yellow
    } else {
        Write-Host "🔍 Would create tag $tagName and commit changes" -ForegroundColor Cyan
    }
}

Write-Host ""
Write-Host "🎉 Release preparation complete!" -ForegroundColor Green
# Music Player PC - GitHub Setup Script
# Usage: .\setup-github.ps1 -Username "your-username" -RepoName "music-player-pc"

param(
    [Parameter(Mandatory=$true)]
    [string]$Username,
    
    [Parameter(Mandatory=$false)]
    [string]$RepoName = "music-player-pc",
    
    [Parameter(Mandatory=$false)]
    [switch]$DryRun = $false
)

$ErrorActionPreference = "Stop"

Write-Host "🚀 Setting up Music Player PC for GitHub" -ForegroundColor Green
Write-Host "Repository: https://github.com/$Username/$RepoName" -ForegroundColor Cyan

# Check if git is installed
try {
    git --version | Out-Null
} catch {
    Write-Error "Git is not installed or not in PATH"
    exit 1
}

# Initialize git repository
if (-not (Test-Path ".git")) {
    Write-Host "📁 Initializing Git repository..." -ForegroundColor Yellow
    if (-not $DryRun) {
        git init
        git branch -M main
    } else {
        Write-Host "🔍 Would run: git init && git branch -M main" -ForegroundColor Cyan
    }
}

# Add all files
Write-Host "📝 Adding files to Git..." -ForegroundColor Yellow
if (-not $DryRun) {
    git add .
    git status
} else {
    Write-Host "🔍 Would run: git add ." -ForegroundColor Cyan
}

# Create initial commit
Write-Host "💾 Creating initial commit..." -ForegroundColor Yellow
$commitMessage = @"
Initial commit: Complete Music Player PC project

Features:
- WinUI 3 music player with modern interface
- Advanced audio fingerprinting with Chromaprint
- Metadata enrichment from MusicBrainz
- Cover art and lyrics integration
- Multi-language support (English/Persian)
- Comprehensive test suite (Unit + Integration + Benchmarks)
- Complete CI/CD pipeline with GitHub Actions
- Code coverage and static analysis
- Documentation with DocFX
- Landing page and marketing assets
- Complete branding package

Tech Stack:
- .NET 7.0 + WinUI 3
- Entity Framework Core + SQLite
- xUnit + FluentAssertions + Moq
- BenchmarkDotNet for performance testing
- SonarCloud for code quality
- Sentry for telemetry
- DocFX for documentation
"@

if (-not $DryRun) {
    git commit -m $commitMessage
} else {
    Write-Host "🔍 Would create commit with message:" -ForegroundColor Cyan
    Write-Host $commitMessage -ForegroundColor Gray
}

# Add remote origin
$remoteUrl = "https://github.com/$Username/$RepoName.git"
Write-Host "🔗 Adding remote origin: $remoteUrl" -ForegroundColor Yellow

if (-not $DryRun) {
    try {
        git remote add origin $remoteUrl
    } catch {
        Write-Host "⚠️ Remote origin already exists, updating..." -ForegroundColor Yellow
        git remote set-url origin $remoteUrl
    }
} else {
    Write-Host "🔍 Would add remote: $remoteUrl" -ForegroundColor Cyan
}

# Push to GitHub
Write-Host "🚀 Pushing to GitHub..." -ForegroundColor Yellow
if (-not $DryRun) {
    Write-Host "Please make sure you have:" -ForegroundColor Red
    Write-Host "1. Created the repository on GitHub: https://github.com/$Username/$RepoName" -ForegroundColor White
    Write-Host "2. Set up authentication (GitHub CLI, SSH key, or Personal Access Token)" -ForegroundColor White
    Write-Host ""
    
    $confirm = Read-Host "Ready to push? (y/N)"
    if ($confirm -eq 'y' -or $confirm -eq 'Y') {
        git push -u origin main
        Write-Host "✅ Successfully pushed to GitHub!" -ForegroundColor Green
    } else {
        Write-Host "⏸️ Push cancelled. Run 'git push -u origin main' when ready." -ForegroundColor Yellow
    }
} else {
    Write-Host "🔍 Would run: git push -u origin main" -ForegroundColor Cyan
}

Write-Host ""
Write-Host "🎉 Setup complete!" -ForegroundColor Green
Write-Host "Next steps:" -ForegroundColor Yellow
Write-Host "1. Go to https://github.com/$Username/$RepoName/settings/secrets/actions" -ForegroundColor White
Write-Host "2. Add required secrets:" -ForegroundColor White
Write-Host "   - SONAR_TOKEN (for SonarCloud)" -ForegroundColor Gray
Write-Host "   - SENTRY_DSN (for telemetry)" -ForegroundColor Gray
Write-Host "   - COVERAGE_GIST_ID (for coverage badge)" -ForegroundColor Gray
Write-Host "3. Enable GitHub Pages in repository settings" -ForegroundColor White
Write-Host "4. Enable Discussions in repository settings" -ForegroundColor White
Write-Host ""
Write-Host "Repository URL: https://github.com/$Username/$RepoName" -ForegroundColor Cyan
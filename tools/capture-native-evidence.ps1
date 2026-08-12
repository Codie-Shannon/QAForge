param(
    [string]$RepoRoot = (Split-Path -Parent $PSScriptRoot)
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
Set-Location $RepoRoot

function Resolve-Browser {
    foreach ($Path in @(
        'C:\Program Files (x86)\Microsoft\Edge\Application\msedge.exe',
        'C:\Program Files\Microsoft\Edge\Application\msedge.exe',
        'C:\Program Files\Google\Chrome\Application\chrome.exe',
        'C:\Program Files (x86)\Google\Chrome\Application\chrome.exe'
    )) {
        if (
            Test-Path `
                -LiteralPath $Path `
                -PathType Leaf
        ) {
            return $Path
        }
    }

    throw 'Microsoft Edge or Google Chrome is required.'
}

$Browser = Resolve-Browser

$Dll = Join-Path `
    $RepoRoot `
    'src\QAForge.Web\bin\Release\net8.0\QAForge.Web.dll'

$LogRoot = Join-Path `
    $RepoRoot `
    'artifacts\native-web'

$StdOut = Join-Path $LogRoot 'stdout.log'
$StdErr = Join-Path $LogRoot 'stderr.log'
$BaseUrl = 'http://127.0.0.1:5200'

New-Item `
    -ItemType Directory `
    -Force `
    -Path $LogRoot |
Out-Null

Remove-Item `
    -LiteralPath $StdOut, $StdErr `
    -Force `
    -ErrorAction SilentlyContinue

dotnet build `
    .\src\QAForge.Web\QAForge.Web.csproj `
    --configuration Release `
    --no-restore

if ($LASTEXITCODE -ne 0) {
    throw 'QAForge web build failed.'
}

$Process = Start-Process `
    -FilePath 'dotnet' `
    -ArgumentList @(
        $Dll,
        '--urls',
        $BaseUrl
    ) `
    -WorkingDirectory (Join-Path $RepoRoot 'src\QAForge.Web') `
    -RedirectStandardOutput $StdOut `
    -RedirectStandardError $StdErr `
    -PassThru

try {
    $Healthy = $false

    for ($Attempt = 1; $Attempt -le 40; $Attempt++) {
        Start-Sleep -Milliseconds 500

        try {
            $Health = Invoke-RestMethod `
                -Uri "$BaseUrl/health" `
                -TimeoutSec 2

            if ($Health.status -eq 'Healthy') {
                $Healthy = $true
                break
            }
        }
        catch {
        }

        if ($Process.HasExited) {
            break
        }
    }

    if (-not $Healthy) {
        throw 'QAForge web host did not become healthy.'
    }

    $Plan = @{
        id = 'PLAN-1'
        name = 'Synthetic release'
        cases = @(
            @{
                id = 'TC-1'
                title = 'Open dashboard'
                expected = 'Dashboard loads'
                severity = 'High'
            }
            @{
                id = 'TC-2'
                title = 'Export report'
                expected = 'Report downloads'
                severity = 'Medium'
            }
        )
    }

    $Run = Invoke-RestMethod `
        -Uri "$BaseUrl/api/runs/start" `
        -Method Post `
        -ContentType 'application/json' `
        -Body ($Plan | ConvertTo-Json -Depth 10)

    $RecordOne = @{
        run = $Run
        caseId = 'TC-1'
        status = 1
        notes = 'Synthetic pass'
        evidenceIds = @('EV-1')
    }

    $Run = Invoke-RestMethod `
        -Uri "$BaseUrl/api/runs/record" `
        -Method Post `
        -ContentType 'application/json' `
        -Body ($RecordOne | ConvertTo-Json -Depth 12)

    $RecordTwo = @{
        run = $Run
        caseId = 'TC-2'
        status = 2
        notes = 'Synthetic export failure'
        evidenceIds = @('EV-2')
    }

    $Run = Invoke-RestMethod `
        -Uri "$BaseUrl/api/runs/record" `
        -Method Post `
        -ContentType 'application/json' `
        -Body ($RecordTwo | ConvertTo-Json -Depth 12)

    $Readiness = Invoke-RestMethod `
        -Uri "$BaseUrl/api/runs/readiness" `
        -Method Post `
        -ContentType 'application/json' `
        -Body ($Run | ConvertTo-Json -Depth 12)

    $PilotStart = @{
        caseId = 'TC-2'
        steps = @(
            @{
                order = 1
                action = 'Open export'
                expected = 'Dialog opens'
                requiresEvidence = $true
            }
            @{
                order = 2
                action = 'Save report'
                expected = 'File exists'
                requiresEvidence = $true
            }
        )
    }

    $Session = Invoke-RestMethod `
        -Uri "$BaseUrl/api/testpilot/start" `
        -Method Post `
        -ContentType 'application/json' `
        -Body ($PilotStart | ConvertTo-Json -Depth 10)

    $EvidenceRequest = @{
        session = $Session
        evidenceId = 'EV-2'
    }

    $Session = Invoke-RestMethod `
        -Uri "$BaseUrl/api/testpilot/evidence" `
        -Method Post `
        -ContentType 'application/json' `
        -Body ($EvidenceRequest | ConvertTo-Json -Depth 12)

    $Session = Invoke-RestMethod `
        -Uri "$BaseUrl/api/testpilot/advance" `
        -Method Post `
        -ContentType 'application/json' `
        -Body ($Session | ConvertTo-Json -Depth 12)

    $BugRequest = @{
        testCase = $Plan.cases[1]
        result = $Run.results |
            Where-Object { $_.caseId -eq 'TC-2' }
        steps = $Session.steps
    }

    $Bug = Invoke-RestMethod `
        -Uri "$BaseUrl/api/bugs" `
        -Method Post `
        -ContentType 'application/json' `
        -Body ($BugRequest | ConvertTo-Json -Depth 12)

    $Ci = @{
        workflow = 'validate'
        commit = 'synthetic-head'
        state = 'passed'
        passed = 20
        failed = 0
    }

    $Proof = Invoke-RestMethod `
        -Uri "$BaseUrl/api/portfolio-proof" `
        -Method Post `
        -ContentType 'application/json' `
        -Body (@{
            run = $Run
            ci = $Ci
        } | ConvertTo-Json -Depth 12)

    if (
        $Readiness.state -ne 'NotReady' -or
        $Session.currentStep -ne 1 -or
        $Bug.severity -ne 'Medium' -or
        $Proof.failedCases -ne 1
    ) {
        throw 'QAForge native API smoke failed.'
    }

    $Specs = @(
        [pscustomobject]@{Group='screenshot-group-01-test-plans-manual-runs-and-release-readiness';File='01-desktop-overview.png';Page='overview.html';Size='1440,900'}
        [pscustomobject]@{Group='screenshot-group-01-test-plans-manual-runs-and-release-readiness';File='02-desktop-workflow.png';Page='workflow.html';Size='1440,900'}
        [pscustomobject]@{Group='screenshot-group-01-test-plans-manual-runs-and-release-readiness';File='03-desktop-review.png';Page='review.html';Size='1440,900'}
        [pscustomobject]@{Group='screenshot-group-01-test-plans-manual-runs-and-release-readiness';File='04-mobile-workflow.png';Page='workflow.html';Size='390,844'}

        [pscustomobject]@{Group='screenshot-group-02-testpilot-execution-evidence-and-bug-reports';File='01-desktop-assurance.png';Page='assurance.html';Size='1440,900'}
        [pscustomobject]@{Group='screenshot-group-02-testpilot-execution-evidence-and-bug-reports';File='02-desktop-reporting.png';Page='reporting.html';Size='1440,900'}
        [pscustomobject]@{Group='screenshot-group-02-testpilot-execution-evidence-and-bug-reports';File='03-desktop-boundaries.png';Page='boundaries.html';Size='1440,900'}
        [pscustomobject]@{Group='screenshot-group-02-testpilot-execution-evidence-and-bug-reports';File='04-mobile-assurance.png';Page='assurance.html';Size='390,844'}

        [pscustomobject]@{Group='screenshot-group-03-templates-imports-ci-results-and-portfolio-proof';File='01-desktop-operations.png';Page='operations.html';Size='1440,900'}
        [pscustomobject]@{Group='screenshot-group-03-templates-imports-ci-results-and-portfolio-proof';File='02-desktop-evidence.png';Page='evidence.html';Size='1440,900'}
        [pscustomobject]@{Group='screenshot-group-03-templates-imports-ci-results-and-portfolio-proof';File='03-desktop-release.png';Page='release.html';Size='1440,900'}
        [pscustomobject]@{Group='screenshot-group-03-templates-imports-ci-results-and-portfolio-proof';File='04-mobile-evidence.png';Page='evidence.html';Size='390,844'}
    )

    $ScreenshotRoot = Join-Path `
        $RepoRoot `
        'docs\screenshot-groups'

    $Profile = Join-Path `
        $env:TEMP `
        ('QAForge-Browser-' + [guid]::NewGuid().ToString('N'))

    New-Item `
        -ItemType Directory `
        -Force `
        -Path $Profile |
    Out-Null

    try {
        foreach ($Spec in $Specs) {
            $GroupDir = Join-Path `
                $ScreenshotRoot `
                $Spec.Group

            New-Item `
                -ItemType Directory `
                -Force `
                -Path $GroupDir |
            Out-Null

            $Output = Join-Path `
                $GroupDir `
                $Spec.File
            $CaptureUrl = "$BaseUrl/$($Spec.Page)"

            try { $Route = Invoke-WebRequest -Uri $CaptureUrl -UseBasicParsing -TimeoutSec 10 }
            catch { throw "Evidence route preflight failed for ${CaptureUrl}: $($_.Exception.Message)" }
            if ($Route.StatusCode -lt 200 -or $Route.StatusCode -ge 300 -or [string]::IsNullOrWhiteSpace($Route.Content)) {
                throw "Evidence route preflight returned an invalid response for $CaptureUrl"
            }
            if ($Route.Content -match '(?i)404|Not Found|page could not be found|Cannot GET|ERR_CONNECTION') {
                throw "Evidence route preflight found error-page content for $CaptureUrl"
            }

            Remove-Item `
                -LiteralPath $Output `
                -Force `
                -ErrorAction SilentlyContinue

            $BrowserArgs = @(
                '--headless=new'
                '--disable-gpu'
                '--hide-scrollbars'
                "--user-data-dir=$Profile"
                "--window-size=$($Spec.Size)"
                "--screenshot=$Output"
                $CaptureUrl
            )

            $Capture = Start-Process `
                -FilePath $Browser `
                -ArgumentList $BrowserArgs `
                -Wait `
                -PassThru

            if (
                $Capture.ExitCode -ne 0 -or
                -not (
                    Test-Path `
                        -LiteralPath $Output `
                        -PathType Leaf
                )
            ) {
                throw "Screenshot failed: $($Spec.File)"
            }
        }
    }
    finally {
        Remove-Item `
            -LiteralPath $Profile `
            -Recurse `
            -Force `
            -ErrorAction SilentlyContinue
    }

    $Smoke = [ordered]@{
        health = $Health
        run = $Run
        readiness = $Readiness
        testPilot = $Session
        bug = $Bug
        portfolioProof = $Proof
    }

    [System.IO.File]::WriteAllText(
        (Join-Path $LogRoot 'api-smoke.json'),
        (($Smoke | ConvertTo-Json -Depth 20) + "`n"),
        (New-Object System.Text.UTF8Encoding($false))
    )

    Write-Host 'QAFORGE NATIVE WEB EVIDENCE PASSED' `
        -ForegroundColor Green

    Write-Host (
        'Run/readiness/TestPilot/bug/portfolio-proof smoke: passed'
    )

    Write-Host 'Native screenshots: 12'
}
finally {
    if ($Process -and -not $Process.HasExited) {
        Stop-Process `
            -Id $Process.Id `
            -Force `
            -ErrorAction SilentlyContinue

        $Process.WaitForExit()
    }
}

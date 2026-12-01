<#
.SYNOPSIS
  Runs the real lab verifier for every part of Code101 that is not yet verified. Uses no AI tokens.

.DESCRIPTION
  Each entry is one `python scripts/verify_labs.py <filter>` run (filters are path substrings; several in one
  run would be OR-ed, so every entry runs on its own). Output goes to verify-logs\<name>.txt and a summary table
  prints at the end. A failing entry never stops the run. Supabase is left out on purpose.

  Already verified and NOT in this plan: Python, C#, Web, Go, Rust, Docker and Databases at level 101, and the
  platform and four backend capstones (see docs/VERIFIED.md).

  Ollama is left out on purpose (those labs are not required). Visual Studio's CMake, Ninja, vcpkg and the MSVC
  environment are put on PATH for this run only. Labs whose tool is still missing (gcc, uv, helm, kind, buf...)
  are reported as UNVERIFIED, which is not a failure; the list below shows them before anything runs.

  Heavy parts: Docker entries need Docker Desktop running; flutter and kotlin need the Android SDK; capstones
  start Docker stacks and share ports 8000/8180/5432 (the verifier serialises them with a lock). The first C/C++ capstone build compiles vcpkg libraries (about 20
  minutes). Run the light entries first, the heavy ones when you can leave the computer alone.

.EXAMPLE
  .\scripts\verify_unverified.ps1 -List
  .\scripts\verify_unverified.ps1 -Only c-201,cpp-201,go-201
  .\scripts\verify_unverified.ps1 -Skip docker-201,docker-301
  .\scripts\verify_unverified.ps1 -Group light
#>
param(
    [string[]]$Only,
    [string[]]$Skip,
    [ValidateSet('all', 'light', 'docker', 'mobile', 'capstones')][string]$Group = 'all',
    [switch]$List,
    [switch]$NoTools,
    [switch]$KeepTools
)

$root = Split-Path $PSScriptRoot -Parent
Set-Location $root
$logs = Join-Path $root 'verify-logs'

# Visual Studio Build Tools bundle CMake, Ninja, vcpkg and the MSVC compiler but do not put them on PATH.
function Add-VsTools {
    $vs = 'C:\Program Files (x86)\Microsoft Visual Studio\18\BuildTools'
    if (-not (Test-Path $vs)) { return }
    $extra = @("$vs\Common7\IDE\CommonExtensions\Microsoft\CMake\CMake\bin", "$vs\Common7\IDE\CommonExtensions\Microsoft\CMake\Ninja", "$vs\VC\vcpkg") | Where-Object { Test-Path $_ }
    $env:PATH = ($extra -join ';') + ';' + $env:PATH
    if (-not $env:VCPKG_ROOT -and (Test-Path "$vs\VC\vcpkg")) { $env:VCPKG_ROOT = "$vs\VC\vcpkg" }
    $bat = "$vs\VC\Auxiliary\Build\vcvars64.bat"
    if (Test-Path $bat) {
        cmd /c "`"$bat`" >nul && set" | ForEach-Object {
            if ($_ -match '^([^=]+)=(.*)$') { [Environment]::SetEnvironmentVariable($Matches[1], $Matches[2], 'Process') }
        }
    }
}

# Tools named in the labs' verify.json "requires" that are not on PATH: those labs end as UNVERIFIED, not FAIL.
function Get-MissingTools([string[]]$Filters) {
    $missing = @{}
    Get-ChildItem -Recurse -Filter verify.json -Path (Join-Path $root 'source'), (Join-Path $root 'capstones') | ForEach-Object {
        $p = $_.FullName.Replace('\', '/')
        if (@($Filters | Where-Object { $p -like "*$_*" }).Count -gt 0) {
            foreach ($r in (Get-Content $_.FullName -Raw | ConvertFrom-Json).requires) {
                if ($r -and -not (Get-Command $r -ErrorAction SilentlyContinue)) { $missing[$r] = 1 }
            }
        }
    }
    ($missing.Keys | Sort-Object) -join ', '
}
Add-VsTools

# Small tools that some labs need are installed into the git-ignored folder .tools for this run only:
# uv (into a Python virtual environment), and buf, protoc-gen-go, protoc-gen-go-grpc, kind and helm (go install).
# The folder is deleted at the end unless you pass -KeepTools; -NoTools skips installing them.
$toolsDir = Join-Path $root '.tools'
function Install-ProjectTools([string]$Missing) {
    $names = @($Missing -split ',\s*' | Where-Object { $_ })
    if ($NoTools -or -not $names) { return }
    $bin = Join-Path $toolsDir 'bin'
    New-Item -ItemType Directory -Force -Path $bin | Out-Null
    $env:GOBIN = $bin
    $env:PATH = "$bin;$env:PATH"
    if ($names -contains 'uv') {
        $venv = Join-Path $toolsDir 'venv'
        if (-not (Test-Path "$venv\Scripts\uv.exe")) {
            Write-Host '    installing uv into .tools\venv ...'
            python -m venv $venv
            & "$venv\Scripts\python.exe" -m pip install --quiet --disable-pip-version-check uv
        }
        $env:PATH = "$venv\Scripts;$env:PATH"
    }
    $goTools = @{
        'buf'                = 'github.com/bufbuild/buf/cmd/buf@latest'
        'protoc-gen-go'      = 'google.golang.org/protobuf/cmd/protoc-gen-go@latest'
        'protoc-gen-go-grpc' = 'google.golang.org/grpc/cmd/protoc-gen-go-grpc@latest'
        'kind'               = 'sigs.k8s.io/kind@latest'
        'helm'               = 'helm.sh/helm/v4/cmd/helm@latest'
    }
    foreach ($n in $names) {
        if ($goTools.ContainsKey($n) -and -not (Test-Path "$bin\$n.exe")) {
            Write-Host "    installing $n into .tools\bin (go install) ..."
            go install $goTools[$n] 2>&1 | Out-Null
        }
    }
}

# Group: light = language and web labs, docker = needs Docker, mobile = Android SDK, capstones = stacks and GUIs.
$plan = @(
    @{ Name = 'c-101';              Filter = 'source/c/101';                     Group = 'light' },
    @{ Name = 'c-201';              Filter = 'source/c/201';                     Group = 'light' },
    @{ Name = 'cpp-101';            Filter = 'source/cpp/101';                   Group = 'light' },
    @{ Name = 'cpp-201';            Filter = 'source/cpp/201';                   Group = 'light' },
    @{ Name = 'cpp-301';            Filter = 'source/cpp/301';                   Group = 'light' },
    @{ Name = 'python-201';         Filter = 'source/python/201';                Group = 'light' },
    @{ Name = 'python-301';         Filter = 'source/python/301';                Group = 'light' },
    @{ Name = 'csharp-201';         Filter = 'source/csharp/201';                Group = 'light' },
    @{ Name = 'csharp-301';         Filter = 'source/csharp/301';                Group = 'light' },
    @{ Name = 'go-201';             Filter = 'source/go/201';                    Group = 'light' },
    @{ Name = 'go-301';             Filter = 'source/go/301';                    Group = 'light' },
    @{ Name = 'rust-201';           Filter = 'source/rust/201';                  Group = 'light' },
    @{ Name = 'rust-301';           Filter = 'source/rust/301';                  Group = 'light' },
    @{ Name = 'web-201';            Filter = 'source/web/201';                   Group = 'light' },
    @{ Name = 'web-301';            Filter = 'source/web/301';                   Group = 'light' },
    @{ Name = 'patterns';           Filter = 'source/patterns/';                 Group = 'light' },
    @{ Name = 'architecture';       Filter = 'source/architecture/';             Group = 'light' },
    @{ Name = 'angular';            Filter = 'source/angular/';                  Group = 'light' },
    @{ Name = 'react';              Filter = 'source/react/';                    Group = 'light' },
    @{ Name = 'flutter';            Filter = 'source/flutter/';                  Group = 'mobile' },
    @{ Name = 'kotlin';             Filter = 'source/kotlin/';                   Group = 'mobile' },
    @{ Name = 'docker-201';         Filter = 'source/docker/201';                Group = 'docker' },
    @{ Name = 'docker-301';         Filter = 'source/docker/301';                Group = 'docker' },
    @{ Name = 'databases-201';      Filter = 'source/databases/201';             Group = 'docker' },
    @{ Name = 'databases-301';      Filter = 'source/databases/301';             Group = 'docker' },
    @{ Name = 'authentik-101';      Filter = 'source/authentik/';                Group = 'docker' },
    # Chapter 01 of desktop-c and chapters 01 and 05 of desktop-cpp are already verified: not run again.
    @{ Name = 'cap-desktop-c';      Filter = @('capstones/desktop-c/source/phase-2', 'capstones/desktop-c/source/phase-3', 'capstones/desktop-c/source/phase-4', 'capstones/desktop-c/source/phase-5'); Group = 'capstones' },
    @{ Name = 'cap-desktop-cpp';    Filter = @('capstones/desktop-cpp/source/phase-2', 'capstones/desktop-cpp/source/phase-3', 'capstones/desktop-cpp/source/phase-4'); Group = 'capstones' },
    @{ Name = 'cap-web-angular';    Filter = 'capstones/web-angular/';           Group = 'capstones' },
    @{ Name = 'cap-web-react';      Filter = 'capstones/web-react/';             Group = 'capstones' },
    @{ Name = 'cap-mobile-flutter'; Filter = 'capstones/mobile-flutter/';        Group = 'capstones' },
    @{ Name = 'cap-mobile-kotlin';  Filter = 'capstones/mobile-kotlin/';         Group = 'capstones' },
    @{ Name = 'cap-platform-authentik';  Filter = 'capstones/platform-authentik/';  Group = 'capstones' },
    @{ Name = 'cap-backend-monolith';    Filter = 'capstones/backend-monolith/';    Group = 'capstones' },
    @{ Name = 'cap-backend-microservices'; Filter = 'capstones/backend-microservices/'; Group = 'capstones' }
)

if ($Only) { $selected = $plan | Where-Object { $Only -contains $_.Name } }
elseif ($Group -ne 'all') { $selected = $plan | Where-Object { $_.Group -eq $Group } } else { $selected = $plan }
if ($Skip) { $selected = $selected | Where-Object { $Skip -notcontains $_.Name } }

if ($List) {
    $selected | ForEach-Object {
        $miss = Get-MissingTools @($_.Filter)
        '{0,-27} {1,-10} python scripts/verify_labs.py {2}{3}' -f $_.Name, $_.Group, (@($_.Filter) -join ' '), $(if ($miss) { "   [missing tools: $miss]" } else { '' })
    }
    return
}

New-Item -ItemType Directory -Force -Path $logs | Out-Null
$env:PYTHONIOENCODING = 'utf-8'

$dockerOk = $false
if ($selected | Where-Object { $_.Group -in 'docker', 'capstones' }) {
    docker info *> $null
    $dockerOk = ($LASTEXITCODE -eq 0)
    if (-not $dockerOk) { Write-Warning 'Docker is not running: Docker and capstone entries will be skipped. Start Docker Desktop and re-run.' }
}

$results = @()
foreach ($e in $selected) {
    if ($e.Group -in 'docker', 'capstones' -and -not $dockerOk) {
        $results += [pscustomobject]@{ Name = $e.Name; Summary = 'SKIPPED (Docker not running)'; Minutes = 0 }
        continue
    }
    Write-Host ("`n=== {0}: python scripts/verify_labs.py {1}" -f $e.Name, (@($e.Filter) -join ' ')) -ForegroundColor Cyan
    $miss = Get-MissingTools @($e.Filter)
    if ($miss) {
        Install-ProjectTools $miss
        $miss = Get-MissingTools @($e.Filter)
    }
    if ($miss) { Write-Host "    missing tools (those labs will be UNVERIFIED): $miss" -ForegroundColor Yellow }
    $log = Join-Path $logs ($e.Name + '.txt')
    $sw = [Diagnostics.Stopwatch]::StartNew()
    & python scripts/verify_labs.py @($e.Filter) 2>&1 | Out-File -FilePath $log -Encoding utf8
    $sw.Stop()
    $line = Select-String -Path $log -Pattern '^\d+ passed' | Select-Object -Last 1
    $summary = if ($line) { $line.Line } else { 'no summary line: open ' + $log }
    Write-Host $summary
    $results += [pscustomobject]@{ Name = $e.Name; Summary = $summary; Minutes = [math]::Round($sw.Elapsed.TotalMinutes, 1) }
}

Write-Host "`n=== Summary (logs in verify-logs\) ===" -ForegroundColor Green
$results | Format-Table -AutoSize -Wrap
$results | ForEach-Object { "{0}`t{1}`t{2}" -f $_.Name, $_.Minutes, $_.Summary } | Out-File (Join-Path $logs 'SUMMARY.txt') -Encoding utf8

if (-not $KeepTools -and (Test-Path $toolsDir)) {
    Remove-Item $toolsDir -Recurse -Force -ErrorAction SilentlyContinue
    Write-Host 'Removed the temporary .tools folder (use -KeepTools to keep it).'
}

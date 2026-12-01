# PowerShell and Bash cheat sheet

> **Written for:** the terminals the lessons use: **PowerShell on Windows** (Windows PowerShell 5.1 and PowerShell 7 both work) and **Terminal with bash or zsh on macOS and Linux**. No shell version is pinned. Official docs: [PowerShell docs](https://learn.microsoft.com/powershell/), [about_Environment_Variables](https://learn.microsoft.com/powershell/module/microsoft.powershell.core/about/about_environment_variables), [GNU Bash manual](https://www.gnu.org/software/bash/manual/), [Linux man pages](https://man7.org/linux/man-pages/).

## Equivalent commands

| I want to | PowerShell (Windows) | bash / zsh (macOS, Linux) |
|-----------|----------------------|---------------------------|
| Where am I? | `Get-Location` (`pwd`) | `pwd` |
| List files | `Get-ChildItem` (`ls`, `dir`) | `ls -la` |
| Go into a folder / home | `cd lesson01` / `cd ~` | `cd lesson01` / `cd ~` |
| Make a folder | `mkdir code101` | `mkdir -p code101` |
| Make an empty file | `New-Item notes.txt` | `touch notes.txt` |
| Show a file | `Get-Content notes.txt` | `cat notes.txt` |
| First / last 10 lines | `Get-Content f -TotalCount 10` / `-Tail 10` | `head -n 10 f` / `tail -n 10 f` |
| Copy a file / folder | `Copy-Item a b` / `Copy-Item a b -Recurse` | `cp a b` / `cp -r a b` |
| Copy `.env.example` to `.env` | `Copy-Item .env.example .env` | `cp .env.example .env` |
| Move or rename | `Move-Item a b` | `mv a b` |
| Delete a file / folder | `Remove-Item f` / `Remove-Item d -Recurse` | `rm f` / `rm -r d` |
| Search inside files | `Select-String -Path *.md -Pattern "text"` | `grep -rn "text" .` |
| Find files by name | `Get-ChildItem -Recurse -Filter *.md` | `find . -name "*.md"` |
| Where is a command? | `Get-Command git` | `command -v git` (or `which git`) |
| Print a variable | `$env:NAME` | `echo "$NAME"` |
| Set for this terminal | `$env:NAME = "value"` | `export NAME=value` |
| Set permanently | `[Environment]::SetEnvironmentVariable("NAME","value","User")`, then open a new terminal | add `export NAME=value` to `~/.bashrc` or `~/.zshrc` |
| Show PATH, one per line | `$env:Path -split ';'` | `echo "$PATH" \| tr ':' '\n'` |
| Add to PATH (this terminal) | `$env:Path += ";C:\tools"` | `export PATH="$PATH:/opt/tools"` |
| Which process uses port 8000? | `Get-NetTCPConnection -LocalPort 8000` (note `OwningProcess`), then `Get-Process -Id <pid>` | `lsof -i :8000` or `ss -ltnp 'sport = :8000'` |
| Stop that process | `Stop-Process -Id <pid>` | `kill <pid>` |
| Run a script in this folder | `.\script.ps1` | `./script.sh` (after `chmod +x script.sh`) |
| Call a web API | `Invoke-RestMethod http://127.0.0.1:8000/health` or `curl.exe` | `curl http://127.0.0.1:8000/health` |
| Stop a running program | Ctrl+C | Ctrl+C |

## Habits that differ

| Topic | PowerShell | bash / zsh |
|-------|------------|------------|
| Path separator | `\` (`/` also works) | `/` |
| PATH separator | `;` | `:` |
| Pipes carry | objects (`Get-Process \| Where-Object CPU -gt 10`) | text (`ps aux \| grep node`) |
| Variables | `$name = "x"` | `name=x` (no spaces around `=`) |
| Line continuation | backtick `` ` `` at the end | backslash `\` at the end |
| Case of commands | not case sensitive | case sensitive |
| New PATH or variable | visible only in terminals opened afterwards (permanent change) | same: open a new terminal |
| Quote a path with spaces | `"C:\Program Files\x"` | `"/path with spaces/x"` |

## Safe habits

- Read a command before you run it; `Remove-Item` and `rm -r` do not ask and have no undo.
- Check `Get-Location` / `pwd` before deleting or running a build.
- Put secrets in an ignored `.env` file or the environment, never on the command line you share or in a commit.
- In Windows PowerShell, `curl` is an alias for `Invoke-WebRequest`; type `curl.exe` for the real program.

## Common mistakes

> - **`The term 'gcc' (or 'dotnet', 'cmake', 'go') is not recognized`**: the tool is not on `PATH`, or the terminal was opened before the install; fix PATH, then open a new terminal.
> - **Wrong folder**: `go.mod file not found`, `can't open file '...main.py'`, no `Cargo.toml`: run `Get-Location` / `pwd` and `cd` to the lesson folder.
> - **Notepad saves `index.html.txt`**: turn on file name extensions in File Explorer and check the final name.
> - **Inner quotes vanish in Windows PowerShell 5.1** when you pass JSON to a program: put the body in a file and use `--data "@file.json"`.
> - **PATH or variable change does not "stick"**: it only affected this terminal (or only new terminals); open a new one to test.

**Learn it:** [Hello, Python (folders, `cd`, `mkdir`)](../../tutorials/python/101-zero-to-hero/phase-1-foundations/01-hello-python.md), [Hello, Go (PATH and working folder)](../../tutorials/go/101-zero-to-hero/phase-1-foundations/01-hello-go.md), [Hello, Rust (terminal, shell, PATH)](../../tutorials/rust/101-zero-to-hero/phase-1-foundations/01-hello-rust.md), [HTTP primer (curl.exe in PowerShell)](../../capstones/platform/tutorials/phase-0-primers/02-http-and-rest.md). Terms: [Rust glossary](../../tutorials/rust/GLOSSARY.md) (terminal, shell, prompt, PATH).

---
track: docker
level: 101
phase: 1
phase_name: containers
lesson: 02
title: Images and containers
time: 30 min
prerequisites: [101.1.01]
versions: { docker: "29.9.3", desktop: "4.99.0", compose: "5.7.0", wsl: "3.0.5 / Ubuntu-26.04" }
verified: 2026-11-23 on Windows 11, Docker 29.9.3, Compose v5.7.0
source: source/docker/101-zero-to-hero/phase-1-containers/02-images-and-containers/
assets: []
---

# 02. Images and containers

## Why it matters
A cake recipe is not a cake. An **image** is the recipe and ingredients; a **container** is one cake made from them. You can create two containers from the same image and stop one without deleting the image.

## What you will build
An nginx web page reachable only from your computer at http://127.0.0.1:8080, and its full container lifecycle.

## Before you start
- Complete lesson 01 (it installs Docker). Docker must be running: `docker info` must show a Server section.
- Tools (installed in lesson 01): Docker Engine/CLI 29.9.3 (any newer 29.x works). Check, from any folder: `docker info --format "{{.ServerVersion}} | {{.OSType}}"` prints `29.9.3 | linux`. On Windows use PowerShell with Docker Desktop; do not install a second engine inside Ubuntu.
- Time: about 30 minutes (about 5 minutes per new idea plus setup).
- Source pack (optional): every file is shown in full here. Finished code, exercise starter and solution: `source/docker/101-zero-to-hero/phase-1-containers/02-images-and-containers/` in `packs/docker.zip` ([how to get it](../../README.md#get-the-source-optional)).
- Image downloaded in this lesson: `nginx:1.28-alpine` (version-family tags can receive patch updates).
- Windows uses PowerShell 5.1. Docker commands are identical on macOS/Linux unless noted. Use `curl.exe` on Windows
  (bare curl is a PowerShell alias); replace it with `curl` on macOS/Linux. Ubuntu Engine users: prefix every Docker command
  with `sudo`. Desktop users: do not use sudo.
- Port: **8080** on your computer must be free (the exercise uses 8081). If it is busy, see "Common mistakes".

## Steps

### Step 1. Make your working folder
A **terminal** is a window for typed commands. Windows: Start > type PowerShell > **Windows PowerShell**.
macOS: Applications > Utilities > **Terminal**. Linux: open **Terminal** from the application menu.
Do not type the prompt (`PS ...>` or `$`); type only each command, then press Enter.

Windows, from any folder:

**Commands — folder: `any folder`**
```powershell
New-Item -ItemType Directory -Force "$HOME\code101\docker\lesson02" | Out-Null
Set-Location "$HOME\code101\docker\lesson02"
```
macOS/Linux, from any folder:

**Commands — folder: `any folder`**
```bash
mkdir -p ~/code101/docker/lesson02
cd ~/code101/docker/lesson02
```

Expected result: your terminal is inside `lesson02`. The prompt usually shows the folder; check with `Get-Location`
(Windows) or `pwd` (macOS/Linux). If lost, the Set-Location/cd line above returns here. All subsequent commands run here
unless marked otherwise.

Create each file in a plain-text editor and save it in this folder under its exact filename (how, including the Notepad and TextEdit settings:
[lesson 01, Step 1](01-what-is-a-container.md#step-1-make-your-working-folder)).

### Step 2. Read an image name and save the checklist
A **registry** is an online image store, such as Docker Hub. A **tag** is the label after the colon:
`nginx:1.28-alpine` selects nginx 1.28 on Alpine Linux. Tags can receive patch updates; this tag was pulled successfully on
2026-11-23, with digest `sha256:a8b39bd9cf0f83869a2162827a0caf6137ddf759d50a171451b335cecc87d236`.
nginx is a web server: a program answering web requests. Save this complete PowerShell checklist in your lesson folder:

**File: `lifecycle.ps1`**
```powershell
docker pull nginx:1.28-alpine
docker run -d --name code101-verify-02-web -p 127.0.0.1:8080:80 nginx:1.28-alpine
docker ps --filter name=code101-verify-02-web --format "{{.Names}} | {{.State}} | {{.Ports}}"
docker exec code101-verify-02-web nginx -v
docker logs --tail 3 code101-verify-02-web
docker stop code101-verify-02-web
docker rm code101-verify-02-web
```

Do not run it all at once yet: it would stop the page before you visit it. Use the individual commands below.
On macOS/Linux the Docker lines are identical; type them directly (Ubuntu: sudo). `pull` downloads the image, `run -d`
starts a container in the background (detached), `ps` lists running containers, `exec` runs a command inside one,
`logs` reads its output, `stop` asks it to finish, and `rm` removes the stopped container.
`--format` selects fields rather than displaying a wide table; the double braces belong to Docker's formatting syntax.

### Step 3. Understand the numbered doorways
Your **host** is your computer. A **port** is a numbered network doorway.
`-p 127.0.0.1:8080:80` means: bind host address 127.0.0.1, host port 8080, forward to container port 80.
**Loopback**, 127.0.0.1, is reachable only on this computer. Your browser uses 8080; nginx listens on 80 inside its own container.
Changing 8080 to 8081 moves the host doorway; changing 80 without reconfiguring nginx breaks the route.
Omitting 127.0.0.1 can expose the server on your other network interfaces. Keep it for a beginner local lab.

## Run it
Pull (repeated pulls reuse downloaded layers):

**Commands — folder: `your lesson folder`**
```powershell
docker pull nginx:1.28-alpine
```

**Captured output (2026-11-23; IDs, timings and timestamps vary):**
```text
1.28-alpine: Pulling from library/nginx
Digest: sha256:a8b39bd9cf0f83869a2162827a0caf6137ddf759d50a171451b335cecc87d236
Status: Image is up to date for nginx:1.28-alpine
docker.io/library/nginx:1.28-alpine
```

**Commands — folder: `your lesson folder`**
```powershell
docker run -d --name code101-verify-02-web -p 127.0.0.1:8080:80 nginx:1.28-alpine
```

**Captured output (2026-11-23; IDs, timings and timestamps vary):**
```text
b6fba0c3b73900c429889f176a7b484a462e19039da7977768feb124956b2106
```

The long string is a container ID, not an error. Check status:

**Commands — folder: `your lesson folder`**
```powershell
docker ps --filter name=code101-verify-02-web --format "{{.Names}} | {{.State}} | {{.Ports}}"
```

**Captured output (2026-11-23; IDs, timings and timestamps vary):**
```text
code101-verify-02-web | running | 127.0.0.1:8080->80/tcp
```

Open your browser, enter `http://127.0.0.1:8080`, press Enter. You should see **Welcome to nginx!**.
Or probe from the terminal:

**Commands — folder: `your lesson folder`**
```powershell
curl.exe -fsS http://127.0.0.1:8080/
```

**Captured output (2026-11-23; IDs, timings and timestamps vary):**
```text
<!DOCTYPE html>
<html>
<head>
<title>Welcome to nginx!</title>
<style>
html { color-scheme: light dark; }
body { width: 35em; margin: 0 auto;
font-family: Tahoma, Verdana, Arial, sans-serif; }
</style>
</head>
<body>
<h1>Welcome to nginx!</h1>
<p>If you see this page, the nginx web server is successfully installed and
working. Further configuration is required.</p>

<p>For online documentation and support please refer to
<a href="http://nginx.org/">nginx.org</a>.<br/>
Commercial support is available at
<a href="http://nginx.com/">nginx.com</a>.</p>

<p><em>Thank you for using nginx.</em></p>
</body>
</html>
```

Read the last three log lines (**logs** are text a program writes to its output streams) and run a command inside the container:

**Commands — folder: `your lesson folder`**
```powershell
docker logs --tail 3 code101-verify-02-web
```

**Captured output (2026-11-23; IDs, timings and timestamps vary):**
```text
172.17.0.1 - - [23/Nov/2026:06:17:44 +0000] "GET / HTTP/1.1" 200 615 "-" "curl/8.22.0" "-"
```

**Commands — folder: `your lesson folder`**
```powershell
docker exec code101-verify-02-web nginx -v
```

**Captured output (2026-11-23; IDs, timings and timestamps vary):**
```text
nginx version: nginx/1.28.3
```

nginx writes its version to the error stream; this is normal for `nginx -v`, not a failing command.
Stop and remove only this container:

**Commands — folder: `your lesson folder`**
```powershell
docker stop code101-verify-02-web
docker rm code101-verify-02-web
```

**Captured output (2026-11-23; IDs, timings and timestamps vary):**
```text
code101-verify-02-web
code101-verify-02-web
```

`stop` retains the container and its logs; `rm` removes it. The downloaded image is not removed by either command.

## How it works
The registry supplies an image. The engine creates an isolated container and installs a host port forwarding rule. Your browser sends a request to the host port; nginx handles it on container port 80. exec launches a separate process inside the existing container, while logs reads saved process output.

New terms for this lesson (also in the track glossary):

- **image**: The recipe and files from which containers are made.
- **container**: One running (or stopped) instance made from an image.
- **registry**: An online image store, such as Docker Hub.
- **tag**: The label after the colon in an image name, such as `1.28-alpine`.
- **nginx**: A web server, a program that answers web requests.
- **host**: Your own computer.
- **port**: A numbered network doorway.
- **loopback**: The address 127.0.0.1, reachable only on this computer.
- **detached (`-d`)**: Running in the background so the terminal stays free.

## Try it
Stop/clean up your lesson first. Make a new folder `practice` inside your lesson folder and open a terminal in it:

**Commands — folder: `your lesson folder`**
```powershell
New-Item -ItemType Directory -Force practice | Out-Null
Set-Location practice
```

**Commands — folder: `your lesson folder`**
```bash
mkdir -p practice
cd practice
```
Expected result: you are inside `practice`, working on your own copy.
**Exercise:** run a second copy of the same nginx image that is reachable in your browser on host port 8081, with the container name `code101-verify-02-exercise`.
Follow the same lifecycle as in Run it (pull, start, list, nginx version, last 3 log lines, stop, remove), changing only what the new name and port require. Before running, explain to yourself which of the two port numbers must stay unchanged and why. Visit the page before you stop the container.
<details><summary>Solution</summary>

**File: `practice/lifecycle.ps1`**
```powershell
docker pull nginx:1.28-alpine
docker run -d --name code101-verify-02-exercise -p 127.0.0.1:8081:80 nginx:1.28-alpine
docker ps --filter name=code101-verify-02-exercise --format "{{.Names}} | {{.State}} | {{.Ports}}"
docker exec code101-verify-02-exercise nginx -v
docker logs --tail 3 code101-verify-02-exercise
docker stop code101-verify-02-exercise
docker rm code101-verify-02-exercise
```

In practice, type the first four Docker lines, then visit `http://127.0.0.1:8081` before executing the log/stop/remove lines.
macOS/Linux use these identical Docker commands directly (Ubuntu: sudo). The page says `Welcome to nginx!`, nginx reports the same
version, and stop/remove each print `code101-verify-02-exercise`. The same full page shown above was received on 8081.

Full output from the executed Windows solution checklist (stdout and stderr shown separately):

**Captured output (2026-11-23; IDs, timings and timestamps vary):**
```text
1.28-alpine: Pulling from library/nginx
Digest: sha256:a8b39bd9cf0f83869a2162827a0caf6137ddf759d50a171451b335cecc87d236
Status: Image is up to date for nginx:1.28-alpine
docker.io/library/nginx:1.28-alpine
1dba761d665eb6383e7ba2bca646f3560f0023eff93a674671e44646ab063a17
code101-verify-02-exercise | running | 127.0.0.1:8081->80/tcp
code101-verify-02-exercise
code101-verify-02-exercise
```
The program error stream (not necessarily an error):

**Captured output (2026-11-23; IDs, timings and timestamps vary):**
```text
nginx version: nginx/1.28.3
2026/11/23 06:17:37 [notice] 1#1: start worker process 43
2026/11/23 06:17:37 [notice] 1#1: start worker process 44
2026/11/23 06:17:37 [notice] 1#1: start worker process 45
```
</details>


## Check yourself
1. What changes if you run the same image twice?
   <details><summary>Answer</summary>You get independent containers with different names/IDs; the image is shared.</details>
2. Which port goes in the browser?
   <details><summary>Answer</summary>8080, the published host port.</details>
3. Does docker ps show stopped containers?
   <details><summary>Answer</summary>No; use docker ps -a.</details>
4. Does stop delete the container?
   <details><summary>Answer</summary>No. Remove it with rm afterward.</details>

## Common mistakes
Never remove an unfamiliar container to fix a conflict. The first two rows were captured on the author machine (the port conflict by starting a second container, `code101-verify-02-port`, with the same host mapping, then removing it).

| Real error text | Cause | Fix |
|---|---|---|
| `Bind for 127.0.0.1:8080 failed: port is already allocated` | Another running container owns host port 8080 | Run `docker ps`; stop only your earlier container, or change host 8080 to 8081 (leave the container port 80 unchanged). |
| `The container name "/code101-verify-02-web" is already in use` | Stopped containers retain names too | Run `docker ps -a`. Remove only your own old container, or choose a new name. |
| `check if the path is correct and if the daemon is running` (captured in lesson 01; the full line varies by system) | Docker Desktop is not running, so the docker command has no engine to talk to | Start Docker Desktop, wait for **Engine running**, then repeat the command. |
| The page does not load but `docker ps` shows the container running (no Docker error) | A program that is not Docker already uses port 8080 | Find it. Windows (PowerShell): `Get-NetTCPConnection -LocalPort 8080 -State Listen \| Select-Object LocalAddress, OwningProcess`, then `Get-Process -Id <OwningProcess>`. macOS/Linux: `lsof -i :8080` (Linux alternative: `sudo ss -ltnp 'sport = :8080'`). Close that program, or use host port 8081 in the `-p` option and in the address. |

## Best practice
Bind beginner development ports to loopback rather than all interfaces. Source: Docker port publishing https://docs.docker.com/engine/network/port-publishing/

## Next lesson
**03. Your first Dockerfile:** build an image from your files.

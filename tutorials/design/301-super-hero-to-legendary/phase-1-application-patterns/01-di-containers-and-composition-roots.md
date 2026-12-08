---
track: design
level: 301
phase: 1
phase_name: application-patterns
lesson: 01
title: Dependency injection containers and composition roots
time: "60 min for one language, 90 min if you follow both"
prerequisites: [design 101 lesson 13, design 201 (creational and structural patterns)]
versions: { python: "3.10 or newer", dotnet: "11.0 SDK", "Microsoft.Extensions.DependencyInjection": "11.0.0" }
verified: 2026-12-06 on Windows 11, Python 3.15.2, .NET SDK 11.0.100 (run by the maintainer)
source: source/design/301-super-hero-to-legendary/phase-1-application-patterns/01-di-containers-and-composition-roots/
assets: []
---

# 01. Dependency injection containers and composition roots


## What you will be able to do
By the end of this lesson you will be able to:
- place a composition root and explain why only that place may know the container
- choose between singleton, scoped and transient lifetimes and predict what each shares
- detect a captive dependency and a circular dependency at start-up instead of in production
- decide, with an ADR, whether a service needs a container at all

## Recap
1. In Design 101 lesson 13, what is the difference between the Dependency Inversion Principle, dependency injection and a DI container? <details><summary>Answer</summary>The principle is a design rule (depend on abstractions), injection is the technique (receive dependencies from outside), a container is a tool that automates the wiring.</details>
2. What was the "composition root" in that lesson? <details><summary>Answer</summary>`main`: the one place near the start of the program where concrete objects are created and connected.</details>

## Why it matters
Hand wiring (`OrderService(SmtpSender())`) is perfect for ten classes and painful for two hundred. A container removes the typing, and in return adds three production problems: lifetimes that leak state between requests, wiring errors that appear only when a rare code path runs, and a global lookup that quietly turns into a **service locator** (a hidden dependency, lesson 08). A senior engineer uses a container deliberately: one composition root, constructor injection everywhere else, and a start-up check that fails fast.

## What you will build
A "Tasks and Teams" `TaskService` that needs a repository, a clock, a mailer and a per-request context. In Python you read and run a 30-line container built from explicit factories, so nothing is magic. In C# you use the real `Microsoft.Extensions.DependencyInjection` container with the same registrations. Both programs print the same 11 lines: they prove what is shared, and prove that two classic wiring bugs are caught before the first request.

## Before you start
- **Prerequisites:** [Design 101 lesson 13, dependency inversion](../../101-zero-to-hero/phase-3-solid/13-dependency-inversion.md); Design 201 lessons [03, singleton and dependency injection](../../201-hero-to-super-hero/phase-1-creational/03-singleton-and-dependency-injection.md), [05, decorator and proxy](../../201-hero-to-super-hero/phase-2-structural/05-decorator-and-proxy.md) and [09, observer and mediator](../../201-hero-to-super-hero/phase-3-behavioral/09-observer-and-mediator.md).
- **Time:** 60 minutes for one language, 90 for both. Follow **one** language (Python or C#); read the other to compare. Every step below is marked **(Python)** or **(C#)** where it applies to one language only.
- **Folder to work in:** `code101/design301/lesson01` inside your home folder. Step 1 creates it. Phase 1 needs no server, no database, no Docker and opens no network port, so there is nothing to start or clean up; when you finish the whole phase you may delete the folder `code101/design301`.
- **What to install** (only the language you follow; this table is the one place phase 1 explains the install, lessons 02 to 05 refer back to it; the full track list is in the [track README](../../README.md#what-to-install)). After any install, close the terminal and open a new one.

| Tool | Version | Why | Install | Check (expected output) |
|---|---|---|---|---|
| Python (Python path) | 3.10 or newer | runs `main.py`; the lesson uses only the standard library | Windows (PowerShell): `winget install --id Python.PythonInstallManager -e`. macOS: installer from https://www.python.org/downloads/. Debian/Ubuntu: `sudo apt update` then `sudo apt install python3 python3-venv` | Windows: `python --version`. macOS and Linux: `python3 --version`. Prints `Python 3.10.0` or higher (for example `Python 3.15.2`) |
| .NET SDK (C# path) | 11.0.100 or a later 11.0.1xx | builds and runs the C# project (`net11.0`) | Windows: `winget install Microsoft.DotNet.SDK.11`. macOS: `.pkg` from https://dotnet.microsoft.com/en-us/download/dotnet/11.0. Linux: install script in [C# 101 lesson 01](../../../csharp/101-zero-to-hero/phase-1-foundations/01-hello-csharp.md) | `dotnet --version` prints `11.0.100` or a later `11.0.1xx` |
| NuGet package `Microsoft.Extensions.DependencyInjection` (C# path) | 11.0.0 | the real DI container used in Step 4 | nothing to install by hand: it is named in `Lesson.csproj` and `dotnet run` downloads it the first time (internet needed once) | the first `dotnet run` ends with the program output and no error |
| Visual Studio Code | any current release | edit the files; `code .` opens a folder in it | Windows: `winget install --id Microsoft.VisualStudioCode -e`. macOS: `brew install --cask visual-studio-code` or https://code.visualstudio.com/download; then in VS Code press Cmd+Shift+P and run **Shell Command: Install 'code' command in PATH**. Debian/Ubuntu: `.deb` from https://code.visualstudio.com/download, then `sudo apt install ./<file>.deb` | `code --version` prints three lines (version, commit, architecture). Any other editor that saves plain UTF-8 text works too; then skip `code .` in Step 1 |
| Draw.io Integration extension (optional) | current | opens the `.drawio` diagrams of this phase; the text under each diagram carries the whole meaning, so you can skip it | in VS Code: `code --install-extension hediet.vscode-drawio` | `code --list-extensions` lists `hediet.vscode-drawio` |

- **Source pack (optional):** every file is shown in full in this lesson, so you can follow without it. The finished code, the exercise starter and the solution are in the course repository https://github.com/Uee03/Code101 under `source/design/301-super-hero-to-legendary/phase-1-application-patterns/01-di-containers-and-composition-roots/` (on that page choose **Code, Download ZIP**).

## Steps

### Step 1. Make the lesson folders
1. Open a terminal: Windows PowerShell, or Terminal on macOS and Linux. The folder you start in does not matter.
2. Run the commands for your system. They create `lesson01` with one subfolder per language and open it in VS Code.

**PowerShell, starting folder: anywhere**
```powershell
New-Item -ItemType Directory -Path "$HOME/code101/design301/lesson01/python" -Force | Out-Null
New-Item -ItemType Directory -Path "$HOME/code101/design301/lesson01/csharp" -Force | Out-Null
Set-Location "$HOME/code101/design301/lesson01"
code .
```

**macOS/Linux terminal, starting folder: anywhere**
```bash
mkdir -p ~/code101/design301/lesson01/python ~/code101/design301/lesson01/csharp
cd ~/code101/design301/lesson01
code .
```
Expected result: VS Code opens `lesson01` with empty `python` and `csharp` folders in the Explorer on the left. If you are lost later, `cd ~/code101/design301/lesson01` brings you back.

If the terminal says `code` is not recognised (Windows) or `command not found: code` (macOS, Linux), VS Code is not on your PATH: open VS Code, choose **File > Open Folder** and select `lesson01` in your home folder under `code101/design301`; on macOS first run **Shell Command: Install 'code' command in PATH** (see the table above).

### Step 2. Decide the shape before the code
**Diagram 1: the composition root and the objects it wires.** Open [diagrams/301-01-composition-root.drawio](../../diagrams/301-01-composition-root.drawio) (VS Code extension "Draw.io Integration", id `hediet.vscode-drawio`, or drag the file onto https://app.diagrams.net).

How to read it:
- Grey boxes are wiring code: the **composition root** (the function that registers everything) hands its registrations to the **Container**.
- Arrows say who uses whom: the Container *builds* `TaskService`, and `TaskService` *needs* `TaskRepository`, `Clock`, `Mailer` and `RequestContext` (its four constructor parameters).
- Colour is the lifetime: blue = singleton (`TaskRepository`, `Clock`), green = scoped (`RequestContext`), yellow = transient (`Mailer`, `TaskService`).

Rules for the whole lesson:
1. Classes take what they need through the **constructor** and know nothing about the container.
2. Registrations live in one function near the start of the program: the **composition root**.
3. Every registration has a **lifetime**: *singleton* (one instance for the whole program), *scoped* (one per unit of work, usually one web request) or *transient* (a new one at every request for it).
4. The container is **validated at start-up**.

### Step 3. Python: the container and the classes
**(Python path only; C# readers go to Step 4.)** The container below has no reflection. Each registration is a **factory**, a small function that receives a `get` function to fetch its own dependencies. A `scope` is just a dictionary that caches the scoped instances of one unit of work.

1. In the VS Code Explorer, right-click the `python` folder and choose **New File**, type `main.py` and press Enter.
2. Paste the whole listing below into the empty `main.py` and save with Ctrl+S (macOS: Cmd+S).

**File: `~/code101/design301/lesson01/python/main.py`**
```python
from abc import ABC, abstractmethod


class Container:
    def __init__(self):
        self._factories = {}
        self._lifetimes = {}
        self._singletons = {}

    def register(self, key, factory, lifetime="transient"):
        self._factories[key] = factory
        self._lifetimes[key] = lifetime

    def resolve(self, key, scope=None, _path=()):
        if key in _path:
            chain = " -> ".join(k.__name__ for k in _path + (key,))
            raise RuntimeError(f"circular dependency: {chain}")
        if key not in self._factories:
            raise KeyError(f"not registered: {key.__name__}")
        lifetime = self._lifetimes[key]
        holder = next((p for p in _path if self._lifetimes[p] == "singleton"), None)
        if lifetime == "scoped" and holder is not None:
            raise RuntimeError(f"captive dependency: singleton {holder.__name__} would keep scoped {key.__name__} alive")
        if lifetime == "scoped" and scope is None:
            raise RuntimeError(f"{key.__name__} is scoped: resolve it inside a scope")
        cache = self._singletons if lifetime == "singleton" else scope
        if lifetime != "transient" and key in cache:
            return cache[key]
        instance = self._factories[key](lambda dep: self.resolve(dep, scope, _path + (key,)))
        if lifetime != "transient":
            cache[key] = instance
        return instance

    def validate(self):
        problems = []
        for key in self._factories:
            try:
                self.resolve(key, {})
            except (RuntimeError, KeyError) as error:
                problems.append(f"{key.__name__}: {error}")
        return problems


class Clock(ABC):
    @abstractmethod
    def today(self):
        ...


class FixedClock(Clock):
    def __init__(self, day):
        self._day = day

    def today(self):
        return self._day


class Mailer(ABC):
    @abstractmethod
    def send(self, text):
        ...


class ConsoleMailer(Mailer):
    def send(self, text):
        print(f"mail: {text}")


class TaskRepository(ABC):
    @abstractmethod
    def add(self, title):
        ...


class InMemoryTaskRepository(TaskRepository):
    def __init__(self):
        self._titles = []

    def add(self, title):
        self._titles.append(title)
        return len(self._titles)


class RequestContext:
    def __init__(self, user):
        self.user = user


class TaskService:
    def __init__(self, repo, clock, mailer, context):
        self._repo = repo
        self._clock = clock
        self._mailer = mailer
        self._context = context

    def create(self, title):
        task_id = self._repo.add(title)
        self._mailer.send(f"task {task_id} created")
        return f"{self._context.user} created task {task_id} '{title}' on {self._clock.today()}"


class ReportCache:
    def __init__(self, context):
        self.context = context


class Alpha:
    def __init__(self, beta):
        self.beta = beta


class Beta:
    def __init__(self, alpha):
        self.alpha = alpha


def build_container():
    container = Container()
    container.register(Clock, lambda get: FixedClock("2026-03-01"), "singleton")
    container.register(TaskRepository, lambda get: InMemoryTaskRepository(), "singleton")
    container.register(Mailer, lambda get: ConsoleMailer())
    container.register(RequestContext, lambda get: RequestContext("alice"), "scoped")
    container.register(
        TaskService,
        lambda get: TaskService(get(TaskRepository), get(Clock), get(Mailer), get(RequestContext)),
    )
    return container


def main():
    container = build_container()
    problems = container.validate()
    print(f"validate: {len(problems)} problem(s)")

    for number in (1, 2):
        service = container.resolve(TaskService, {})
        print(service.create(f"Write ADR {number}"))

    scope_a, scope_b = {}, {}
    print("singleton repo shared:", container.resolve(TaskRepository) is container.resolve(TaskRepository))
    print("transient mailer shared:", container.resolve(Mailer) is container.resolve(Mailer))
    print("scoped context shared in one scope:", container.resolve(RequestContext, scope_a) is container.resolve(RequestContext, scope_a))
    print("scoped context shared across scopes:", container.resolve(RequestContext, scope_a) is container.resolve(RequestContext, scope_b))

    broken = build_container()
    broken.register(ReportCache, lambda get: ReportCache(get(RequestContext)), "singleton")
    print("captive: container refused to build:", len(broken.validate()) > 0)

    loop = Container()
    loop.register(Alpha, lambda get: Alpha(get(Beta)))
    loop.register(Beta, lambda get: Beta(get(Alpha)))
    print("cycle: container refused to build:", len(loop.validate()) > 0)


main()
```
Expected result: `main.py` is saved (no dot on its editor tab) and is the only file in `python`.

### Step 4. C#: the same program with the real container
**(C# path only.)** Create two files in the `csharp` folder the same way as in Step 3 (right-click `csharp`, **New File**, type the name, paste, save): first `Lesson.csproj`, then `Program.cs`.

**File: `~/code101/design301/lesson01/csharp/Lesson.csproj`**
```xml
<Project Sdk="Microsoft.NET.Sdk">

  <PropertyGroup>
    <OutputType>Exe</OutputType>
    <TargetFramework>net11.0</TargetFramework>
    <ImplicitUsings>enable</ImplicitUsings>
    <Nullable>enable</Nullable>
  </PropertyGroup>

  <ItemGroup>
    <PackageReference Include="Microsoft.Extensions.DependencyInjection" Version="11.0.0" />
  </ItemGroup>

</Project>
```
Line by line: `OutputType Exe` makes a console program; `TargetFramework net11.0` selects .NET 11; `ImplicitUsings` adds the common `using` lines (`System`, `System.Collections.Generic`, ...) so `List<T>` and `Console` need no import; `Nullable enable` turns on null warnings; the `PackageReference` downloads the container from NuGet at the pinned version. No lock file is shipped: `dotnet restore` (run by `dotnet run`) creates `obj/project.assets.json`.

**File: `~/code101/design301/lesson01/csharp/Program.cs`**
```csharp
using Microsoft.Extensions.DependencyInjection;

var services = new ServiceCollection();
services.AddSingleton<IClock>(new FixedClock("2026-03-01"));
services.AddSingleton<ITaskRepository, InMemoryTaskRepository>();
services.AddTransient<IMailer, ConsoleMailer>();
services.AddScoped(_ => new RequestContext("alice"));
services.AddTransient<TaskService>();

var options = new ServiceProviderOptions { ValidateScopes = true, ValidateOnBuild = true };
using var provider = services.BuildServiceProvider(options);
Console.WriteLine("validate: 0 problem(s)");

for (var number = 1; number <= 2; number++)
{
    using var scope = provider.CreateScope();
    var service = scope.ServiceProvider.GetRequiredService<TaskService>();
    Console.WriteLine(service.Create($"Write ADR {number}"));
}

using var scopeA = provider.CreateScope();
using var scopeB = provider.CreateScope();
var repoShared = ReferenceEquals(provider.GetRequiredService<ITaskRepository>(), provider.GetRequiredService<ITaskRepository>());
var mailerShared = ReferenceEquals(provider.GetRequiredService<IMailer>(), provider.GetRequiredService<IMailer>());
var inOneScope = ReferenceEquals(scopeA.ServiceProvider.GetRequiredService<RequestContext>(), scopeA.ServiceProvider.GetRequiredService<RequestContext>());
var acrossScopes = ReferenceEquals(scopeA.ServiceProvider.GetRequiredService<RequestContext>(), scopeB.ServiceProvider.GetRequiredService<RequestContext>());
Console.WriteLine($"singleton repo shared: {repoShared}");
Console.WriteLine($"transient mailer shared: {mailerShared}");
Console.WriteLine($"scoped context shared in one scope: {inOneScope}");
Console.WriteLine($"scoped context shared across scopes: {acrossScopes}");

var broken = new ServiceCollection();
broken.AddScoped(_ => new RequestContext("alice"));
broken.AddSingleton<ReportCache>();
Console.WriteLine($"captive: container refused to build: {Refuses(broken)}");

var loop = new ServiceCollection();
loop.AddTransient<Alpha>();
loop.AddTransient<Beta>();
Console.WriteLine($"cycle: container refused to build: {Refuses(loop)}");

static bool Refuses(IServiceCollection collection)
{
    try
    {
        collection.BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true, ValidateOnBuild = true });
        return false;
    }
    catch (AggregateException)
    {
        return true;
    }
}

public interface IClock
{
    string Today();
}

public sealed class FixedClock(string day) : IClock
{
    public string Today() => day;
}

public interface IMailer
{
    void Send(string text);
}

public sealed class ConsoleMailer : IMailer
{
    public void Send(string text) => Console.WriteLine($"mail: {text}");
}

public interface ITaskRepository
{
    int Add(string title);
}

public sealed class InMemoryTaskRepository : ITaskRepository
{
    private readonly List<string> _titles = new();

    public int Add(string title)
    {
        _titles.Add(title);
        return _titles.Count;
    }
}

public sealed record RequestContext(string User);

public sealed class TaskService(ITaskRepository repo, IClock clock, IMailer mailer, RequestContext context)
{
    public string Create(string title)
    {
        var taskId = repo.Add(title);
        mailer.Send($"task {taskId} created");
        return $"{context.User} created task {taskId} '{title}' on {clock.Today()}";
    }
}

public sealed class ReportCache(RequestContext context)
{
    public RequestContext Context => context;
}

public sealed class Alpha(Beta beta)
{
    public Beta Beta => beta;
}

public sealed class Beta(Alpha alpha)
{
    public Alpha Alpha => alpha;
}
```
Expected result: both files are saved in `csharp`; the Explorer shows `Lesson.csproj` and `Program.cs`. Two C# notes. Top-level statements come first and the types come after them in the same file; that is allowed. The container finds each constructor by reflection and fills the parameters from its registrations, which is why `TaskService` needs no factory lambda here.

## Run it
Predict first: after the line `validate: 0 problem(s)`, how many `mail:` lines are printed and why is there no `mail:` line for the checks at the bottom? <details><summary>Answer</summary>Two, one per `create` call. The identity checks only resolve objects and never call `create`.</details>

**(Python) PowerShell, folder: `~/code101/design301/lesson01/python`**
```powershell
Set-Location "$HOME/code101/design301/lesson01/python"
python main.py
```
**(Python) macOS/Linux terminal, folder: `~/code101/design301/lesson01/python`**
```bash
cd ~/code101/design301/lesson01/python
python3 main.py
```
**(C#) PowerShell, folder: `~/code101/design301/lesson01/csharp`**
```powershell
Set-Location "$HOME/code101/design301/lesson01/csharp"
dotnet run --project . --nologo
```
**(C#) macOS/Linux terminal, folder: `~/code101/design301/lesson01/csharp`**
```bash
cd ~/code101/design301/lesson01/csharp
dotnet run --project . --nologo
```
Expected output (typical; identical for Python and C#):
```text
validate: 0 problem(s)
mail: task 1 created
alice created task 1 'Write ADR 1' on 2026-03-01
mail: task 2 created
alice created task 2 'Write ADR 2' on 2026-03-01
singleton repo shared: True
transient mailer shared: False
scoped context shared in one scope: True
scoped context shared across scopes: False
captive: container refused to build: True
cycle: container refused to build: True
```
The first `dotnet run` also downloads the package; its progress text is not part of the program output.

## How it works
**Lifetimes decide what is shared.** The singleton repository is created once, so task ids keep counting (1, 2) across both "requests". The scoped `RequestContext` is created once per scope, so everything inside one request sees the same user. The transient mailer is a new object at every request for it.

**Validation moves bugs to start-up.** `validate()` (Python) and `ValidateOnBuild` plus `ValidateScopes` (C#) resolve or inspect every registration before the first request. Two bugs are caught:
- **Captive dependency**: a singleton that holds a scoped service keeps the first request's context for the life of the program. Every later request would then see the first user's data, a security and correctness bug that no compiler finds.
- **Circular dependency**: `Alpha` needs `Beta` needs `Alpha`. Without validation this fails only when someone first resolves it.

```mermaid
flowchart TD
  A[Singleton ReportCache] -->|holds| B[Scoped RequestContext]
  B -.->|should die with the request| X[Request 1 ends]
  A -->|still alive in request 2| Y[Stale user data]
```

**Misconception:** "a container means I do not have to think about wiring." The wiring is still your design; the container only types it for you.

### Trade-offs: hand wiring or container?
| Question | Hand wiring in `main` | Container |
|---|---|---|
| Errors | Compiler finds a missing argument | Often found at start-up, sometimes only at first resolve |
| Readability | Explicit; you can follow the graph by eye | Registrations plus reflection; the graph is implicit |
| Lifetimes | You decide by where you create the object | Must be modelled and validated |
| Cost | Grows linearly with classes | Constant typing, but learning and debugging cost |
| Web frameworks | Possible | Built in (ASP.NET Core ships one), so you pay nothing to use it |

### Failure modes to keep in mind
- **Service locator creep**: someone injects `IServiceProvider` into a service "just this once". The dependencies are now invisible. Allowed places for `provider`: the composition root and framework factories only.
- **Captive dependency** (above) and **scoped service resolved from the root provider**. `ValidateScopes` turns the second one into an immediate exception.
- **Constructor over-injection**: a class with seven parameters is not a container problem, it is a Single Responsibility smell (lesson 06).
- **Hidden start-up cost**: a singleton factory that opens a network connection delays or breaks start-up. Keep factories cheap; measure start-up time before and after adding registrations.
- **Disposal**: the container disposes the `IDisposable` objects it created, at scope or provider end. Objects you create yourself and register as instances are your job to dispose.

### ADR-0001 (decision record for this service)
- **Context:** Tasks and Teams API, about 40 classes, ASP.NET Core in production, Python worker scripts of about 10 classes.
- **Decision:** C# uses the built-in container with `ValidateScopes` and `ValidateOnBuild` on. The Python worker wires by hand in `main`.
- **Consequences:** C# gets lifetimes and framework integration; Python stays free of a dependency. Adopt a Python container only if the hand-written composition root passes about two screens and tests start to need many overrides (measure: lines in the root, number of test overrides).

### When not to use a container
Small programs, scripts, serverless handlers with two dependencies, libraries (a library must not force a container on its callers), and code where start-up time or trimming/AOT compilation matters more than convenience (reflection-based containers can need extra care there).

## Try it
**Rung 1, guided.** Build the composition root by hand: no container is needed to learn the rule.
1. Create the folders. **PowerShell:** `New-Item -ItemType Directory -Path "$HOME/code101/design301/try01/python","$HOME/code101/design301/try01/csharp" -Force | Out-Null`. **macOS/Linux:** `mkdir -p ~/code101/design301/try01/python ~/code101/design301/try01/csharp`. (The starter is also in the source pack under `exercise/starter/`; typing it from this page gives the same files.)
2. Save the starter file of your language (below) at the path shown. C# readers also save the `Lesson.csproj` shown below next to `Program.cs`.
3. Run it with the commands of "Run it", with the folder changed to `try01/python` or `try01/csharp`. Before your fix it stops with `NotImplementedError` (Python) or `System.NotImplementedException: The method or operation is not implemented.` (C#): that is the TODO you must replace.
4. Do TODO 1 and TODO 2, save, run again and compare with the expected output at the end of this rung.

**File: `~/code101/design301/try01/python/main.py`**
```python
class Clock:
    def __init__(self, day):
        self.day = day

    def today(self):
        return self.day


class ReceiptPrinter:
    def __init__(self, clock):
        self.clock = clock

    def render(self, text):
        return f"{self.clock.today()}: {text}"


class Checkout:
    def __init__(self, printer):
        self.printer = printer

    def pay(self, amount):
        return self.printer.render(f"paid {amount}")


def compose(day):
    # TODO 1: create one Clock for the given day and one ReceiptPrinter that uses it.
    #         Return a Checkout that uses the printer. This function is the composition root.
    raise NotImplementedError


print(compose("2026-03-01").pay(5))
# TODO 2: print a second line that uses compose with the day "2000-01-01".
```

**File: `~/code101/design301/try01/csharp/Lesson.csproj`** (the Step 4 file without the `PackageReference` block)
```xml
<Project Sdk="Microsoft.NET.Sdk">

  <PropertyGroup>
    <OutputType>Exe</OutputType>
    <TargetFramework>net11.0</TargetFramework>
    <ImplicitUsings>enable</ImplicitUsings>
    <Nullable>enable</Nullable>
  </PropertyGroup>

</Project>
```

**File: `~/code101/design301/try01/csharp/Program.cs`**
```csharp
Console.WriteLine(Compose("2026-03-01").Pay(5));
// TODO 2: print a second line that uses Compose with the day "2000-01-01".

static Checkout Compose(string day)
{
    // TODO 1: create one Clock for the given day and one ReceiptPrinter that uses it.
    //         Return a Checkout that uses the printer. This method is the composition root.
    throw new NotImplementedException();
}

class Clock(string day)
{
    public string Today() => day;
}

class ReceiptPrinter(Clock clock)
{
    public string Render(string text) => $"{clock.Today()}: {text}";
}

class Checkout(ReceiptPrinter printer)
{
    public string Pay(int amount) => printer.Render($"paid {amount}");
}
```
Expected output after your fix:
```text
2026-03-01: paid 5
2000-01-01: paid 5
```

**Rung 2, change.** Make the clock a shared single instance, then prove it. Steps: (1) change `compose` so it receives a `Clock` object instead of a day string (`compose(clock)` / `Compose(Clock clock)`) and uses it instead of creating one; (2) in the main part create `shared = Clock("2026-03-01")` (C#: `new Clock("2026-03-01")`), call `compose` twice with it and print both `pay(5)` results; (3) print the proof. Python: `first.printer.clock is second.printer.clock`. C#: add `public Clock Clock => clock;` to `ReceiptPrinter` and `public ReceiptPrinter Printer => printer;` to `Checkout`, then print `ReferenceEquals(first.Printer.Clock, second.Printer.Clock)`. Expected: the proof prints `True`. Which of the three lifetimes did you just model by hand?

**Rung 3, stretch (no single answer).** Write a five-line ADR for a nightly report job with three dependencies: container yes or no, and which numbers (lines of wiring, tests that override things) would make you change your mind?

<details><summary>Solution</summary>

**Solution for `~/code101/design301/try01/python/main.py`** (the whole file; rungs 2 and 3 are not part of it)
```python
class Clock:
    def __init__(self, day):
        self.day = day

    def today(self):
        return self.day


class ReceiptPrinter:
    def __init__(self, clock):
        self.clock = clock

    def render(self, text):
        return f"{self.clock.today()}: {text}"


class Checkout:
    def __init__(self, printer):
        self.printer = printer

    def pay(self, amount):
        return self.printer.render(f"paid {amount}")


def compose(day):
    clock = Clock(day)
    printer = ReceiptPrinter(clock)
    return Checkout(printer)


print(compose("2026-03-01").pay(5))
print(compose("2000-01-01").pay(5))
```

**Solution for `~/code101/design301/try01/csharp/Program.cs`** (the whole file)
```csharp
Console.WriteLine(Compose("2026-03-01").Pay(5));
Console.WriteLine(Compose("2000-01-01").Pay(5));

static Checkout Compose(string day)
{
    var clock = new Clock(day);
    var printer = new ReceiptPrinter(clock);
    return new Checkout(printer);
}

class Clock(string day)
{
    public string Today() => day;
}

class ReceiptPrinter(Clock clock)
{
    public string Render(string text) => $"{clock.Today()}: {text}";
}

class Checkout(ReceiptPrinter printer)
{
    public string Pay(int amount) => printer.Render($"paid {amount}");
}
```
Rung 2 answer: passing one `Clock` object to several `compose` calls is a hand-made **singleton** lifetime. Rung 3 depends on your numbers; a typical answer is "no container: three dependencies, wiring fits in five lines".
</details>

## Check yourself
1. A singleton `ReportCache` takes a scoped `RequestContext` in its constructor. What goes wrong at run time, and which setting catches it at start-up? <details><summary>Answer</summary>The singleton keeps the first request's context for ever, so later requests see stale user data. `ValidateScopes` (C#) or the Python `validate()` rejects the registration.</details>
2. Why does the second request in the output print task id 2 and not 1? <details><summary>Answer</summary>The repository is a singleton shared by both requests.</details>
3. A teammate injects `IServiceProvider` into `TaskService` to fetch the mailer on demand. Give two costs. <details><summary>Answer</summary>The dependency is hidden from the constructor (harder to read and test) and a missing registration fails at run time on that code path instead of at start-up.</details>
4. When would you choose hand wiring in a new project? <details><summary>Answer</summary>Small graphs, scripts, libraries, or when a container's reflection cost or trimming limits matter more than saved typing.</details>

## Common mistakes
| Symptom or error text | Cause | Fix |
|---|---|---|
| `python` is not recognised, or Windows opens the Microsoft Store (typical Windows messages) | Python is not installed, the terminal is older than the install, or the Store alias answers first | Install with the command in "Before you start", open a **new** terminal and run `python --version`; if the Store still opens, follow [Python 101 lesson 01](../../../python/101-zero-to-hero/phase-1-foundations/01-hello-python.md) to turn the alias off. On macOS and Linux use `python3` |
| `dotnet` is not recognised (Windows) or `command not found: dotnet` (typical messages) | The SDK is not installed or the terminal is older than the install | Install the SDK from the table, open a **new** terminal and run `dotnet --version` |
| `The current .NET SDK does not support targeting .NET 11.0` (typical message) | An older SDK is installed | `dotnet --version` must print 11.0.100 or later; install the 11 SDK |
| `Unable to resolve service for type 'ITaskRepository' while attempting to activate 'TaskService'` (typical .NET message) | A constructor parameter has no registration | Add `AddSingleton<ITaskRepository, ...>` in the composition root |
| `Cannot consume scoped service 'RequestContext' from singleton 'ReportCache'` (typical .NET message, thrown inside the `AggregateException`) | Singleton depends on a scoped service | Make the consumer scoped, or inject a factory that is called per request |
| `KeyError: 'not registered: Mailer'` (Python, derived from the code) | `resolve` of a key you did not register | Register it in `build_container` |
| `dotnet run` says it cannot restore the package | No internet access or a typo in the package name | Check the name and version in `Lesson.csproj` and your network |
| Identity checks print `True` for the transient mailer | You registered it as singleton | Check the third argument of `register` / the `AddTransient` call |

## Best practice
Register everything in one composition root, resolve from the container only there, and turn on scope and build validation so wiring errors fail at start-up. Source: Dependency injection guidelines, Microsoft Learn https://learn.microsoft.com/dotnet/core/extensions/dependency-injection/guidelines ; background: Inversion of Control Containers and the Dependency Injection pattern, Martin Fowler https://martinfowler.com/articles/injection.html

## Going further
- Microsoft Learn, Dependency injection overview: https://learn.microsoft.com/dotnet/core/extensions/dependency-injection
- Capstone use: the ASP.NET backend chapters of `capstones/platform` register their repositories and services this way.

## Summary
- You separated the composition root from the rest of the code and kept the container out of the classes.
- You predicted what singleton, scoped and transient lifetimes share and checked it in the output.
- You caught a captive dependency and a circular dependency at start-up.
- You wrote an ADR that says when a container is worth its cost.

## Next lesson
02. Repository and Unit of Work (and when an ORM already is one): hide the storage behind one small interface, keep changes in one transaction, and learn why EF Core's `DbContext` already does both jobs.

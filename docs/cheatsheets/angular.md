# Angular cheat sheet

> **Written for:** Angular and CLI 22.3.0, TypeScript 6.0.3 (Angular 22 accepts `>=6.0.0 <6.1.0`), RxJS 7.8.2, Node 26.13.1, npm 11.20.0. Angular 22 makes `OnPush` the default. 201 extras: `ng-openapi-gen` 1.1.0, `angular-oauth2-oidc` 22.0.2, `@angular/localize` 22.3.0. Official docs: [angular.dev](https://angular.dev/), [Signals](https://angular.dev/guide/signals), [HTTP](https://angular.dev/guide/http), [Routing](https://angular.dev/guide/routing), [Style guide](https://angular.dev/style-guide).

## CLI (never installed globally)

| I want to | Command |
|-----------|---------|
| New app | `npx --yes -p @angular/cli@22.3.0 ng new tasks-first --routing --style=css --ssr=false --skip-git --skip-tests --ai-config=none --package-manager=npm --defaults` |
| Install packages | `npm install --no-audit --no-fund` |
| Dev server / production build | `npm start` / `npm run build` |
| Generate a piece (local CLI) | `npx ng generate component task-card` |
| Upgrade | `npx ng update @angular/core @angular/cli` |

## Standalone component, signals, control flow

```ts
@Component({
  selector: 'app-task-row',
  template: `
    @if (task().done) { <s>{{ task().title }}</s> } @else { {{ task().title }} }
    <button (click)="toggled.emit(task().id)">Toggle</button>`,
})
export class TaskRow {
  readonly task = input.required<Task>();      // parent must pass it; read as task()
  readonly position = input(1);                // optional, default 1
  readonly toggled = output<number>();         // event to the parent
}
```

```ts
tasks = signal<Task[]>([]);                                   // writable
remaining = computed(() => this.tasks().filter(t => !t.done).length);   // derived, cached
this.tasks.update(list => [...list, newTask]);                // immutable update
```

```html
@for (task of visibleTasks(); track task.id; let i = $index) { <app-task-row [task]="task" /> }
@empty { <p>No tasks.</p> }
@switch (status()) { @case ('todo') { ... } @default { ... } }
@defer (on viewport) { <app-chart /> } @placeholder { <p>Chart</p> }
```

| Syntax | Meaning |
|--------|---------|
| `{{ x() }}` / `[prop]="x()"` / `(event)="f()"` | Interpolate / bind property / handle event |
| `[(ngModel)]` or `model()` | Two-way binding |
| `track task.id` | **Required** in `@for`; use a stable id, not the index |
| `linkedSignal`, `toSignal`, `toObservable`, `effect` | Writable derived value / observable to signal / signal to observable / side effect |

## Services, HTTP, routing, forms

```ts
export const appConfig: ApplicationConfig = {
  providers: [
    provideRouter(routes, withComponentInputBinding()),
    provideHttpClient(withInterceptors([authInterceptor])),
  ],
};

@Injectable({ providedIn: 'root' })
export class TaskApi {
  private readonly http = inject(HttpClient);        // inject() instead of constructor parameters
  list() { return this.http.get<Task[]>('/v1/tasks'); }
}
```

Routes: `{ path: 'tasks/:id', component: TaskPage, canActivate: [authGuard] }`; lazy: `loadComponent: () => import('./task-page').then(m => m.TaskPage)`. Reactive forms: `FormBuilder`, `Validators.required`; show server `problem+json` errors with `setErrors`. Keep tokens in memory, not `localStorage`.

## Common mistakes

> - **`@for` without `track`**: the compiler refuses; track by a unique id.
> - **Reading an input as a value**: `task` is a signal; write `task()` in code and templates.
> - **Mutating a signal's array in place**: use `update` with a new array so dependents recompute.
> - **Installing the CLI globally**: use `npx ... @angular/cli@22.3.0` and the project's local CLI so versions match.
> - **Subscribing in a component and never unsubscribing**: prefer `toSignal`, the `async` pipe or `takeUntilDestroyed()`.

**Learn it:** [Install Node and first app](../../tutorials/angular/101-zero-to-hero/phase-1-first-app/01-install-node-and-first-app.md), [Control flow and signals](../../tutorials/angular/101-zero-to-hero/phase-1-first-app/04-control-flow-and-signals-basics.md), [Inputs and outputs](../../tutorials/angular/101-zero-to-hero/phase-2-building/05-component-inputs-and-outputs.md), [Routing](../../tutorials/angular/101-zero-to-hero/phase-2-building/07-routing.md), [HttpClient](../../tutorials/angular/101-zero-to-hero/phase-3-data-and-polish/09-httpclient-and-calling-an-api.md), [Signals in depth](../../tutorials/angular/201-hero-to-super-hero/phase-1-signals-and-state/01-signals-in-depth.md), [Interceptors and problem+json](../../tutorials/angular/201-hero-to-super-hero/phase-2-http-and-auth/04-http-interceptors-and-problem-json.md), [OIDC login](../../tutorials/angular/201-hero-to-super-hero/phase-2-http-and-auth/06-oidc-login-pkce-and-route-guards.md). Terms: [Angular glossary](../../tutorials/angular/GLOSSARY.md). Full track guide: [Angular README](../../tutorials/angular/README.md).

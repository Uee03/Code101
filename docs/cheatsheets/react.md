# React cheat sheet

> **Written for:** React 19.3.1, Vite 8.3.8 with `@vitejs/plugin-react` 6.3.0, TypeScript 5.9.3, react-router 8.5.2 (data router), `@tanstack/react-query` 5.108.3, Node 26.13.1, npm 11.20.0. Official docs: [react.dev](https://react.dev/), [Vite](https://vite.dev/guide/), [React Router](https://reactrouter.com/), [TanStack Query](https://tanstack.com/query/latest).

## Commands

| I want to | Command |
|-----------|---------|
| Scratch Vite app (lesson 01) | `npm create vite@latest scratch -- --template react-ts` |
| Install packages | `npm install` (creates `node_modules` and `package-lock.json`) |
| Dev server / production build / preview | `npm run dev` / `npm run build` (`tsc -b`, then `vite build`) / `npm run preview` |
| Lint | `npm run lint` |

## Component, props, state

```tsx
type Props = { task: Task; onToggle: (id: number) => void };

export function TaskRow({ task, onToggle }: Props) {
  return (
    <li>
      <label>
        <input type="checkbox" checked={task.done} onChange={() => onToggle(task.id)} />
        {task.title}
      </label>
    </li>
  );
}

const [tasks, setTasks] = useState<Task[]>([]);
setTasks(prev => [...prev, newTask]);                   // new array, never push into state
{tasks.map(t => <TaskRow key={t.id} task={t} onToggle={toggle} />)}   // stable key
```

## Hooks

| Hook | Use it for | Rule |
|------|-----------|------|
| `useState` | Local value that changes the screen | Update with a new value, or `prev => next` |
| `useEffect` | Sync with something outside React (fetch, timer) | List every value used in the dependency array; return a cleanup |
| `useRef` | A value that does not re-render, or a DOM node | Read `.current` in events/effects |
| `useMemo` / `useCallback` | Cache an expensive value / a function identity | Only after measuring |
| `useContext` | Read shared data without prop drilling | Keep context values small and stable |
| `useReducer` | Many related updates in one place | Reducer must be pure |
| `useId` | Unique ids for label/input pairs | Do not use for list keys |
| `useDeferredValue`, `useTransition`, `startTransition` | Keep input responsive during slow renders | |
| `use`, `useActionState` | Read a promise/context, form action state (React 19) | |

Hooks run at the top level of a component or a custom hook (`useThing`), never in loops or conditions.

## Router and server data

```tsx
import { createBrowserRouter, Link, useParams } from 'react-router';
import { RouterProvider } from 'react-router/dom';

const router = createBrowserRouter([{ path: '/', element: <Layout />, children: [
  { index: true, element: <TaskList /> }, { path: 'tasks/:id', element: <TaskPage /> } ] }]);
// <RouterProvider router={router} />   ... const { id } = useParams();

const tasks = useQuery({ queryKey: ['tasks'], queryFn: listTasks });          // cached by key
const add = useMutation({ mutationFn: createTask,
  onSuccess: () => queryClient.invalidateQueries({ queryKey: ['tasks'] }) });  // refetch after change
```

Show `problem+json` errors with an error boundary or the query's `error`; keep access tokens in memory.

## Common mistakes

> - **`'vite' is not recognized`** after deleting `node_modules`: run `npm install` again.
> - **Mutating state** (`tasks.push(x)`): React sees the same array and skips the update; create a new array.
> - **Missing or index `key`** in lists: use a stable id.
> - **Effect that runs forever**: a missing or unstable dependency array; fix the dependencies instead of silencing the lint rule.
> - **Hand-written `fetch` in `useEffect` for server data** (201): use TanStack Query for caching, loading and error states.

**Learn it:** [Install Node and run a Vite app](../../tutorials/react/101-zero-to-hero/phase-1-first-app/01-install-node-and-run-a-vite-app.md), [Props and lists](../../tutorials/react/101-zero-to-hero/phase-1-first-app/03-props-and-lists.md), [State and events](../../tutorials/react/101-zero-to-hero/phase-1-first-app/04-state-and-events.md), [Effects and fetching](../../tutorials/react/101-zero-to-hero/phase-2-building/06-effects-and-fetching-data.md), [Routing](../../tutorials/react/101-zero-to-hero/phase-2-building/07-routing-with-react-router.md), [Hooks in depth](../../tutorials/react/201-hero-to-super-hero/phase-1-hooks-and-state/01-hooks-in-depth.md), [TanStack Query](../../tutorials/react/201-hero-to-super-hero/phase-1-hooks-and-state/02-tanstack-query.md), [OIDC login and protected routes](../../tutorials/react/201-hero-to-super-hero/phase-2-http-and-auth/06-oidc-login-and-protected-routes.md). Terms: [React glossary](../../tutorials/react/GLOSSARY.md). Track guide: [React README](../../tutorials/react/README.md).

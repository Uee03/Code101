import { RenderMode, ServerRoute } from '@angular/ssr';

// TODO: choose a render mode per route instead of Client everywhere.
// '' is the same for every visitor: prerender it at build time.
// 'tasks' and 'tasks/:id' show fresh data on every request: render them on the server.
// 'settings' reads localStorage and is personal: render it in the browser.
// '**' (everything else) is redirected to '' by the router: let the server answer with the redirect.
export const serverRoutes: ServerRoute[] = [
  { path: '', renderMode: RenderMode.Client },
  { path: 'tasks', renderMode: RenderMode.Client },
  { path: 'tasks/:id', renderMode: RenderMode.Client },
  { path: 'settings', renderMode: RenderMode.Client },
  { path: '**', renderMode: RenderMode.Client }
];

import { RenderMode, ServerRoute } from '@angular/ssr';

// One decision per route: who renders it, and when.
export const serverRoutes: ServerRoute[] = [
  { path: '', renderMode: RenderMode.Prerender },
  { path: 'tasks', renderMode: RenderMode.Server },
  { path: 'tasks/:id', renderMode: RenderMode.Server },
  { path: 'settings', renderMode: RenderMode.Client },
  { path: '**', renderMode: RenderMode.Server }
];

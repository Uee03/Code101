import { Type } from '@angular/core';
import { Routes } from '@angular/router';
import { NativeFederationResult } from '@angular-architects/native-federation';
import { Home } from './home';
import { RemoteUnavailable } from './remote-unavailable';

// The contract with the remote: the name in its federation.config.mjs, the key under "exposes", and the class it exports.
interface TasksPageModule {
  readonly TasksPage: Type<unknown>;
}

export const routes = ({ loadRemoteModule }: NativeFederationResult): Routes => [
  { path: '', title: 'Home', component: Home },
  {
    path: 'tasks',
    title: 'Tasks',
    // TODO: stop the remote's failure from breaking the whole navigation. Add a .catch() after .then(...)
    // that returns RemoteUnavailable (already imported) so the shell shows its own page instead.
    loadComponent: () =>
      loadRemoteModule<TasksPageModule>('mfe-tasks', './TasksPage').then((module) => module.TasksPage)
  },
  { path: '**', redirectTo: '' }
];

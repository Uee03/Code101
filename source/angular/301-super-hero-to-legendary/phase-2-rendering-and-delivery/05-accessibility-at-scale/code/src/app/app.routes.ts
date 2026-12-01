import { Routes } from '@angular/router';

export const routes: Routes = [
  {
    path: '',
    title: 'Tasks',
    loadComponent: () => import('./pages/tasks').then((m) => m.Tasks)
  },
  {
    path: 'about',
    title: 'About',
    loadComponent: () => import('./pages/about').then((m) => m.About)
  }
];

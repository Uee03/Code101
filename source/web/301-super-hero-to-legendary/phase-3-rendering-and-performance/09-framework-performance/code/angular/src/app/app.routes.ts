import { Routes } from '@angular/router';

export const routes: Routes = [
  {
    path: '',
    title: 'Dashboard',
    loadComponent: () => import('./dashboard/dashboard').then((m) => m.Dashboard)
  },
  {
    path: 'zoneless',
    title: 'Zoneless check',
    loadComponent: () => import('./zoneless/zoneless-demo').then((m) => m.ZonelessDemo)
  }
];

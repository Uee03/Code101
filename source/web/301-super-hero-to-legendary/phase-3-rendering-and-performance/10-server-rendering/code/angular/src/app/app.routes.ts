import { Routes } from '@angular/router';
import { taskResolver, tasksResolver } from './tasks/task.resolvers';

export const routes: Routes = [
  {
    path: '',
    title: 'Home',
    loadComponent: () => import('./home/home').then((m) => m.Home)
  },
  {
    path: 'tasks',
    title: 'Tasks',
    resolve: { tasks: tasksResolver },
    loadComponent: () => import('./tasks/tasks-page').then((m) => m.TasksPage)
  },
  {
    path: 'tasks/:id',
    title: 'Task',
    resolve: { task: taskResolver },
    loadComponent: () => import('./tasks/task-detail').then((m) => m.TaskDetail)
  },
  {
    path: 'settings',
    title: 'Settings',
    loadComponent: () => import('./settings/settings').then((m) => m.Settings)
  },
  { path: '**', redirectTo: '' }
];

import { inject } from '@angular/core';
import { Routes } from '@angular/router';
import { TasksApi } from '@tasks/data-access';
import { Task } from '@tasks/domain';

const teamTasks = (): Promise<readonly Task[]> => inject(TasksApi).list();

export const routes: Routes = [
  { path: '', pathMatch: 'full', redirectTo: 'board' },
  {
    path: 'board',
    title: 'Board',
    loadComponent: () => import('@tasks/feature-board').then((m) => m.Board)
  },
  {
    path: 'teams',
    title: 'Teams',
    resolve: { tasks: teamTasks },
    loadComponent: () => import('@teams/feature-list').then((m) => m.TeamList)
  }
];

import { HttpClient } from '@angular/common/http';
import { inject } from '@angular/core';
import { RedirectCommand, ResolveFn, Router } from '@angular/router';
import { catchError, of } from 'rxjs';
import { Task } from './task';

export const tasksResolver: ResolveFn<Task[]> = () => inject(HttpClient).get<Task[]>('/api/tasks');

export const taskResolver: ResolveFn<Task | RedirectCommand> = (route) => {
  const router = inject(Router);
  const id = encodeURIComponent(route.paramMap.get('id') ?? '');
  return inject(HttpClient)
    .get<Task>(`/api/tasks/${id}`)
    .pipe(catchError(() => of(new RedirectCommand(router.parseUrl('/tasks')))));
};

'use client';

import { useActionState } from 'react';
import { addTask, type AddTaskState } from '../actions';

const initialState: AddTaskState = { message: '', ok: true };

export function AddTaskForm() {
  const [state, action, pending] = useActionState(addTask, initialState);

  return (
    <form action={action}>
      <label htmlFor="title">New task</label>{' '}
      <input id="title" name="title" maxLength={80} required />{' '}
      <button type="submit" disabled={pending}>
        {pending ? 'Adding...' : 'Add task'}
      </button>
      <p role="status">{state.message}</p>
    </form>
  );
}

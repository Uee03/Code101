import './style.css';
import type { RealtimeChannel } from '@supabase/supabase-js';
import { supabase } from './supabase';
import { addTask, listTasks, setDone } from './tasks';
import type { Task } from './tasks';

let channel: RealtimeChannel | null = null;
let currentUserId: string | null | undefined;

function byId<T extends HTMLElement>(id: string): T {
  const node = document.getElementById(id);
  if (!node) {
    throw new Error(`Missing element #${id}`);
  }
  return node as T;
}

function showMessage(text: string): void {
  byId('message').textContent = text;
}

function errorText(error: unknown): string {
  return error instanceof Error ? error.message : 'Something went wrong.';
}

function stopRealtime(): void {
  if (channel) {
    void supabase.removeChannel(channel);
    channel = null;
  }
}

function startRealtime(onChange: () => void): void {
  stopRealtime();
  channel = supabase
    .channel('tasks-changes')
    .on('postgres_changes', { event: '*', schema: 'public', table: 'tasks' }, onChange)
    .subscribe();
}

function renderTasks(list: HTMLUListElement, tasks: Task[]): void {
  list.replaceChildren();
  if (tasks.length === 0) {
    const empty = document.createElement('li');
    empty.textContent = 'No tasks yet. Add your first one above.';
    list.append(empty);
    return;
  }
  for (const task of tasks) {
    const item = document.createElement('li');
    const checkbox = document.createElement('input');
    checkbox.type = 'checkbox';
    checkbox.id = `task-${task.id}`;
    checkbox.dataset.id = String(task.id);
    checkbox.checked = task.done;
    const label = document.createElement('label');
    label.htmlFor = checkbox.id;
    label.textContent = task.title;
    if (task.done) {
      label.className = 'done';
    }
    item.append(checkbox, label);
    list.append(item);
  }
}

function showSignedOut(): void {
  stopRealtime();
  const app = byId<HTMLDivElement>('app');
  app.innerHTML = `
    <h1>Task app</h1>
    <form id="auth-form">
      <label for="email">Email</label>
      <input id="email" type="email" autocomplete="email" required />
      <label for="password">Password (at least 8 characters)</label>
      <input id="password" type="password" autocomplete="current-password" minlength="8" required />
      <div class="row">
        <button type="submit">Sign in</button>
        <button type="button" id="sign-up">Sign up</button>
      </div>
    </form>
    <p id="message" role="status" aria-live="polite"></p>
  `;
  const form = byId<HTMLFormElement>('auth-form');
  const email = byId<HTMLInputElement>('email');
  const password = byId<HTMLInputElement>('password');

  async function submit(kind: 'in' | 'up'): Promise<void> {
    showMessage(kind === 'in' ? 'Signing in...' : 'Creating your account...');
    const credentials = { email: email.value.trim(), password: password.value };
    const result =
      kind === 'in'
        ? await supabase.auth.signInWithPassword(credentials)
        : await supabase.auth.signUp(credentials);
    if (result.error) {
      showMessage(result.error.message);
    } else if (kind === 'up' && !result.data.session) {
      showMessage('Account created. Confirm your e-mail address, then sign in.');
    }
  }

  form.addEventListener('submit', (event) => {
    event.preventDefault();
    void submit('in');
  });
  byId('sign-up').addEventListener('click', () => {
    if (form.reportValidity()) {
      void submit('up');
    }
  });
}

function showSignedIn(email: string): void {
  const app = byId<HTMLDivElement>('app');
  app.innerHTML = `
    <header class="bar">
      <h1>My tasks</h1>
      <p><span id="who"></span> <button type="button" id="sign-out">Sign out</button></p>
    </header>
    <form id="add-form">
      <label for="title">New task</label>
      <input id="title" type="text" maxlength="200" required />
      <button type="submit">Add</button>
    </form>
    <p id="message" role="status" aria-live="polite"></p>
    <ul id="list" aria-label="Tasks"></ul>
  `;
  byId('who').textContent = `Signed in as ${email}`;
  const list = byId<HTMLUListElement>('list');
  const title = byId<HTMLInputElement>('title');

  async function reload(): Promise<void> {
    try {
      renderTasks(list, await listTasks());
    } catch (error) {
      showMessage(errorText(error));
    }
  }

  byId<HTMLFormElement>('add-form').addEventListener('submit', async (event) => {
    event.preventDefault();
    const text = title.value.trim();
    if (!text) {
      return;
    }
    try {
      await addTask(text);
      title.value = '';
      showMessage('');
      await reload();
    } catch (error) {
      showMessage(errorText(error));
    }
  });

  list.addEventListener('change', async (event) => {
    const box = event.target;
    if (box instanceof HTMLInputElement && box.type === 'checkbox') {
      try {
        await setDone(Number(box.dataset.id), box.checked);
        await reload();
      } catch (error) {
        showMessage(errorText(error));
      }
    }
  });

  byId('sign-out').addEventListener('click', () => {
    void supabase.auth.signOut();
  });

  startRealtime(() => void reload());
  void reload();
}

supabase.auth.onAuthStateChange((_event, session) => {
  const userId = session?.user.id ?? null;
  if (userId === currentUserId) {
    return;
  }
  currentUserId = userId;
  // Do the work outside the callback: calling Supabase from inside it can block.
  setTimeout(() => {
    if (session) {
      showSignedIn(session.user.email ?? 'you');
    } else {
      showSignedOut();
    }
  }, 0);
});

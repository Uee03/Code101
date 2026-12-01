import './style.css';
import type { RealtimeChannel } from '@supabase/supabase-js';
import { supabase } from './supabase';
import { addTask, createTeam, listMembers, listTasks, listTeams, moveTask, statusLabels, statuses } from './api';
import type { Status, Task } from './api';

let dbChannel: RealtimeChannel | null = null;
let presenceChannel: RealtimeChannel | null = null;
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
  for (const channel of [dbChannel, presenceChannel]) {
    if (channel) {
      void supabase.removeChannel(channel);
    }
  }
  dbChannel = null;
  presenceChannel = null;
}

function showOnline(channel: RealtimeChannel): void {
  const entries = Object.values(channel.presenceState<{ email: string }>()).flat();
  const emails = [...new Set(entries.map((entry) => entry.email))].sort();
  byId('online').textContent = `Online now: ${emails.length > 0 ? emails.join(', ') : 'nobody'}`;
}

function renderBoard(container: HTMLElement, tasks: Task[]): void {
  container.replaceChildren();
  for (const status of statuses) {
    const column = document.createElement('section');
    column.setAttribute('aria-labelledby', `column-${status}`);
    const inColumn = tasks.filter((task) => task.status === status);
    const heading = document.createElement('h2');
    heading.id = `column-${status}`;
    heading.textContent = `${statusLabels[status]} (${inColumn.length})`;
    const list = document.createElement('ul');
    for (const task of inColumn) {
      const item = document.createElement('li');
      const title = document.createElement('span');
      title.textContent = `P${task.priority} ${task.title}`;
      item.append(title);
      for (const target of statuses.filter((other) => other !== status)) {
        const button = document.createElement('button');
        button.type = 'button';
        button.textContent = `Move to ${statusLabels[target]}`;
        button.dataset.id = String(task.id);
        button.dataset.status = target;
        button.setAttribute('aria-label', `Move ${task.title} to ${statusLabels[target]}`);
        item.append(button);
      }
      list.append(item);
    }
    column.append(heading, list);
    container.append(column);
  }
}

function showSignedOut(): void {
  stopRealtime();
  const app = byId<HTMLDivElement>('app');
  app.innerHTML = `
    <h1>Task board</h1>
    <form id="auth-form">
      <div class="field">
        <label for="email">Email</label>
        <input id="email" type="email" autocomplete="email" required />
      </div>
      <div class="field">
        <label for="password">Password (at least 8 characters)</label>
        <input id="password" type="password" autocomplete="current-password" minlength="8" required />
      </div>
      <button type="submit">Sign in</button>
      <button type="button" id="sign-up">Sign up</button>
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

function showSignedIn(userId: string, email: string): void {
  const app = byId<HTMLDivElement>('app');
  app.innerHTML = `
    <header class="bar">
      <h1>Task board</h1>
      <p><span id="who"></span> <button type="button" id="sign-out">Sign out</button></p>
    </header>
    <p id="message" role="status" aria-live="polite"></p>
    <form id="team-form">
      <div class="field">
        <label for="team-select">Team</label>
        <select id="team-select"></select>
      </div>
      <div class="field">
        <label for="team-name">New team</label>
        <input id="team-name" type="text" maxlength="80" />
      </div>
      <button type="submit">Create team</button>
    </form>
    <p id="roster"></p>
    <p id="online" aria-live="polite"></p>
    <form id="task-form">
      <div class="field">
        <label for="task-title">New task</label>
        <input id="task-title" type="text" maxlength="200" required />
      </div>
      <div class="field">
        <label for="task-priority">Priority</label>
        <select id="task-priority">
          <option value="1">1 (high)</option>
          <option value="2" selected>2 (normal)</option>
          <option value="3">3 (low)</option>
        </select>
      </div>
      <button type="submit">Add task</button>
    </form>
    <div id="board" class="columns"></div>
  `;
  byId('who').textContent = `Signed in as ${email}`;
  const select = byId<HTMLSelectElement>('team-select');
  const board = byId<HTMLDivElement>('board');
  let teamId: string | null = null;

  async function refresh(): Promise<void> {
    if (!teamId) {
      board.replaceChildren();
      byId('roster').textContent = 'Create a team to start.';
      return;
    }
    try {
      const [tasks, members] = await Promise.all([listTasks(teamId), listMembers(teamId)]);
      renderBoard(board, tasks);
      byId('roster').textContent = `Members: ${members.length} (${members.map((member) => member.role).join(', ')})`;
    } catch (error) {
      showMessage(errorText(error));
    }
  }

  function openTeam(id: string): void {
    teamId = id;
    stopRealtime();
    void refresh();
    dbChannel = supabase
      .channel(`tasks-${id}`)
      .on(
        'postgres_changes',
        { event: '*', schema: 'public', table: 'tasks', filter: `team_id=eq.${id}` },
        () => void refresh(),
      )
      .subscribe();
    const channel = supabase.channel(`team:${id}`, { config: { private: true, presence: { key: userId } } });
    channel.on('presence', { event: 'sync' }, () => showOnline(channel)).subscribe(async (status) => {
      if (status === 'SUBSCRIBED') {
        await channel.track({ email });
      }
    });
    presenceChannel = channel;
  }

  async function loadTeams(preferred?: string): Promise<void> {
    try {
      const teams = await listTeams();
      select.replaceChildren(...teams.map((team) => new Option(team.name, team.id)));
      if (teams.length === 0) {
        teamId = null;
        void refresh();
        return;
      }
      const chosen = preferred ?? teams[0].id;
      select.value = chosen;
      openTeam(chosen);
    } catch (error) {
      showMessage(errorText(error));
    }
  }

  select.addEventListener('change', () => openTeam(select.value));

  byId<HTMLFormElement>('team-form').addEventListener('submit', async (event) => {
    event.preventDefault();
    const name = byId<HTMLInputElement>('team-name');
    if (!name.value.trim()) {
      return;
    }
    try {
      const id = await createTeam(name.value.trim());
      name.value = '';
      showMessage('');
      await loadTeams(id);
    } catch (error) {
      showMessage(errorText(error));
    }
  });

  byId<HTMLFormElement>('task-form').addEventListener('submit', async (event) => {
    event.preventDefault();
    const title = byId<HTMLInputElement>('task-title');
    const priority = byId<HTMLSelectElement>('task-priority');
    if (!teamId || !title.value.trim()) {
      return;
    }
    try {
      await addTask(teamId, title.value.trim(), Number(priority.value));
      title.value = '';
      showMessage('');
      await refresh();
    } catch (error) {
      showMessage(errorText(error));
    }
  });

  board.addEventListener('click', async (event) => {
    const button = event.target;
    if (button instanceof HTMLButtonElement && button.dataset.status) {
      try {
        await moveTask(Number(button.dataset.id), button.dataset.status as Status);
        await refresh();
      } catch (error) {
        showMessage(errorText(error));
      }
    }
  });

  byId('sign-out').addEventListener('click', () => {
    void supabase.auth.signOut();
  });

  void loadTeams();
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
      showSignedIn(session.user.id, session.user.email ?? 'you');
    } else {
      showSignedOut();
    }
  }, 0);
});

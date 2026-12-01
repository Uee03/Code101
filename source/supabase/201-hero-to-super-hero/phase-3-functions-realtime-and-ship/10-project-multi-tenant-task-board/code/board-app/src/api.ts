import { supabase } from './supabase';

export type Status = 'todo' | 'doing' | 'done';
export const statuses: Status[] = ['todo', 'doing', 'done'];
export const statusLabels: Record<Status, string> = { todo: 'To do', doing: 'Doing', done: 'Done' };

export type Team = { id: string; name: string };
export type Task = { id: number; title: string; status: Status; priority: number };
export type Member = { user_id: string; role: string };

function fail(error: { message: string } | null): void {
  if (error) {
    throw new Error(error.message);
  }
}

export async function listTeams(): Promise<Team[]> {
  const { data, error } = await supabase.from('teams').select('id, name').order('name');
  fail(error);
  return (data ?? []) as Team[];
}

export async function createTeam(name: string): Promise<string> {
  const { data, error } = await supabase.rpc('create_team', { team_name: name });
  fail(error);
  return data as string;
}

export async function listTasks(teamId: string): Promise<Task[]> {
  const { data, error } = await supabase
    .from('tasks')
    .select('id, title, status, priority')
    .eq('team_id', teamId)
    .order('priority')
    .order('id');
  fail(error);
  return (data ?? []) as Task[];
}

export async function addTask(teamId: string, title: string, priority: number): Promise<void> {
  const { error } = await supabase.from('tasks').insert({ team_id: teamId, title, priority });
  fail(error);
}

export async function moveTask(id: number, status: Status): Promise<void> {
  const { error } = await supabase.from('tasks').update({ status }).eq('id', id);
  fail(error);
}

export async function listMembers(teamId: string): Promise<Member[]> {
  const { data, error } = await supabase
    .from('team_members')
    .select('user_id, role')
    .eq('team_id', teamId)
    .order('role');
  fail(error);
  return (data ?? []) as Member[];
}

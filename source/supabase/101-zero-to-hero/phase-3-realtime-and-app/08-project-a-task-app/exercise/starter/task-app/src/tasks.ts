import { supabase } from './supabase';

export type Task = {
  id: number;
  title: string;
  done: boolean;
  created_at: string;
};

export async function listTasks(): Promise<Task[]> {
  const { data, error } = await supabase
    .from('tasks')
    .select('id, title, done, created_at')
    .order('created_at', { ascending: true });
  if (error) {
    throw new Error(error.message);
  }
  return (data ?? []) as Task[];
}

export async function addTask(title: string): Promise<void> {
  const { error } = await supabase.from('tasks').insert({ title });
  if (error) {
    throw new Error(error.message);
  }
}

export async function setDone(id: number, done: boolean): Promise<void> {
  const { error } = await supabase.from('tasks').update({ done }).eq('id', id);
  if (error) {
    throw new Error(error.message);
  }
}

export async function removeTask(id: number): Promise<void> {
  // TODO: delete the row whose id equals `id` with supabase.from('tasks').delete().eq('id', id)
  // and throw new Error(error.message) when the result has an error, like the functions above.
  void id;
}

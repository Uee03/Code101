'use server';

import { revalidatePath } from 'next/cache';
import { requireUser } from '@/lib/auth';
import { insertTask } from '@/lib/store';

export type AddTaskState = { message: string; ok: boolean };

export async function addTask(_previous: AddTaskState, formData: FormData): Promise<AddTaskState> {
  await requireUser();

  const raw = formData.get('title');
  const title = typeof raw === 'string' ? raw.trim() : '';
  if (title === '' || title.length > 80) {
    return { message: 'Enter a title of 1 to 80 characters.', ok: false };
  }

  await insertTask(title);
  revalidatePath('/');
  return { message: `Added: ${title}`, ok: true };
}

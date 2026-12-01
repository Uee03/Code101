import { countTasks } from '@/lib/store';

function sleep(milliseconds: number): Promise<void> {
  return new Promise((resolve) => setTimeout(resolve, milliseconds));
}

export async function Stats() {
  await sleep(1500);
  const total = await countTasks();
  return <p>Tasks stored on the server: {total}</p>;
}

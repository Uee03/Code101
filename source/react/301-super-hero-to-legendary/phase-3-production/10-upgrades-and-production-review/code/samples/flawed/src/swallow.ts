export async function loadTasks(): Promise<unknown> {
  try {
    const response = await fetch('/api/tasks');
    return await response.json();
  } catch {}
  return [];
}

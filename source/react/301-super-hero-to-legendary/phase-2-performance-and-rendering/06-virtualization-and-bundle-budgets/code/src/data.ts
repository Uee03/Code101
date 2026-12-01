export type Row = { id: number; title: string; status: 'open' | 'done' | 'blocked' };

const statuses = ['open', 'done', 'blocked'] as const;

export function makeRows(count: number): Row[] {
  return Array.from({ length: count }, (_, index) => ({
    id: index + 1,
    title: `Task ${index + 1}`,
    status: statuses[index % 3] ?? 'open',
  }));
}

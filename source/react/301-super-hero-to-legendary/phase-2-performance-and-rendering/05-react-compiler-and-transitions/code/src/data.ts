export type Item = { id: number; label: string };

const words = ['alpha', 'bravo', 'charlie', 'delta', 'echo', 'foxtrot', 'golf', 'hotel'];

export function makeItems(count: number): Item[] {
  return Array.from({ length: count }, (_, index) => ({
    id: index + 1,
    label: `${words[index % words.length] ?? 'item'} ${index + 1}`,
  }));
}

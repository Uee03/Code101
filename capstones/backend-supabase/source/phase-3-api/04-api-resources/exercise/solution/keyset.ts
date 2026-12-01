// Exercise 04: the keyset condition for "sort=dueDate" (due date ascending, tasks without a due date last). Run with: deno run keyset.ts

export function afterDue(cursor: [string | null, string] | null): string {
  if (!cursor) return 'TRUE'
  const [due, id] = cursor
  if (due === null) return `due IS NULL AND id > '${id}'`
  return `due > '${due}' OR due IS NULL OR (due = '${due}' AND id > '${id}')`
}

if (import.meta.main) {
  console.log(afterDue(null))
  console.log(afterDue([null, 'b']))
  console.log(afterDue(['2027-01-15', 'a']))
}

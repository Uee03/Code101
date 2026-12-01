// Exercise 04: the keyset condition for "sort=dueDate" (due date ascending, tasks without a due date last). Run with: deno run keyset.ts

export function afterDue(cursor: [string | null, string] | null): string {
  // TODO 1: no cursor means no condition: return 'TRUE'
  // TODO 2: the last row had no due date (cursor[0] is null): only rows without a due date and a larger id remain
  //         return "due IS NULL AND id > '<id>'"
  // TODO 3: otherwise return "due > '<d>' OR due IS NULL OR (due = '<d>' AND id > '<id>')"
  return ''
}

if (import.meta.main) {
  console.log(afterDue(null))
  console.log(afterDue([null, 'b']))
  console.log(afterDue(['2027-01-15', 'a']))
}

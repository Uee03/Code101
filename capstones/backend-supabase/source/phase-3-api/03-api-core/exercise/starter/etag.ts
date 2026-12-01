// Exercise 03: the ETag rules of the contract as two small functions. Run with: deno run etag.ts

export function etagOf(version: number): string {
  // TODO 1: return the strong ETag of a version: the number in double quotes, for example "3"
  return ''
}

export function parseIfMatch(header: string | undefined): { status: number; version?: number } {
  // TODO 2: no header at all means the request must be refused with 428
  // TODO 3: a header that is not a quoted whole number (for example 3 without quotes) means 400
  // TODO 4: otherwise answer { status: 200, version: <the number> }
  return { status: 0 }
}

if (import.meta.main) {
  console.log(etagOf(3))
  console.log(JSON.stringify(parseIfMatch(undefined)))
  console.log(JSON.stringify(parseIfMatch('3')))
  console.log(JSON.stringify(parseIfMatch('"3"')))
}

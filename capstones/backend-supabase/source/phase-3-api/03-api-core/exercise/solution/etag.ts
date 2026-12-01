// Exercise 03: the ETag rules of the contract as two small functions. Run with: deno run etag.ts

export function etagOf(version: number): string {
  return `"${version}"`
}

export function parseIfMatch(header: string | undefined): { status: number; version?: number } {
  if (header === undefined) return { status: 428 }
  const match = /^"(\d{1,9})"$/.exec(header.trim())
  if (!match) return { status: 400 }
  return { status: 200, version: Number(match[1]) }
}

if (import.meta.main) {
  console.log(etagOf(3))
  console.log(JSON.stringify(parseIfMatch(undefined)))
  console.log(JSON.stringify(parseIfMatch('3')))
  console.log(JSON.stringify(parseIfMatch('"3"')))
}

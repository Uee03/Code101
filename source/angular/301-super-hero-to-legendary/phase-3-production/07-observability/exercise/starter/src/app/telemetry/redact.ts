// TODO 1: add a pattern that replaces JWT-looking tokens (three base64url parts separated by dots, the first starting with "eyJ") by '[token]'.
// TODO 2: add a pattern that replaces the value of every query parameter (the text after "=" up to "&" or a space) by '[value]'.
//         Keep the parameter name: "?token=abc" becomes "?token=[value]".
const PATTERNS: readonly (readonly [RegExp, string])[] = [
  [/[\w.+-]+@[\w-]+\.[\w.-]+/g, '[email]'],
  [/\b\d{9,}\b/g, '[number]']
];

// Remove what must never leave the browser: tokens that look like JWTs, e-mail addresses, long numbers and query values.
export function redact(text: string): string {
  return PATTERNS.reduce((result, [pattern, replacement]) => result.replace(pattern, replacement), text);
}

export function redactFields(fields: Record<string, unknown>): Record<string, unknown> {
  return Object.fromEntries(
    Object.entries(fields).map(([key, value]) => [key, typeof value === 'string' ? redact(value) : value])
  );
}

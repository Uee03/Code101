const TYPE_BASE = 'https://code101.example/problems/'

const TITLES: Record<string, string> = {
  'bad-request': 'Bad request',
  unauthorized: 'Unauthorized',
  forbidden: 'Forbidden',
  'not-found': 'Not found',
  'method-not-allowed': 'Method not allowed',
  conflict: 'Conflict',
  'payload-too-large': 'Payload too large',
  'unsupported-media-type': 'Unsupported media type',
  'precondition-failed': 'Precondition failed',
  'validation-error': 'Validation failed',
  'precondition-required': 'Precondition required',
  'rate-limited': 'Too many requests',
  'internal-error': 'Internal server error',
  'service-unavailable': 'Service unavailable',
}

export interface FieldError {
  pointer: string
  detail: string
}

interface Extra {
  errors?: FieldError[]
  code?: string
  headers?: Record<string, string>
}

export class ApiError extends Error {
  constructor(readonly status: number, readonly type: string, detail: string, readonly extra: Extra = {}) {
    super(detail)
  }
}

export const problems = {
  badRequest: (detail: string) => new ApiError(400, 'bad-request', detail),
  unauthorized: (detail = 'A bearer access token is required.') =>
    new ApiError(401, 'unauthorized', detail, { headers: { 'WWW-Authenticate': 'Bearer realm="tasksteams"' } }),
  forbidden: (detail: string) => new ApiError(403, 'forbidden', detail),
  notFound: (what: string) => new ApiError(404, 'not-found', `${what} was not found.`),
  methodNotAllowed: (allow: string[]) =>
    new ApiError(405, 'method-not-allowed', 'This method is not allowed for this path.', { headers: { Allow: allow.join(', ') } }),
  conflict: (detail: string, code?: string) => new ApiError(409, 'conflict', detail, { code }),
  tooLarge: () => new ApiError(413, 'payload-too-large', 'The request body is larger than 1 MiB.'),
  unsupportedMediaType: () =>
    new ApiError(415, 'unsupported-media-type', 'The Content-Type must be application/json or application/merge-patch+json.'),
  preconditionFailed: (detail: string) => new ApiError(412, 'precondition-failed', detail),
  preconditionRequired: () => new ApiError(428, 'precondition-required', 'The If-Match header is required.'),
  validation: (errors: FieldError[], detail = 'One or more fields are invalid.') =>
    new ApiError(422, 'validation-error', detail, { errors }),
  unavailable: () =>
    new ApiError(503, 'service-unavailable', 'The database is not reachable. Try again shortly.', { headers: { 'Retry-After': '5' } }),
  internal: () => new ApiError(500, 'internal-error', 'An unexpected error occurred.'),
}

export function problemBody(error: ApiError, instance: string, traceId: string) {
  return {
    type: TYPE_BASE + error.type,
    title: TITLES[error.type] ?? 'Error',
    status: error.status,
    detail: error.message,
    instance,
    traceId,
    ...(error.extra.code ? { code: error.extra.code } : {}),
    ...(error.extra.errors ? { errors: error.extra.errors } : {}),
  }
}

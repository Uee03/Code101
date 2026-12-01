export function saveSession(accessToken: string): void {
  localStorage.setItem('access_token', accessToken);
}

export function loadWithToken(url: string): string {
  return `${url}?token=${localStorage.getItem('access_token') ?? ''}`;
}

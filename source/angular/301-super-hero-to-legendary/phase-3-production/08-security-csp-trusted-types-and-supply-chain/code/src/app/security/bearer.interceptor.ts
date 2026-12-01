import { HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { TokenStore } from './token-store';

// An exact allow-list of origins that may receive the token. Never a prefix check on the URL text.
const API_ORIGINS: readonly string[] = ['http://localhost:8000'];

export function isApiRequest(url: string): boolean {
  try {
    return API_ORIGINS.includes(new URL(url, location.origin).origin);
  } catch {
    return false;
  }
}

export const bearerInterceptor: HttpInterceptorFn = (request, next) => {
  const token = inject(TokenStore).get();
  if (!token || !isApiRequest(request.url)) {
    return next(request);
  }
  return next(request.clone({ setHeaders: { Authorization: `Bearer ${token}` } }));
};

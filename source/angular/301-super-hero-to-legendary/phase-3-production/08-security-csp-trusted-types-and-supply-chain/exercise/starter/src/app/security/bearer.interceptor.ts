import { HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { TokenStore } from './token-store';

// TODO 1: this check is wrong. "http://localhost.evil.example:8000/v1/tasks" starts with "http://localhost", so it gets the token.
// TODO 2: replace it by an exact allow-list of origins: build the URL with new URL(url, location.origin), read its .origin,
//         and compare it with the list ['http://localhost:8000']. A URL that cannot be parsed must not get the token.
export function isApiRequest(url: string): boolean {
  return url.startsWith('http://localhost');
}

export const bearerInterceptor: HttpInterceptorFn = (request, next) => {
  const token = inject(TokenStore).get();
  if (!token || !isApiRequest(request.url)) {
    return next(request);
  }
  return next(request.clone({ setHeaders: { Authorization: `Bearer ${token}` } }));
};

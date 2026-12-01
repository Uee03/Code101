import { DOCUMENT, DestroyRef, EnvironmentProviders, Injector, afterNextRender, inject, provideAppInitializer } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { NavigationEnd, Router } from '@angular/router';
import { filter, skip } from 'rxjs';

// After every navigation except the first, move focus to the page heading. Done once for the whole app,
// so no page can forget it and no page does it differently.
export function provideRouteFocus(): EnvironmentProviders {
  return provideAppInitializer(() => {
    const router = inject(Router);
    const doc = inject(DOCUMENT);
    const injector = inject(Injector);

    router.events
      .pipe(
        filter((event): event is NavigationEnd => event instanceof NavigationEnd),
        skip(1),
        takeUntilDestroyed(inject(DestroyRef))
      )
      .subscribe(() => {
        afterNextRender(
          () => {
            const heading = doc.querySelector<HTMLElement>('main h1');
            if (heading) {
              heading.tabIndex = -1;
              heading.focus({ preventScroll: true });
            }
          },
          { injector }
        );
      });
  });
}

import { bootstrapApplication } from '@angular/platform-browser';
import { appConfig } from './app/app.config';
import { App } from './app/app';

bootstrapApplication(App, appConfig)
  .then(() => import('./app/vitals/report-vitals'))
  .then((module) => module.reportWebVitals())
  .catch((err) => console.error(err));

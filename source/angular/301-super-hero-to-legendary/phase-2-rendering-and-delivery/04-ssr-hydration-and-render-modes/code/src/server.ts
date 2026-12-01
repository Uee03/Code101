import {
  AngularNodeAppEngine,
  createNodeRequestHandler,
  isMainModule,
  writeResponseToNodeResponse
} from '@angular/ssr/node';
import express from 'express';
import { join } from 'node:path';

const browserDistFolder = join(import.meta.dirname, '../browser');

const app = express();
const angularApp = new AngularNodeAppEngine();

app.disable('x-powered-by');

const TASKS = [
  { id: '1', title: 'Write the OpenAPI file', status: 'done' },
  { id: '2', title: 'Seed the database', status: 'in_progress' },
  { id: '3', title: 'Build the board', status: 'todo' }
];

// The API routes come first: everything they do not answer falls through to Angular below.
app.get('/api/tasks', (_request, response) => {
  response.json(TASKS);
});

app.get('/api/tasks/:id', (request, response) => {
  const task = TASKS.find((candidate) => candidate.id === request.params.id);
  if (!task) {
    response.status(404).json({ title: 'Task not found' });
    return;
  }
  response.json(task);
});

app.use(
  express.static(browserDistFolder, {
    maxAge: '1y',
    index: false,
    redirect: false
  })
);

app.use((request, response, next) => {
  angularApp
    .handle(request)
    .then((result) => (result ? writeResponseToNodeResponse(result, response) : next()))
    .catch(next);
});

if (isMainModule(import.meta.url) || process.env['pm_id']) {
  const port = process.env['PORT'] || 4000;
  app.listen(port, (error) => {
    if (error) {
      throw error;
    }
    console.log(`Node Express server listening on http://localhost:${port}`);
  });
}

// Used by the Angular CLI dev server and by serverless hosts.
export const reqHandler = createNodeRequestHandler(app);

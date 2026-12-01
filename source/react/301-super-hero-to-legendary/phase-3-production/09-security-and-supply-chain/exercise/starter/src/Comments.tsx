import { useState } from 'react';
import { comments } from './comments-data';

type Mode = 'text' | 'sanitized' | 'unsafe';

export function Comments() {
  const [mode, setMode] = useState<Mode>('text');

  return (
    <section aria-labelledby="comments-heading">
      <h2 id="comments-heading">Comments</h2>
      <label htmlFor="mode">How to show the comment HTML</label>{' '}
      <select id="mode" value={mode} onChange={(event) => setMode(event.target.value as Mode)}>
        <option value="text">As text (React default)</option>
        <option value="sanitized">Sanitized with DOMPurify</option>
        <option value="unsafe">Raw HTML (unsafe)</option>
      </select>
      <ul>
        {comments.map((comment) => (
          <li key={comment.id}>
            <strong>{comment.author}:</strong>{' '}
            {mode === 'text' ? <span>{comment.html}</span> : null}
            {/* TODO 1: import sanitizeHtml from './sanitize' and clean the HTML before it is inserted. */}
            {mode === 'sanitized' ? (
              <span dangerouslySetInnerHTML={{ __html: comment.html }} />
            ) : null}
            {mode === 'unsafe' ? <span dangerouslySetInnerHTML={{ __html: comment.html }} /> : null}
          </li>
        ))}
      </ul>
    </section>
  );
}

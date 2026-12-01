export type Comment = { id: number; author: string; html: string };

// Comments 2 and 3 imitate what an attacker might post. Their payloads only change the page title.
export const comments: Comment[] = [
  { id: 1, author: 'Ada', html: '<p>Nice <strong>work</strong> on the release!</p>' },
  {
    id: 2,
    author: 'Mallory',
    html: '<img src="x" alt="broken" onerror="document.title = \'hacked by image\'">',
  },
  {
    id: 3,
    author: 'Eve',
    html: '<a href="javascript:document.title = \'hacked by link\'">Click for a prize</a>',
  },
];

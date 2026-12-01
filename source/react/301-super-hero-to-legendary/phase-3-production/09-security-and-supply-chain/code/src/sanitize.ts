import DOMPurify from 'dompurify';

// Allows ordinary HTML (paragraphs, bold, links) and removes scripts, event attributes and javascript: URLs.
export function sanitizeHtml(dirty: string): string {
  return DOMPurify.sanitize(dirty, { USE_PROFILES: { html: true } });
}

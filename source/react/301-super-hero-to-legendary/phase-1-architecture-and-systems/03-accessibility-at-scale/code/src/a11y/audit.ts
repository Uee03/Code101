import axe from 'axe-core';

const tags = ['wcag2a', 'wcag2aa', 'wcag21a', 'wcag21aa', 'wcag22aa'];

async function runAudit(): Promise<void> {
  const results = await axe.run(document, { runOnly: { type: 'tag', values: tags } });
  if (results.violations.length === 0) {
    console.info('axe: no violations found by the automated rules');
    return;
  }
  for (const violation of results.violations) {
    console.warn(
      `axe: ${violation.id} (${violation.impact ?? 'unknown'}): ${violation.help}`,
      violation.nodes.map((node) => String(node.target)),
      violation.helpUrl,
    );
  }
}

// Re-run one second after the page stops changing. Returns a function that stops the audit.
export function startAudit(): () => void {
  let timer: number | undefined;
  const schedule = () => {
    window.clearTimeout(timer);
    timer = window.setTimeout(() => void runAudit(), 1000);
  };
  const observer = new MutationObserver(schedule);
  observer.observe(document.body, { childList: true, subtree: true, attributes: true });
  schedule();
  return () => {
    observer.disconnect();
    window.clearTimeout(timer);
  };
}

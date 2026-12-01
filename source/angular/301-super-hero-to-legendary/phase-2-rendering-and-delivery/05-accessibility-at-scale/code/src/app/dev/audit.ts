export interface AuditFinding {
  readonly id: string;
  readonly impact: string | null | undefined;
  readonly help: string;
  readonly nodes: number;
}

// Development only: axe-core finds a subset of accessibility problems automatically. A clean run is not a pass.
export async function runAxeAudit(root: Element): Promise<AuditFinding[]> {
  const { default: axe } = await import('axe-core');
  const results = await axe.run(root, {
    runOnly: { type: 'tag', values: ['wcag2a', 'wcag2aa', 'wcag21a', 'wcag21aa', 'wcag22aa'] }
  });
  return results.violations.map((violation) => ({
    id: violation.id,
    impact: violation.impact,
    help: violation.help,
    nodes: violation.nodes.length
  }));
}

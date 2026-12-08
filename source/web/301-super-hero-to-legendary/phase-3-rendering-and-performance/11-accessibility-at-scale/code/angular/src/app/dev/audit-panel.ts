import { ChangeDetectionStrategy, Component, signal } from '@angular/core';
import { AuditFinding } from './audit';

@Component({
  selector: 'app-audit-panel',
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <section aria-labelledby="audit-heading">
      <h2 id="audit-heading">Developer audit (axe-core, development builds only)</h2>
      <button type="button" (click)="run()">Run audit</button>
      @if (findings(); as list) {
        <p>{{ list.length }} rule(s) with violations.</p>
        <ul>
          @for (finding of list; track finding.id) {
            <li>{{ finding.id }} ({{ finding.impact }}): {{ finding.help }}, {{ finding.nodes }} element(s)</li>
          }
        </ul>
      }
    </section>
  `
})
export class AuditPanel {
  protected readonly findings = signal<AuditFinding[] | null>(null);

  protected async run(): Promise<void> {
    const { runAxeAudit } = await import('./audit');
    this.findings.set(await runAxeAudit(document.body));
  }
}

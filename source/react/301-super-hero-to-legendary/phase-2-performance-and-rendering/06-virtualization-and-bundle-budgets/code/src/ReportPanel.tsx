import type { Row } from './data';

type ReportPanelProps = { rows: Row[] };

export default function ReportPanel({ rows }: ReportPanelProps) {
  const counts = { open: 0, done: 0, blocked: 0 };
  for (const row of rows) {
    counts[row.status] += 1;
  }

  return (
    <section aria-labelledby="report-heading">
      <h2 id="report-heading">Report</h2>
      <table>
        <thead>
          <tr>
            <th scope="col">Status</th>
            <th scope="col">Tasks</th>
          </tr>
        </thead>
        <tbody>
          <tr>
            <th scope="row">Open</th>
            <td>{counts.open}</td>
          </tr>
          <tr>
            <th scope="row">Done</th>
            <td>{counts.done}</td>
          </tr>
          <tr>
            <th scope="row">Blocked</th>
            <td>{counts.blocked}</td>
          </tr>
        </tbody>
      </table>
    </section>
  );
}

# Release review record

Copy this file into the release pull request and fill every row. An empty row is a finding.

| Field | Entry |
|---|---|
| Release and date | |
| Release owner | |
| Rollback owner and rollback command | |
| Gate output (`npm run gate`) | paste here |

## Evidence per area (attach a link or a measured value, never a feeling)

| Lesson | Area | Evidence to attach | Owner | Accepted? |
|---|---|---|---|---|
| 01 | Architecture | Boundary check output, list of libraries with owners | | |
| 02 | Design system | Contrast ratios of changed token pairs, gallery screenshots for light, dark and forced colours | | |
| 03 | Performance | Initial size against budget, lab run before and after, 75th percentile LCP, INP and CLS from the field | | |
| 04 | Rendering | Render mode per route, allowed hosts, cache headers of personal routes | | |
| 05 | Accessibility | Keyboard pass, screen reader pass notes, axe results, open issues by severity | | |
| 06 | Micro frontends | Contract versions of every remote, fallback tested with a remote stopped | | |
| 07 | Observability | Error rate by release, redaction check, source maps uploaded and not deployed, alert test | | |
| 08 | Security | Response headers of the release candidate, `npm audit` result, dependency diff | | |
| 09 | Upgrades | Support end dates of Angular and Node, deprecations added or removed in this release | | |

## Risks accepted

| Risk | Why we accept it | Review date |
|---|---|---|
| | | |

## Sign-off

Engineering, security and accessibility sign here only after the gate is green and the table above has no empty row.

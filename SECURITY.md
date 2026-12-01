# Security policy

## Supported versions

Code101 is a tutorial library, not a released product. Only the **`main` branch** is supported: a fix is made there and nowhere else.

## What to report

Report a vulnerability when a lesson or script teaches or contains something unsafe, for example:

- lesson code or a capstone with a flaw that a learner would copy (injection, broken access control, leaked tokens, unsafe defaults);
- a script in `scripts/` that could damage a computer, leak data or run unexpected commands;
- a real secret (key, token, password) committed by mistake.

## Not a vulnerability

- **Demo credentials.** Lessons and capstones contain passwords and tokens such as the Keycloak test users and `learn_local_only`. They are fake, labelled as demo only, and meant for local use on loopback ports. Using them as given is not a finding. A lesson that suggests using them outside a local lab is a finding.
- A draft lesson that does not run as described: use the [Lesson problem form](https://github.com/Uee03/Code101/issues/new?template=lesson-problem.yml).
- Weaknesses in third-party tools themselves: report them to that project.

## How to report (private)

1. Open the repository's **Security** tab.
2. Choose **Report a vulnerability** (GitHub private vulnerability reporting, a private security advisory).
3. Describe where it is (file path and lesson), how to reproduce it, and what the impact is. Do not include real secrets that belong to someone else.

Please **do not** open a public issue or pull request for a vulnerability. If the **Report a vulnerability** button is not visible, open a public issue titled "Security contact needed" without any details, and a maintainer will arrange a private channel.

## What to expect

This is a volunteer project, so there is no guaranteed response time. A maintainer will acknowledge the report, fix the lesson, code or script on `main`, and credit you in the advisory if you wish.

## If you find a leaked secret

If it is yours, revoke or rotate it first; removing it from Git history alone does not make it safe. Then report it as above.

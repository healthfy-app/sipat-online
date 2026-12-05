---
name: release-validation
description: Use before any PR is proposed for merge into dev or main, or when preparing a readiness report. Checks branches, CI, tests and the affected screens without merging or deploying.
---

# Release validation

1. `release-guardian`: confirm clean state, branch origin (from `dev`), and PR status. Do not merge.
2. `test-engineer`: run required tests; a missing required test means "not approved".
3. Check the affected screens on the dev environment or local stack.
4. Check the three companies' flows that the change touches.
5. Write the result to `.claude/templates/release-checklist.md` copied into the report folder.
6. Report readiness; the human decides merge and any production deploy.

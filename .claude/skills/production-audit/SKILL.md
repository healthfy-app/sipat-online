---
name: production-audit
description: Use when auditing the health of OPS and ASPIRE before or during a training day, or when asked for a full SIPAT audit. Read-only; orchestrates monitor, UI, chat and security checks.
---

# Production audit

1. Confirm read-only mode. Never deploy, restart or write to production.
2. Run `production-monitor` on each platform separately (OPS and ASPIRE).
3. Run `ui-auditor` on test accounts only, plus `company-chat-auditor` on authorized sources, in parallel (max 4–5 agents).
4. Write results to `.claude/reports/YYYY-MM-DD/` using `templates/audit-report.md`.
5. Separate confirmed issues from hypotheses. Classify P0–P3 with evidence.
6. Hand the consolidated summary to `sipat-orchestrator`.

Done when every platform and each of the three companies has a file, and any unverified item says why.

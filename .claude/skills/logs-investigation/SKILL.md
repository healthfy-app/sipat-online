---
name: logs-investigation
description: Use when investigating server or application errors from logs that the operator has authorized. Read-only; correlates errors with reported times.
---

# Logs investigation

1. Confirm authorized access (host, user, key, log paths). If absent, stop and ask the operator. Never request passwords in chat. Never work around access controls.
2. Discover log paths by listing authorized directories; do not guess.
3. Filter by time window and level (Error, Warning). Group by exception type with counts and first/last occurrence.
4. Correlate with the times companies reported.
5. Mask tokens, emails, CPFs and cookies before quoting anything.

Local alternative: Aspire Dashboard at `http://localhost:18888`, or `docker ps` then `docker logs --since 1h --tail 500 <container>`. Do not run `.\docker-local.ps1 logs`: it follows the log (`-f`) and never returns.
Done when each error cited has a timestamped log line, or the report says access was blocked.

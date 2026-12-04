---
name: correction-workflow
description: Use when fixing a registered request (RAFA-XXXX) or an approved bug. Covers reproduction, root cause, a fix branch cut from dev, tests, PR to dev, and the stop before merge.
---

# Correction workflow

1. Read the request in `.claude/inbox/` (status READY_FOR_FIX required; otherwise ask the orchestrator).
2. `git status` must be clean for the checkout you use; the main checkout is shared, so create a worktree under `.claude/worktrees/`.
3. `git fetch --all --prune`; update local `dev` with fast-forward only.
4. Branch: `fix/rafa-XXXX-short-description` from `origin/dev`.
5. Reproduce, find root cause, present plan, implement the minimal change.
6. Run the relevant tests (see `CLAUDE.md`), review the diff.
7. Open PR into `dev`; request independent review by `test-engineer`.
8. Stop. Merge only with explicit human approval. No deploy.
9. Update the request's Histórico and move the file to the right inbox folder.

If `dev` moved during the work, re-check the branch before continuing. If there are conflicts, stop and report; never resolve them silently.

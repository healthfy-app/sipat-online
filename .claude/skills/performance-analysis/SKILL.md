---
name: performance-analysis
description: Use when measuring page speed (LCP, INP, CLS, TTFB), API latency or request volume, or when ranking the slowest screens. Measure first; never invent numbers.
---

# Performance analysis

1. Pick the screens and actions from the audit scope.
2. Measure each with several runs; record median and worst, with date and environment (local or test).
3. Count requests per action (for example, progress saves during a video).
4. Find causes in code (N+1 queries, unpaginated lists, large payloads, big bundles) and label each as confirmed or hypothesis.
5. Produce the ranking of slowest screens and write `performance.md` in the day's report folder.

Done when every number has a measurement behind it.

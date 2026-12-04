# Inbox de solicitações — Rafa Palma

Recebimento manual: o operador envia "Rafa Palma: [mensagem]" ao Claude Code. O agente `rafa-inbox` registra.

## Pastas
- `pending/` — NEW, ANALYZING, READY_FOR_FIX
- `in-progress/` — IN_PROGRESS, TESTING, READY_FOR_REVIEW
- `completed/` — MERGED, COMPLETED
- `blocked/` — BLOCKED (com o motivo no histórico)

## Regras
- Um arquivo Markdown por solicitação: `RAFA-XXXX.md`, usando `templates/correction-request.md`.
- A mensagem original é preservada literalmente, sem reescrita.
- Solicitações antigas não são apagadas nem substituídas.
- Informações faltantes são listadas, não supostas.

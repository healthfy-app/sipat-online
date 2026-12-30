# SIPAT Online — instruções para a equipe de agentes

## Contexto
SIPAT Online é uma plataforma EAD para a Semana Interna de Prevenção de Acidentes do Trabalho (SIPAT). Operação (SIPAT Online) cadastra empresas, treinamentos e vídeos; empresas (admin, coordenadores, colaboradores) usam o portal. Vocabulário: "Treinamento" (não "Formação" nem "trilha"), "Dia", "Assunto", "Vídeo".

Primeiro go-live: **07/12/2026**, três empresas (Dônima, Triwatt, Damare). Prioridade máxima: continuidade dos treinamentos.

Duas plataformas, investigadas separadamente, sem presumir que são iguais:
- **OPS**: `https://ops.sipatonline.com/platform` (operação SIPAT Online).
- **ASPIRE**: `https://aspire.sipatonline.com/platform`.

## Arquitetura identificada (repositório único)
- Backend: .NET 10, ASP.NET Core, EF Core, PostgreSQL. Monólito modular: `src/Modules/*`, hospedado por `src/Api`, `src/Infrastructure`, `src/BuildingBlocks`.
- Frontend: React + TypeScript + Vite em `src/Web/SipatOnline.Web` (Tailwind v4 + shadcn/ui).
- Vídeo: Cloudflare R2 + cópia na VM; produção em VM Hostinger (ver memória do projeto).
- Testes: `tests/SipatOnline.*.UnitTests`, `SipatOnline.ArchitectureTests`, `SipatOnline.IntegrationTests` (Testcontainers, precisa Docker), `tests/carga`. Frontend: Vitest + Testing Library (`npm test`, `npm run lint`, `npm run build`).
- CI: `.github/workflows/ci.yml` (branches `main` e `dev`). Deploy: `deploy-dev.yml` (push em dev), `deploy-production.yml` (push em main), `deploy-cloudflare.yml`, `deploy-vm.yml`, `aspire-token.yml`.
- Versão: `VERSION` (atual 1.x.y). Notas de versão em `src/Web/SipatOnline.Web/src/patchNotes/releases.ts`.
- Logs locais: Aspire Dashboard (`http://localhost:18888`) com `.\docker-local.ps1 up -Build` (nunca compose puro; portas 5188/8088/5438).

## Estrutura de `.claude/`
- `agents/` — 13 subagents (ver tabela abaixo).
- `skills/` — procedimentos reutilizáveis (production-audit, correction-workflow, performance-analysis, logs-investigation, release-validation).
- `inbox/` — solicitações do Rafa Palma (`pending`, `in-progress`, `completed`, `blocked`; ver `inbox/README.md`).
- `reports/YYYY-MM-DD/` — relatórios datados (ver `reports/README.md`).
- `templates/` — modelos de incidente, correção, auditoria e checklist de release.
- `launch.json` e `worktrees/` — já existiam; não alterar sem motivo.

## Agentes
| Agente | Função | Escrita |
| --- | --- | --- |
| sipat-orchestrator | coordena, delega, consolida | não altera código |
| production-monitor | saúde de OPS e ASPIRE | somente leitura |
| company-chat-auditor | chat e feedbacks das empresas | somente leitura |
| ui-auditor | percorre telas (navegador embutido) | sem código |
| performance-auditor | gargalos e métricas | sem código |
| logs-investigator | logs no servidor, após acesso autorizado | somente leitura |
| code-comment-auditor | TODO/FIXME/HACK e dívida | sem código |
| rafa-inbox | registra solicitações do Rafa Palma | só `.claude/inbox/` |
| correction-engineer | corrige em branch própria | código, em branch |
| test-engineer | roda e valida testes | sem código de produto |
| security-auditor | autorização, isolamento entre empresas | sem alterações |
| release-guardian | protege main/dev, PRs, integração | só Git, sem merge |
| tech-debt-engineer | paga a dívida do placar e separa em DDD, em lotes, sem parar para perguntar | código, em branch |

## Regras de segurança (inegociáveis)
1. Produção começa em modo somente leitura.
2. Nenhum agente apaga dados, roda migration em produção, altera usuários reais ou credenciais.
3. Nenhum agente envia mensagem (a empresas, Rafa, e-mail) sem autorização explícita do operador.
4. Nenhum agente faz deploy, merge ou force push sem autorização humana.
5. Nenhum agente expõe tokens, senhas, `.env`, `.docker-local-credentials.txt`, dados pessoais ou dados de outra empresa.
6. Autorização para corrigir código **não** é autorização para deploy ou alteração em produção.
7. Nenhum agente afirma que testou algo que não executou. Sem evidência, diga "não verificado".
8. Acesso SSH de leitura ao banco de produção foi negado antes: não contornar; pedir ao operador.

## Fluxo Git
- Branches de trabalho nascem de `dev` atualizada (o projeto integra em `dev` e depois `main`, não em uma `master`).
- Nome: `fix/rafa-XXXX-descricao-curta` (ou `fix/...`, `feat/...`).
- Fluxo: `dev` → branch de correção → PR para `dev` → validação em dev → PR de `dev` para `main` → produção (somente com autorização).
- Nunca trabalhar direto em `main` ou `dev`. Nunca `push --force`, `reset --hard` ou descartar alterações alheias.
- Checkout principal é compartilhado com outras sessões: usar worktree próprio antes de editar.
- Commits: um por melhoria; mensagem com o `Co-Authored-By` definido pelo harness.

## Como delegar
- Pedidos de auditoria ("Faça uma auditoria completa do SIPAT") → `sipat-orchestrator`, que distribui em paralelo (no máximo 4–5 agentes simultâneos).
- Mensagem "Rafa Palma: ..." → `rafa-inbox`.
- "Corrigir RAFA-XXXX" → `sipat-orchestrator` → `correction-engineer` → `test-engineer` → revisão independente → `release-guardian`.
- "Status SIPAT" e "Relatório de lançamento" → `sipat-orchestrator`.
- "Corrigir débitos técnicos", "separar em DDD" ou "baixar o placar" → `tech-debt-engineer`, que vai até o PR para `dev` sem parar para perguntar.

## Como registrar problemas
- Prioridade: P0 (sistema fora ou perda de dados), P1 (essencial comprometido), P2 (relevante com alternativa), P3 (baixo impacto). Não classificar por impressão.
- Cada problema: identificador, prioridade, empresa, plataforma, módulo, descrição, evidência, causa raiz, impacto, recomendação, responsável, status. Usar `templates/incident.md`.
- Separar **confirmado** de **hipótese** em todo relatório.

## Como executar testes
- .NET: `dotnet test SipatOnline.slnx` (integração exige Docker). Formatação: `dotnet format whitespace SipatOnline.slnx --verify-no-changes --no-restore`.
- Frontend (`src/Web/SipatOnline.Web`): `npm ci`, `npm run lint`, `npm test`, `npm run build`.
- Em máquina com pouca memória, não rodar a suíte .NET inteira localmente: deixar o CI validar.
- Teste obrigatório não executado = reprovado ou pendente, nunca aprovado.
- Placar (`tests/SipatOnline.ArchitectureTests/Baselines/scoreboard.txt`): arquivo de rota não passa a usar o `PlatformDbContext`; arquivo novo tem até 300 linhas e um tipo; os arquivos grandes de hoje não crescem. Se a trava falhar, separe o código; se precisar mesmo crescer, ajuste a linha no mesmo PR e diga por quê. A trava também falha quando um número desce ou um arquivo muda de lugar, até a linha acompanhar no mesmo PR: a mensagem do teste traz as linhas a escrever.
- Contratos (`tests/SipatOnline.IntegrationTests/Baselines/*.txt`): mudou uma rota ou uma entidade de propósito, confira o `.received.txt` que o teste grava ao lado e copie-o sobre o `.txt` no mesmo PR.

## Como consultar os agentes e skills
- Agentes: `.claude/agents/<nome>.md`. Skills: `.claude/skills/<nome>/SKILL.md`, invocadas quando o procedimento se aplica.
- Este arquivo não repete o conteúdo de cada agente; cada um tem suas instruções próprias.

## Preferências do operador
- Respostas em português, diretas, com evidência.
- Mudanças de código pedidas pelo cliente são feitas, sem debate de escopo.
- Antes de tarefa de tela (front), avisar para usar o modelo indicado.
- Botões discretos em todo o sistema: desenho e ícone pequenos, sem cobrir o conteúdo; no celular a área de toque continua confortável (36 a 40 px). Referência de espaçamento no celular: o YouTube (vídeo de ponta a ponta, controles sem caixa, botões finos). Vale para tela nova e para tela que for mexida.

# Fase 3b-2 — Equipe e coordenação no padrão

> **Para quem executa:** superpowers:executing-plans. Plano curto: o roteiro e o mapa de classes já decidem o destino de cada tipo.

**Objetivo:** a equipe da empresa e a coordenação das unidades seguem P1 a P9. As rotas ficam no `Identity.Endpoints`, há um caso de uso por ação, o banco fica atrás de uma porta e a tela da equipe é lida por uma consulta.

**Roteiro:** `docs/superpowers/specs/2026-12-09-refatoracao-solid-design.md` (seção 9) e `docs/superpowers/specs/2026-12-09-refatoracao-mapa-de-classes.md` (Fase 3b).

## Restrições

- Não mudam: as rotas, as respostas, os códigos, as mensagens e o status de cada recusa.
- Nenhuma migração. O placar só desce.

## Foco da revisão

1. Uma unidade já coordenada continua com a pessoa mesmo depois de ser guardada. Uma unidade guardada não é dada a ninguém.
2. Quem fica sem nenhuma unidade tem as sessões encerradas.
3. Cada unidade dada ou tirada fica na auditoria como "pessoa:unidade", gravada junto com a mudança.
4. Na entrega em lote, quem já tem a unidade não a recebe de novo. Administradores, pessoas sem acesso e pessoas sem unidade ficam de fora, com o motivo.
5. A tela da equipe continua sem cache (`Cache-Control: no-store`).

## Tarefas

1. **Casos de uso:** criar `GetCompanyTeam`, `SetCoordination` e `DelegateCoordination`, com as portas `ICoordinationStore` e `ICompanyTeamQueries`, e levar os tipos de pedido e resposta para `Identity.Application/Team/`. As recusas vão para `IdentityErrors`.
2. **Infrastructure e rotas:** criar `EfCoordinationStore`, `EfCompanyTeamQueries` e `TeamEndpoints`. Deixar no `UnitCoordination` só o que os serviços de fora usam.
3. **Testes e documentação:** criar os testes de unidade da coordenação, atualizar o placar, o roteiro e o mapa de classes.

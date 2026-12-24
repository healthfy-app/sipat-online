# ADR 0002 — Fronteira entre Sipats e Learning

- **Situação:** aceito em 09/12/2026, na Fase 3a da refatoração. Cumprido por inteiro em 23/12/2026: os dois módulos se falam só por contratos.
- **Roteiro:** `docs/superpowers/specs/2026-12-09-refatoracao-solid-design.md` (seção 9, Fase 3a) e [ADR 0001](0001-padrao-de-acesso-a-dados.md).

## Contexto

O módulo Sipats tem o treinamento (`SipatEvent`): nome, descrição, datas e situação (rascunho, publicado ou cancelado).

O resto do que a tela do treinamento mostra mora em Learning, ainda dentro do `SipatOnline.Infrastructure/Learning`:

| O quê | Onde está hoje |
| --- | --- |
| O plano: dias, vídeos e jogos de cada dia | `SipatPlanService` (632 linhas) |
| O público: para quem o treinamento é | `TrainingAudienceService` e a tabela `sipats.SipatEventTargets` |
| O alcance do coordenador: quais treinamentos ele vê e muda | `TrainingReach` |
| O conteúdo: a playlist que nasce com o treinamento | `PlatformCourseEntity` |

Quem cria um treinamento também cria o conteúdo e grava o público, na mesma transação (`EfSipatEventStore.AddAsync`).

## Decisão

1. **Sipats é dono do registro do treinamento.**
   - Ações: criar, renomear, mudar as datas, publicar, cancelar, reativar, listar e abrir.
   - Casos de uso em `Sipats.Application`: `CreateSipatEvent`, `UpdateSipatEvent`, `CancelSipatEvent`, `ReactivateSipatEvent`, `ListSipatEvents` e `GetSipatEvent`.
   - A porta é `ISipatEventStore`.
   - Publicar não tem caso de uso próprio: um treinamento só sai com os dias dele, e quem entrega os dias é o Learning (`plan/launch`), que pede a publicação por `ITrainingRecords`. A rota `POST /api/admin/sipats/{id}/publish`, que nenhuma tela usava, saiu em 24/12/2026.
   - O Learning pede ao Sipats o que precisa mudar no registro: publicar ao entregar os dias, acertar as datas pelos dias, renomear com o conteúdo e apagar. O contrato é `ITrainingRecords`, em `Sipats.Contracts`, e a mudança passa pelo agregado.
2. **Learning é dono do que o treinamento mostra e de quem o vê:** o plano por dia, os vídeos e os jogos, o conteúdo, o público depois de criado e o alcance do coordenador. Tudo isso sai do `SipatOnline.Infrastructure` para o módulo Learning na Fase 3d, como está no mapa de classes.
3. **Na criação, o público e o conteúdo vão junto com o treinamento.** `ISipatEventStore.AddAsync` recebe o público e grava as três coisas numa transação só. Assim, um treinamento nunca existe sem conteúdo nem fica "para todo mundo" por acidente.
4. **O Sipats usa o Learning só por `Learning.Contracts`** (regra P8): `ITrainingReach` (o alcance), `ITrainingGroups` (o público) e `ITrainingContents` (o conteúdo).
   - Só o `Sipats.Infrastructure` os conhece. O `Sipats.Application` e o `Sipats.Endpoints` não conhecem o Learning; o `ModuleDependencyTests` confere.
   - Até a Fase 3d, ele usava o interior do Learning (`TrainingReach`, `TrainingAudienceService` e `PlatformCourseEntity`).
5. **O treinamento pronto (`POST /api/admin/sipats/from-ready`) fica no Learning.** Ele cria o registro por `ITrainingDrafts`, de `Sipats.Contracts`, que roda o mesmo caso de uso da tela (`CreateSipatEvent`).

## Consequências

- O operador e a empresa não veem mudança: as rotas, as respostas e os códigos de erro são os mesmos.
- A linha do treinamento no banco é uma só para os dois módulos. As consultas do Learning a leem e conhecem a situação dela (`SipatEventStatus`): é o único cruzamento que o `ModuleDependencyTests` aceita.
- O público (`SipatEventTargets`) é do Learning. O Sipats só o grava ao criar, na mesma transação do treinamento (item 3).

## Alternativas

- **Trazer o plano e o público para o Sipats agora.** São 632 + 149 linhas que dependem do catálogo, dos jogos e da distribuição. Isso arrastaria metade do Learning para a Fase 3a.
- **Criar no `Sipats.Application` portas para o Learning.** A regra de público e alcance também é usada por outras rotas do Learning. A porta deve nascer do lado do Learning, na Fase 3d, para servir a todos.

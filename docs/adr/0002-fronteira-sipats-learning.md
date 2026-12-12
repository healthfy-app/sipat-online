# ADR 0002 — Fronteira entre Sipats e Learning

- **Situação:** aceito em 09/12/2026, na Fase 3a da refatoração.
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
   - Casos de uso em `Sipats.Application`: `CreateSipatEvent`, `UpdateSipatEvent`, `PublishSipatEvent`, `CancelSipatEvent`, `ReactivateSipatEvent`, `ListSipatEvents` e `GetSipatEvent`.
   - A porta é `ISipatEventStore`.
2. **Learning é dono do que o treinamento mostra e de quem o vê:** o plano por dia, os vídeos e os jogos, o conteúdo, o público depois de criado e o alcance do coordenador. Tudo isso sai do `SipatOnline.Infrastructure` para o módulo Learning na Fase 3d, como está no mapa de classes.
3. **Na criação, o público e o conteúdo vão junto com o treinamento.** `ISipatEventStore.AddAsync` recebe o público e grava as três coisas numa transação só. Assim, um treinamento nunca existe sem conteúdo nem fica "para todo mundo" por acidente.
4. **Até a Fase 3d, a implementação EF do Sipats usa o interior do Learning.**
   - Usa `TrainingReach`, `TrainingAudienceService` e `PlatformCourseEntity`, que ainda moram no `SipatOnline.Infrastructure`.
   - Só o `Sipats.Infrastructure` faz isso. O `Sipats.Application` e o `Sipats.Endpoints` não conhecem o Learning; o `ModuleDependencyTests` confere.
   - Na Fase 3d, o Learning publica um contrato (`Learning.Contracts`) com o alcance, o público e o conteúdo do treinamento, e o `EfSipatEventStore` passa a usá-lo (regra P8).
5. **O treinamento pronto (`POST /api/admin/sipats/from-ready`) fica no Learning.** Ele cria o registro pelo caso de uso `CreateSipatEvent` (`IUseCase<SipatEventDataRequest, SipatEvent>`), sem porta nova.

## Consequências

- O operador e a empresa não veem mudança: as rotas, as respostas e os códigos de erro são os mesmos.
- `TrainingAudienceService.Rows`, `Tidy` e `CheckAsync` passaram de `internal` a `public` até a Fase 3d.
- Se a Fase 3d não acontecer, a regra P8 fica pela metade no `Sipats.Infrastructure`, e só nele.

## Alternativas

- **Trazer o plano e o público para o Sipats agora.** São 632 + 149 linhas que dependem do catálogo, dos jogos e da distribuição. Isso arrastaria metade do Learning para a Fase 3a.
- **Criar no `Sipats.Application` portas para o Learning.** A regra de público e alcance também é usada por outras rotas do Learning. A porta deve nascer do lado do Learning, na Fase 3d, para servir a todos.

# Fase 2 — Empresa isolada por padrão — Plano

> **Para agentes:** executado inline (superpowers:executing-plans). Por pedido do usuário, o código foi escrito sem rodar build nem testes por tarefa; tudo roda uma vez no fim.

**Objetivo:** toda consulta de uma requisição de empresa vê só as linhas dessa empresa (e as da plataforma), sem depender do filtro escrito à mão.

**Arquitetura:** filtro global nomeado `Tenant` do EF Core 10, posto por `CompanyFilter` em toda tabela com coluna de empresa. O `PlatformDbContext` lê a empresa do `ITenantContext` a cada consulta. Sem empresa (operação, segundo plano), não há filtro. `AcrossCompanies()` desliga o filtro só numa lista fechada.

**Stack:** .NET 10, EF Core 10.0.13 (`HasQueryFilter(string, LambdaExpression)`, `IgnoreQueryFilters(IReadOnlyCollection<string>)`), Npgsql, xUnit, Testcontainers.

**Spec:** `docs/superpowers/specs/2026-12-09-refatoracao-solid-design.md` (seção 9, Fase 2; regra P5).

## Restrições globais

- Nenhuma tela diferente; o contrato das rotas não muda.
- Os filtros escritos à mão ficam (saem na Fase 3); a trava `tenant-filters` liga aqui.
- As tabelas do Identity ficam de fora no começo.

## Foco da revisão

1. Uma consulta de empresa que precisa das linhas das outras de propósito e ficou fora da lista fechada:
   - uma lista do que é privado das outras;
   - uma chave única na plataforma toda;
   - um cache comum.

   Ali, o privado de uma empresa apareceria para outra, ou um índice único daria 500.
2. O filtro lido com a empresa errada. O modelo é montado uma vez e reaproveitado, e cada contexto precisa ler a empresa da própria requisição.
3. O trabalho em segundo plano e a operação, que não têm empresa, precisam ver todas as linhas.
4. Uma tabela filha lida direto por um id de outra empresa (legendas ou miniaturas de um vídeo interno alheio) não é barrada pelo filtro.
5. O custo do `TenantId IS NULL OR TenantId = @p` nas tabelas de coluna opcional (catálogo, player).

---

### Tarefa 1: O filtro

- Criar `src/Infrastructure/SipatOnline.Infrastructure/CompanyFilter.cs`:
  - `Name = "Tenant"`, `Columns`, `LeftOut` (só `PlatformIdentityUser`) e `Column(IReadOnlyEntityType)`;
  - `Apply(ModelBuilder, PlatformDbContext)`;
  - `AcrossCompanies<T>(this IQueryable<T>)`.
- `PlatformDbContext(DbContextOptions<PlatformDbContext>, ITenantContext? tenantContext = null)`:
  - `internal Guid? CurrentCompanyId`;
  - chama `CompanyFilter.Apply` no fim do `OnModelCreating`.
- Em `AddDbContext`, ignorar o aviso `PossibleIncorrectRequiredNavigationWithQueryFilterInteractionWarning`: as filhas sem coluna são alcançadas pelo pai.
- Teste: `tests/SipatOnline.IntegrationTests/Platform/CompanyFilterTests.cs`.
  - Sem Docker: tabela a tabela, o filtro existe; cada tabela sem coluna diz por quê; cada filtro vira SQL com e sem empresa.
  - Com Docker: a empresa vê o que é dela e o da plataforma, a operação vê todas e `FindAsync` de um id alheio devolve null.

### Tarefa 2: A lista fechada

- `AcrossCompanies()` em 9 consultas de 7 arquivos:

  | Arquivo | Consultas |
  | --- | --- |
  | `TenantPlanService` | 3 |
  | `SipatPlanService` | 2 |
  | `TrainingEditorEndpoints` | 1 |
  | `SignupLinkService` | 1 |
  | `EfPlaybackQualityStore` | 1 |
  | `GameRanking` | 1 |

- Teste: `tests/SipatOnline.ArchitectureTests/CompanyFilterExceptionsTests.cs`. A lista é exata, e `IgnoreQueryFilters(` só aparece em `CompanyFilter.cs`.

### Tarefa 3: A trava dos filtros à mão

- `CodeHygieneRules.TenantFilters()`.
- `Company_filters_written_by_hand_do_not_grow`, com 43 linhas `tenant-filters` (183 filtros) no placar.
- `tenant-filters` sai do relatório.

### Tarefa 4: Documentos

- Spec: "Como ficou (Fase 2)" e o placar.
- Mapa de classes: o `CompanyFilter`.

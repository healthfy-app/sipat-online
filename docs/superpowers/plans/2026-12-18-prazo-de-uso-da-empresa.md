# Prazo de uso da empresa — plano de construção

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** cada empresa tem uma data "Aberta até". Depois dela, só os administradores entram, e só para ler e baixar. Treinamento que terminou fica congelado. A operação e a compra pelo site movem a data, e a renovação sempre reabre a mesma empresa.

**Architecture:**
- A regra mora num tipo de domínio só, `CompanyAccess`, em BuildingBlocks.Domain, e é lida por pedido por `ICompanyAccessReader`, com cache curto como o do endereço.
- Três portas aplicam a regra:
  - um middleware para a empresa encerrada;
  - um serviço `TrainingWindow`, chamado pelos três pontos por onde passa toda alteração de treinamento (`ManagedSipatEvents`, `ProgramAccess` e o `AuthorizeAsync` do editor);
  - os filtros do lado do participante.
- O site ganha um pedido de renovação, ligado a uma empresa existente, que nunca liga nem desliga o `IsActive`.

**Tech Stack:** .NET 10, ASP.NET Core minimal APIs, EF Core + PostgreSQL (migração à mão), xUnit, Testcontainers (só no CI), React + TypeScript + Vite + Tailwind v4 + shadcn/ui, Vitest + Testing Library.

**Spec:** `docs/superpowers/specs/2026-12-18-prazo-de-uso-da-empresa-design.md`. Leia junto: as decisões e os textos exatos estão lá.

## Global Constraints

- **Brasília:** o dia vira à meia-noite de Brasília (`Brasilia.Offset`, UTC−3). `AccessUntil` é o **último dia aberto**, inclusive.
- **Sem prazo:** `AccessUntil = null` quer dizer sem prazo, e aí nada trava, nem o congelamento de treinamento.
- **Inativa:** `IsActive = false` continua respondendo 404 a tudo e vale acima do prazo.
- **Operação:** passa por todas as travas (`PlatformRoles.PlatformOperator`).
- **Códigos de recusa:**
  - `sipat.company_closed` (403), com a extensão `accessUntil` (`yyyy-MM-dd`);
  - `sipat.training_ended` (403);
  - `sipat.training_after_access` (409), para fim de treinamento depois do prazo.
- **Textos (pt-BR), exatamente:**
  - login e tela fechada: "A SIPAT da {empresa} terminou em {dd/MM/yyyy}."
  - faixa de encerrada: "SIPAT encerrada em {dd/MM/yyyy} · os relatórios e certificados ficam guardados aqui."
  - faixa dos 7 dias: "Sua SIPAT fica aberta até {dd/MM/yyyy}. Depois disso, os relatórios e certificados continuam aqui para você."
  - botão: "Fazer outra SIPAT".
- **Datas:** compra nova = dia em que a empresa **abre** + 30. Renovação = `max(hoje, AccessUntil) + 30`.
- **Dados reais:** nenhuma data, valor ou nome de cliente real em código, teste, migração ou commit. O repositório é público; os testes usam empresas inventadas (Aurora, Boreal, Cedro).
- **Arquitetura:** regra na Application, em casos de uso; Infrastructure só guarda e lê. Rodar o placar de arquitetura antes do PR.
- **Rotas novas:** rota nova sem login entra em `OpenDoorsTests`. Rota nova de escrita na empresa nasce travada pelo middleware; para liberar, ela entra na lista do middleware e no teste dele.
- **Commits:** um por melhoria, terminando com `Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>`.
- **Versão:** `VERSION` sobe de MINOR (de 1.60.0 para 1.61.0), com entrada nova em `src/Web/SipatOnline.Web/src/patchNotes/releases.ts`.
- **Testes nesta máquina:** a suíte .NET inteira e os testes de integração **não rodam aqui**. Rodar só os unitários filtrados (`--filter`); a integração fica para o CI.

## Review Focus

1. **Vídeo aberto e sessão aberta na virada:** quem está assistindo às 23:59 do último dia e manda posição às 00:00 recebe `sipat.company_closed`, e a tela mostra o aviso em vez de travar em erro. Tarefas 4 e 10.
2. **O operador "dentro" da empresa** (cabeçalho `X-Sipat-Company`) numa empresa encerrada não é barrado por nenhuma das três portas. Tarefas 4 e 5.
3. **Prazo posto no passado pela operação** ("encerrar já") com gente logada: o próximo pedido de colaborador é recusado. O cache não pode segurar a empresa aberta por mais de `HostCacheLifetime` (30 s). Tarefas 2 e 4.
4. **Renovação por boleto liberada e depois bloqueada ou devolvida:** a data volta à anterior, e o `IsActive` da empresa existente nunca muda. Tarefa 8.
5. **Treinamento cujo fim cai exatamente no `EndsAt` (meia-noite UTC do dia seguinte ao último dia)** está congelado a partir desse instante, e não um dia depois. Tarefas 1 e 5.

---

### Task 1: Regra de domínio `CompanyAccess`

**Files:**
- Create: `src/BuildingBlocks/Domain/SipatOnline.BuildingBlocks.Domain/CompanyAccess.cs`
- Modify: `src/BuildingBlocks/Domain/SipatOnline.BuildingBlocks.Domain/Brasilia.cs` (acrescentar `Today`)
- Modify: `src/Modules/Learning/Application/SipatOnline.Learning.Application/DayOpening.cs` (`Today` passa a chamar `Brasilia.Today`)
- Test: `tests/SipatOnline.Domain.UnitTests/CompanyAccessTests.cs`

**Interfaces:**
- Produces:
  - `public static DateOnly Brasilia.Today(TimeProvider clock)`
  - `public sealed record CompanyAccess(DateOnly? Until)` com:
    - `bool IsClosed(DateOnly today)`
    - `bool HasTerm`
    - `bool Freezes(DateTimeOffset endsAt, DateTimeOffset now)`
    - `bool AllowsEnd(DateTimeOffset endsAt)`
    - `static DateOnly FirstUntil(DateOnly openedOn)`
    - `static DateOnly RenewedUntil(DateOnly? current, DateOnly today)`
    - `const int Days = 30`
    - `static CompanyAccess Open { get; }` (sem prazo)

- [ ] **Step 1: Write the failing tests**

```csharp
[Fact] public void Open_until_the_last_day_inclusive() =>
    Assert.False(new CompanyAccess(new DateOnly(2027, 1, 15)).IsClosed(new DateOnly(2027, 1, 15)));
[Fact] public void Closed_the_day_after() =>
    Assert.True(new CompanyAccess(new DateOnly(2027, 1, 15)).IsClosed(new DateOnly(2027, 1, 16)));
[Fact] public void No_term_never_closes() => Assert.False(CompanyAccess.Open.IsClosed(new DateOnly(2099, 1, 1)));
[Fact] public void First_term_is_thirty_days() =>
    Assert.Equal(new DateOnly(2027, 2, 14), CompanyAccess.FirstUntil(new DateOnly(2027, 1, 15)));
[Fact] public void Renewal_of_a_closed_company_counts_from_today() =>
    Assert.Equal(new DateOnly(2027, 4, 1), CompanyAccess.RenewedUntil(new DateOnly(2027, 1, 15), new DateOnly(2027, 3, 2)));
[Fact] public void Renewal_of_an_open_company_adds_to_its_date() =>
    Assert.Equal(new DateOnly(2027, 2, 14), CompanyAccess.RenewedUntil(new DateOnly(2027, 1, 15), new DateOnly(2027, 1, 10)));
[Fact] public void Renewal_without_term_counts_from_today() =>
    Assert.Equal(new DateOnly(2027, 2, 9), CompanyAccess.RenewedUntil(null, new DateOnly(2027, 1, 10)));
[Fact] public void Ended_training_freezes_only_with_a_term()
{
    var end = new DateTimeOffset(2027, 1, 12, 0, 0, 0, TimeSpan.Zero);
    Assert.True(new CompanyAccess(new DateOnly(2027, 2, 1)).Freezes(end, end));
    Assert.False(new CompanyAccess(new DateOnly(2027, 2, 1)).Freezes(end, end.AddTicks(-1)));
    Assert.False(CompanyAccess.Open.Freezes(end, end.AddDays(400)));
}
[Fact] public void A_training_may_end_on_the_day_after_the_last_open_day_at_utc_midnight()
{
    var access = new CompanyAccess(new DateOnly(2027, 1, 15));
    Assert.True(access.AllowsEnd(new DateTimeOffset(2027, 1, 16, 0, 0, 0, TimeSpan.Zero)));
    Assert.False(access.AllowsEnd(new DateTimeOffset(2027, 1, 17, 0, 0, 0, TimeSpan.Zero)));
    Assert.True(CompanyAccess.Open.AllowsEnd(DateTimeOffset.MaxValue));
}
[Fact] public void Brasilia_today_turns_at_three_utc()
{
    var clock = new FakeTimeProvider(new DateTimeOffset(2027, 1, 16, 2, 59, 0, TimeSpan.Zero));
    Assert.Equal(new DateOnly(2027, 1, 15), Brasilia.Today(clock));
}
```

`AllowsEnd`: o `EndsAt` de um treinamento é "último dia + 1, à meia-noite UTC" (`ProgramSaving`). Então um fim permitido é `EndsAt <= Until.AddDays(1)` à meia-noite UTC.

- [ ] **Step 2: Run them and see them fail**

Run: `dotnet test tests/SipatOnline.Domain.UnitTests --filter "FullyQualifiedName~CompanyAccessTests"`
Expected: FAIL (CompanyAccess não existe)

- [ ] **Step 3: Implement `CompanyAccess` and `Brasilia.Today`**

`DayOpening.Today` passa a delegar para `Brasilia.Today`, sem mudar o comportamento.

- [ ] **Step 4: Run them and see them pass**

Run: `dotnet test tests/SipatOnline.Domain.UnitTests --filter "FullyQualifiedName~CompanyAccessTests|FullyQualifiedName~DayOpening"`
Expected: PASS

- [ ] **Step 5: Commit** — `feat(prazo): the rule of a company's time of use, in one place`

---

### Task 2: Data on the company, read per request with a short cache

**Files:**
- Modify:
  - `src/Infrastructure/SipatOnline.Infrastructure/Tenancy/TenantEntity.cs`: `public DateOnly? AccessUntil { get; set; }`
  - `src/Infrastructure/SipatOnline.Infrastructure/Tenancy/TenantEntityConfiguration.cs`: coluna `AccessUntil`, `date`, aceita nulo
- Create:
  - `src/Infrastructure/SipatOnline.Infrastructure/Migrations/20270124100000_AddCompanyAccessUntil.cs` e o `.Designer.cs`; atualizar `PlatformDbContextModelSnapshot.cs`
  - `src/BuildingBlocks/Application/SipatOnline.BuildingBlocks.Application/Plans/ICompanyAccessReader.cs`
  - `src/Modules/Tenancy/Infrastructure/SipatOnline.Tenancy.Infrastructure/Persistence/EfCompanyAccessReader.cs`
  - `src/Modules/Tenancy/Infrastructure/SipatOnline.Tenancy.Infrastructure/CompanyAccessCache.cs`
- Modify:
  - `src/Modules/Tenancy/Application/SipatOnline.Tenancy.Application/Companies/CompanySettings.cs`: novo parâmetro no fim, `DateOnly? AccessUntil = null`
  - `src/Modules/Tenancy/Infrastructure/SipatOnline.Tenancy.Infrastructure/Persistence/EfCompanySettingsStore.cs`: lê e grava; data mudada → `CompanyAccessCache.Forget(id)`
  - o registro de DI do módulo Tenancy, no mesmo lugar em que `EfCompanyPlans` é registrado
  - `tests/SipatOnline.Application.UnitTests/Tenancy/Fakes/FakeCompanySettingsStore.cs`
- Test: `tests/SipatOnline.IntegrationTests/Tenancy/Companies/CompanyAccessReaderTests.cs`

**Interfaces:**
- Consumes: `CompanyAccess` (Task 1).
- Produces:
  - `ICompanyAccessReader`:
    - `Task<CompanyAccess> GetAsync(Guid tenantId, CancellationToken ct)`
    - `Task<CompanyAccess> CurrentAsync(CancellationToken ct)` (empresa do pedido; sem empresa → `CompanyAccess.Open`)
  - `CompanyAccessCache.Forget(Guid tenantId)`
  - `CompanySettings.AccessUntil`

- [ ] **Step 1: Write the failing integration test**

`Reads_the_saved_date_and_forgets_it_when_it_changes`: salva `AccessUntil = 2027-01-15` pela store; `GetAsync` devolve essa data; salva `null`; `GetAsync` devolve `CompanyAccess.Open` na hora, sem esperar o cache.

- [ ] **Step 2: Write the migration by hand**

Faça como as anteriores (ver a memória "checar snapshot do EF": `dotnet ef` está bloqueado nesta máquina). `AddColumn<DateOnly>("AccessUntil", schema: "tenancy", table: "Tenants", type: "date", nullable: true)`. Depois confira o snapshot com o console do scratchpad (`HasPendingModelChanges` = false).

- [ ] **Step 3: Implement**

- Reader e cache seguem o `TenantHostCache`: `ConcurrentDictionary`, validade `TenancyOptions.HostCacheLifetime`, relógio `TimeProvider`.
- `CurrentAsync` usa `ITenantContext.CurrentTenantId`.

- [ ] **Step 4: Build**

Run: `dotnet build SipatOnline.slnx`
Expected: Build succeeded. O teste de integração roda no CI.

- [ ] **Step 5: Commit** — `feat(prazo): a company keeps the last day it is open`

---

### Task 3: A operação põe a data (criar empresa e "Prazo de uso")

**Files:**
- Create:
  - `src/Modules/Tenancy/Application/SipatOnline.Tenancy.Application/Companies/ChangeCompanyAccess.cs`
  - `src/Modules/Tenancy/Application/SipatOnline.Tenancy.Application/Companies/ChangeCompanyAccessCommand.cs`
  - `src/Modules/Tenancy/Endpoints/SipatOnline.Tenancy.Endpoints/Platform/ChangeCompanyAccessRequest.cs`
- Modify:
  - `src/Modules/Tenancy/Endpoints/SipatOnline.Tenancy.Endpoints/Platform/PlatformCompanyEndpoints.cs`: rota `PUT /api/platform/companies/{id}/access`
  - `src/Modules/Tenancy/Application/SipatOnline.Tenancy.Application/Companies/CreateCompany.cs` e o seu command/request: `DateOnly? AccessUntil`
  - `src/Modules/Identity/Application/SipatOnline.Identity.Application/Users/PlatformCompanyOverview.cs` e a consulta que o preenche: campo `AccessUntil`
- Test:
  - `tests/SipatOnline.Application.UnitTests/Tenancy/Companies/ChangeCompanyAccessTests.cs`
  - `tests/SipatOnline.Application.UnitTests/Tenancy/Companies/CreateCompanyTests.cs` (acrescentar casos)

**Interfaces:**
- Consumes: `ICompanySettingsStore` e `CompanySettings.AccessUntil` (Task 2); `IAuditTrail`.
- Produces:
  - `ChangeCompanyAccessCommand(Guid CompanyId, DateOnly? AccessUntil, string? Reason)` → `Result<CompanySettings>`
  - auditoria `"tenant.access_until"`
  - `PlatformCompanyOverview.AccessUntil` (`DateOnly?`, JSON `accessUntil`)

- [ ] **Step 1: Write the failing tests**
  - `Saves_the_date_and_audits_before_and_after`: o detalhe da auditoria contém `"2027-01-15→2027-02-14"`, o motivo e o ator `operation`.
  - `Clears_the_date`
  - `Reason_longer_than_200_is_refused`
  - `Unknown_company_is_not_found`
  - `CreateCompany_keeps_the_date_it_was_given`
  - `CreateCompany_without_date_has_no_term`

  A tela é que preenche hoje + 30. O servidor não inventa data.

- [ ] **Step 2: Run them and see them fail**

Run: `dotnet test tests/SipatOnline.Application.UnitTests --filter "FullyQualifiedName~ChangeCompanyAccess|FullyQualifiedName~CreateCompanyTests"`

- [ ] **Step 3: Implement the use case, the route and the overview field**

A rota fica no grupo `ManagePlatform`, como `/status`.

- [ ] **Step 4: Run them and see them pass** (mesmo comando)

- [ ] **Step 5: Commit** — `feat(prazo): the operation sets, changes and clears a company's last day`

---

### Task 4: Empresa encerrada — a porta única

**Files:**
- Create:
  - `src/Api/SipatOnline.Api/ClosedCompanyMiddleware.cs`
  - `src/BuildingBlocks/Endpoints/SipatOnline.BuildingBlocks.Endpoints/ClosedCompany.cs`: código, `Refused(DateOnly until, string company)` e lista de liberadas
- Modify:
  - `src/Api/SipatOnline.Api/Program.cs`: `app.UseMiddleware<ClosedCompanyMiddleware>()` logo depois de `TenantAuthorizationMiddleware`
  - `src/Modules/Identity/Application/SipatOnline.Identity.Application/Sessions/SignIn.cs`
  - `src/Modules/Identity/Application/SipatOnline.Identity.Application/IdentityErrors.cs`: `CompanyClosed`
  - `src/Api/SipatOnline.Api/Endpoints/SipatPlanEndpoints.cs` (`/capabilities`): `accessUntil`, `closed`
- Test:
  - `tests/SipatOnline.IntegrationTests/Tenancy/Companies/`
  - `tests/SipatOnline.Application.UnitTests/Identity/SignInClosedCompanyTests.cs`

**Interfaces:**
- Consumes: `ICompanyAccessReader.CurrentAsync` (Task 2); `Brasilia.Today` (Task 1).
- Produces:
  - recusa 403 `{ code: "sipat.company_closed", accessUntil: "yyyy-MM-dd", company: "<nome>" }`
  - `IdentityErrors.CompanyClosed(DateOnly until, string company)`, com o código `sipat.company_closed`
  - `/api/admin/capabilities` ganha `accessUntil` (string ou null) e `closed` (bool)

**Regras do middleware:** só age quando há empresa no pedido, a empresa está encerrada e quem chama não é `PlatformOperator`.
- Caminho fora de `/api`: segue (a página do portal carrega).
- Sem sessão: segue (o login decide no `SignIn`), **menos** o autocadastro e os convites: `POST /api/signup/open`, `POST /api/signup/register` e `GET /api/signup/available` respondem 403 `sipat.company_closed`.
- Com sessão e sem `ClientAdmin`: 403, menos `POST /api/identity/logout` e `GET /api/identity/antiforgery`.
- `ClientAdmin`:
  - leituras (GET, HEAD, OPTIONS) seguem, **menos** as do participante: `/api/learning/tracks*` e `/api/learning/...` de reprodução;
  - escritas: 403, menos a lista de liberadas `POST /api/identity/logout`, `POST /api/chat/messages`, `POST /api/chat/read` e `POST /api/admin/renewals` (Task 8).

- [ ] **Step 1: Write the failing tests**

Integração (`ClosedCompanyTests`), empresa "Aurora" com `AccessUntil` ontem:
- `Collaborator_session_is_refused_with_the_date`: `GET /api/identity/session` → 403, `code` e `accessUntil` certos.
- `Coordinator_is_refused_like_a_collaborator`
- `Administrator_reads_overview_certificates_and_zip`: `GET /api/learning/participation` 200; a rota de certificados 200.
- `Administrator_writes_are_refused`: `POST /api/admin/sipats` → 403 `sipat.company_closed`.
- `Administrator_cannot_play_videos`: `POST /api/learning/tracks/{id}/lessons/{id}/playback` → 403.
- `Administrator_may_log_out_and_chat`
- `Operator_inside_the_company_passes`: cabeçalho `X-Sipat-Company`, `POST /api/admin/sipats` não é 403 `company_closed`.
- `Signup_and_invites_stop`: `POST /api/signup/register` sem sessão → 403 `sipat.company_closed`.
- `Company_without_term_is_untouched`
- `Inactive_company_is_still_not_found`
- `Every_company_write_route_is_refused_when_closed`: percorre o `EndpointDataSource` como o `OpenDoorsTests`. Toda rota de escrita sob `/api/admin`, `/api/learning`, `/api/chat`, `/api/profile` e `/api/signup` tem que ser recusada para um administrador de empresa encerrada, menos as liberadas, escritas no próprio teste com o motivo.

Unitário (`SignInClosedCompanyTests`):
- `Wrong_password_hears_the_usual_refusal`
- `Collaborator_with_right_password_hears_the_company_is_closed_and_no_session_stays_open`
- `Administrator_signs_in`

- [ ] **Step 2: Run the unit tests and see them fail**

Run: `dotnet test tests/SipatOnline.Application.UnitTests --filter "FullyQualifiedName~SignInClosedCompany"`

- [ ] **Step 3: Implement**

- Middleware: mesmo teste de "é escrita" do `ApiAntiforgeryMiddleware`, extraído para um método estático compartilhado, sem copiar o código.
- `SignIn`: depois de `PasswordOpensAsync` dar certo, se a empresa está encerrada e a conta não é `ClientAdmin`, chama `sessions.SignOutAsync` e devolve `CompanyClosed`. Isso precisa de `ICompanyAccessReader` e de saber o papel da conta (`IUserSignInService` ou `ISessionQueries`, o que já informar os papéis).

- [ ] **Step 4: Run the unit tests and see them pass** (mesmo comando)

- [ ] **Step 5: Commit** — `feat(prazo): a closed company lets only its administrators in, to read`

---

### Task 5: Treinamento — fim até o prazo, e congelado depois de terminar

**Files:**
- Create:
  - `src/BuildingBlocks/Application/SipatOnline.BuildingBlocks.Application/Plans/TrainingWindow.cs`
  - `src/BuildingBlocks/Application/SipatOnline.BuildingBlocks.Application/Plans/TrainingWindowErrors.cs`
- Modify:
  - `src/Modules/Sipats/Application/SipatOnline.Sipats.Application/Sipats/ManagedSipatEvents.cs`: em `ChangeAsync`, antes do `change`, `RefuseChangeAsync(found.EndsAt)`; depois do `change`, `RefuseEndAsync(changed.EndsAt)`
  - `src/Modules/Sipats/Application/SipatOnline.Sipats.Application/Sipats/CreateSipatEvent.cs`: `RefuseEndAsync`
  - `src/Modules/Learning/Application/SipatOnline.Learning.Application/Programs/ProgramAccess.cs`: com `changes: true`, `RefuseChangeAsync` sobre o fim do treinamento
  - `src/Modules/Learning/Application/SipatOnline.Learning.Application/Programs/ProgramSaving.cs`: `RefuseEndAsync` sobre o fim calculado, antes de `SetPeriod`
  - `src/Infrastructure/SipatOnline.Infrastructure/Learning/TrainingAudienceService.cs`: o mesmo `RefuseChangeAsync`
  - `src/Api/SipatOnline.Api/Endpoints/TrainingEditorEndpoints.cs`: em `AuthorizeAsync`, para toda necessidade diferente de `TrainingNeed.View`, `RefuseChangeAsync(sipat.EndsAt)`
  - o caso de uso de `POST /api/admin/sipats/from-ready` e o de `.../plan/launch`: `RefuseEndAsync`
- Test:
  - `tests/SipatOnline.Application.UnitTests/Plans/TrainingWindowTests.cs`
  - `tests/SipatOnline.IntegrationTests/Sipats/TrainingWindowApiTests.cs`

**Interfaces:**
- Consumes: `ICompanyAccessReader` (Task 2), `ICurrentActor`, `TimeProvider`, `CompanyAccess.Freezes` e `CompanyAccess.AllowsEnd` (Task 1).
- Produces:
  - `TrainingWindow`:
    - `Task<DomainError?> RefuseChangeAsync(DateTimeOffset endsAt, CancellationToken ct)` (`sipat.training_ended`, Forbidden)
    - `Task<DomainError?> RefuseEndAsync(DateTimeOffset endsAt, CancellationToken ct)` (`sipat.training_after_access`, Conflict, com a data na mensagem: "O treinamento precisa terminar até {dd/MM/yyyy}, o último dia da SIPAT da empresa.")
  - o operador sempre recebe `null` das duas.

Duplicar (`plan/copy-from`) consulta o treinamento de **destino**, não o de origem: copiar de um treinamento terminado continua valendo.

- [ ] **Step 1: Write the failing tests**

Unitário:
- `Operator_is_never_refused`
- `No_term_never_refuses`
- `Ended_training_is_refused_for_the_company`
- `Running_training_is_not_refused`
- `End_after_the_term_is_refused_with_the_date`

Integração, empresa "Boreal" com prazo daqui a 10 dias e um treinamento que terminou ontem:
- `PUT /api/admin/sipats/{id}` → 403 `sipat.training_ended`;
- `POST .../reactivate` → 403;
- `DELETE /api/admin/sipats/{id}` → 403;
- `PUT /api/admin/training-editor/courses/{courseId}/cover` → 403;
- `POST .../plan/copy-from/{endedId}` para um treinamento novo → 200;
- criar treinamento terminando depois do prazo → 409 `sipat.training_after_access`;
- operador → passa;
- empresa sem prazo → tudo como hoje.

- [ ] **Step 2: Run the unit tests and see them fail**

Run: `dotnet test tests/SipatOnline.Application.UnitTests --filter "FullyQualifiedName~TrainingWindowTests"`

- [ ] **Step 3: Implement `TrainingWindow` and call it at the points listed**

Cada ponto que recebe o erro devolve o `Result` de falha, mapeado para Problem com `code`, igual aos erros existentes do módulo.

- [ ] **Step 4: Run the unit tests and see them pass; build**

Run: `dotnet test tests/SipatOnline.Application.UnitTests --filter "FullyQualifiedName~TrainingWindowTests" && dotnet build SipatOnline.slnx`

- [ ] **Step 5: Commit** — `feat(prazo): an ended training stays as it was, and none runs past the company's last day`

---

### Task 6: Participante — treinamento terminado sai do alcance

**Files:**
- Modify:
  - `src/Infrastructure/SipatOnline.Infrastructure/Learning/EfLessonMediaStore.cs` (`FindAssignedCatalogMediaAsync`)
  - a consulta de `GET /api/learning/tracks` e `GET /api/learning/tracks/{trackId}` (seguir a partir de `LearningEndpoints.cs:159` e `:205`)
  - os casos de uso de `PUT .../position` e `POST .../ranges` (`LearningEndpoints.cs:227`, `:241`)
  - o de `PUT .../activities/{activityId}/outcome` (`LearningEngagementEndpoints.cs:47`)
- Test: `tests/SipatOnline.IntegrationTests/Learning/Participation/EndedTrainingLearnerTests.cs`

**Interfaces:**
- Consumes: `ICompanyAccessReader`, `CompanyAccess.Freezes` (Task 1). A trilha chega ao treinamento por `LearningTracks` → `SipatEvents` (o `EndsAt`), pelo mesmo caminho que o `DistributionPeople` já usa.
- Produces:
  - a lista de trilhas não traz trilha de treinamento congelado;
  - abrir, reproduzir e gravar progresso de uma trilha congelada → 403 `sipat.training_ended`.

- [ ] **Step 1: Write the failing integration test**

Empresa "Cedro" com prazo e treinamento terminado ontem; o colaborador designado:
- não vê a trilha em `GET /api/learning/tracks`;
- `GET /api/learning/tracks/{id}` → 403;
- `POST .../playback` → 403;
- `PUT .../position` → 403.

Na mesma empresa sem prazo, tudo responde como hoje.

- [ ] **Step 2: Implement**

- O filtro vai na consulta, com o "agora" vindo do `TimeProvider`.
- O prazo da empresa é lido uma vez por pedido (`CurrentAsync`); a consulta recebe `bool frozenApplies` e `DateTimeOffset now`.
- Sem prazo, a consulta é a mesma de hoje.

- [ ] **Step 3: Build**

Run: `dotnet build SipatOnline.slnx`. A integração roda no CI.

- [ ] **Step 4: Commit** — `feat(prazo): an ended training leaves the participants' reach`

---

### Task 7: Compra nova pelo site põe a data quando a empresa abre

**Files:**
- Modify:
  - `src/Modules/Tenancy/Application/SipatOnline.Tenancy.Application/Orders/SiteCompanyOpener.cs`: se `order.IsLetIn`, grava `AccessUntil = FirstUntil(Brasilia.Today(clock))`
  - `src/Modules/Tenancy/Application/SipatOnline.Tenancy.Application/Entries/EntryDoor.cs` (`TurnAsync`): ao ligar uma empresa que ainda não tem data **e** veio de pedido **não** de renovação, grava `FirstUntil(hoje)`; ao desligar, não mexe na data
  - `src/Modules/Tenancy/Application/SipatOnline.Tenancy.Application/Orders/OrderWords.cs`: o e-mail de acesso diz "Sua SIPAT fica aberta até {dd/MM/yyyy}"
- Test:
  - `tests/SipatOnline.Application.UnitTests/Tenancy/Orders/SiteCompanyOpenerAccessTests.cs`
  - os testes do `EntryDoor` (acrescentar)

**Interfaces:**
- Consumes: `CompanyAccess.FirstUntil`, `Brasilia.Today` (Task 1); `CompanySettings.AccessUntil` (Task 2).
- Produces: auditoria `"tenant.access_until"` com o ator `site` e a origem `compra`.

- [ ] **Step 1: Write the failing tests**
  - `Paid_order_opens_with_thirty_days`: aberta em 2027-01-15 → 2027-02-14.
  - `Boleto_waiting_opens_without_date`
  - `Entry_allowed_later_starts_the_thirty_days_then`
  - `Turning_off_keeps_the_date`
  - `Turning_on_again_keeps_an_existing_date`

- [ ] **Step 2: Run them and see them fail**

Run: `dotnet test tests/SipatOnline.Application.UnitTests --filter "FullyQualifiedName~SiteCompanyOpenerAccess|FullyQualifiedName~EntryDoor"`

- [ ] **Step 3: Implement**

- [ ] **Step 4: Run them and see them pass** (mesmo comando)

- [ ] **Step 5: Commit** — `feat(prazo): a company bought on the site opens for 30 days`

---

### Task 8: Renovação — bilhete, pedido, pagamento, volta da data

**Files:**
- Modify:
  - `src/Modules/Tenancy/Application/SipatOnline.Tenancy.Application/Orders/SiteOrder.cs`: `Guid? RenewsCompanyId = null`, `DateOnly? PreviousAccessUntil = null`, `bool IsRenewal => RenewsCompanyId is not null`
  - a entidade e a configuração EF do pedido, com migração `20270124110000_AddSiteOrderRenewal.cs` (duas colunas que aceitam nulo)
- Create:
  - `src/Modules/Tenancy/Application/SipatOnline.Tenancy.Application/Orders/RenewalTickets.cs`: Data Protection, finalidade `"sipat.renewal"`, validade de 2 h
  - `src/Modules/Tenancy/Application/SipatOnline.Tenancy.Application/Orders/IssueRenewalTicket.cs`
  - `src/Modules/Tenancy/Application/SipatOnline.Tenancy.Application/Orders/RenewalAccess.cs`
- Modify:
  - `PlaceSiteOrder.cs`: comando ganha `string? RenewalTicket`. Com bilhete válido, `RenewsCompanyId` = empresa do bilhete, não confere `KeyTaken`, e o `Buyer.Key` é o endereço da empresa. Bilhete inválido → `SiteOrderErrors.RenewalInvalid`.
  - `PaidOrder.cs`: pedido de renovação → `RenewalAccess.ApplyAsync`, em vez da porta Waiting → Allowed que liga empresa.
  - `EntryDoor.cs`: pedido de renovação **nunca** chama `TurnAsync`. Allowed → `RenewalAccess.ApplyAsync`; Blocked ou devolvido → `RenewalAccess.RevertAsync`.
  - os fluxos de devolução (`SettlePayment` com Refunded): renovação → `RevertAsync`.
  - `ActivateSiteOrder.cs`: pedido de renovação → `SiteOrderErrors.AlreadyUsed`, porque não há senha a criar.
  - `SiteOrderEndpoints.cs`: `POST /api/admin/renewals` (grupo `ManageCompany`; emite o bilhete e devolve `{ url }` para `https://{site}/contratar?renovar={ticket}`) e `POST /api/site/orders/renewal` (anônima, lê o bilhete e devolve empresa, endereço e último comprador, para preencher o checkout).
  - `OpenDoorsTests.cs`: `"POST /api/site/orders/renewal"`, com o motivo.
- Test:
  - `tests/SipatOnline.Application.UnitTests/Tenancy/Orders/`
  - `tests/SipatOnline.IntegrationTests/Tenancy/Orders/RenewalApiTests.cs`

**Interfaces:**
- Consumes: `CompanyAccess.RenewedUntil` (Task 1); `ICompanySettingsStore` (Task 2); `ClosedCompany` (Task 4), com a rota `POST /api/admin/renewals` na lista de liberadas.
- Produces:
  - `RenewalAccess.ApplyAsync(SiteOrder order, string actor, CancellationToken ct)`: grava `PreviousAccessUntil` no pedido, data `RenewedUntil`, plano = `order.Plan`, limite = `order.People`, e a auditoria. É idempotente: aplicar duas vezes não soma 60 dias.
  - `RenewalAccess.RevertAsync(SiteOrder order, string actor, CancellationToken ct)`: volta a `PreviousAccessUntil` e o plano e limite anteriores, guardados no pedido. Se o plano e o limite anteriores não estiverem guardados, guarde-os também (`PreviousPlan`, `PreviousPeople` no mesmo record e na mesma migração).
  - `RenewalTickets.Issue(Guid companyId)` e `RenewalTickets.Read(string? ticket) → Guid?`

- [ ] **Step 1: Write the failing unit tests**
  - `Paid_renewal_of_a_closed_company_reopens_for_thirty_days_from_today`
  - `Paid_renewal_of_an_open_company_adds_thirty_days`
  - `Renewal_takes_plan_and_people_of_the_new_order`
  - `Applying_twice_adds_once`
  - `Blocked_renewal_goes_back_to_the_previous_date_plan_and_people`
  - `Refunded_renewal_goes_back`
  - `Renewal_never_turns_the_company_off_or_on`
  - `Ticket_of_another_purpose_or_expired_is_refused`
  - `Renewal_order_cannot_be_activated`

- [ ] **Step 2: Run them and see them fail**

Run: `dotnet test tests/SipatOnline.Application.UnitTests --filter "FullyQualifiedName~RenewalTests"`

- [ ] **Step 3: Implement** (migração à mão e conferência do snapshot, como na Task 2)

- [ ] **Step 4: Run them and see them pass; build**

Integração no CI: bilhete do administrador → pedido → pagamento simulado (gateway fake dos testes atuais) → a mesma empresa abre por 30 dias e nenhum tenant novo existe.

- [ ] **Step 5: Commit** — `feat(prazo): another SIPAT bought from the panel reopens the same company`

---

### Task 9: CNPJ de cliente no checkout comum e "Juntar à empresa"

**Files:**
- Modify:
  - `PlaceSiteOrder.cs`: nada. O aviso é uma consulta à parte.
  - `SiteOrderEndpoints.cs`: `POST /api/site/orders/known-company` (anônima, recebe `{ cnpj }` e devolve só `{ known: bool }`, sem nome nem endereço; limite de uso como as rotas do site) e entrada em `OpenDoorsTests`
  - `src/Modules/Tenancy/Endpoints/SipatOnline.Tenancy.Endpoints/Entries/EntryEndpoints.cs`: `POST /api/platform/entries/{orderId}/join/{companyId}`
- Create: `src/Modules/Tenancy/Application/SipatOnline.Tenancy.Application/Entries/JoinOrderToCompany.cs`
- Modify:
  - a consulta da lista de Pendentes: cada pedido traz `knownCompany: { id, name } | null`, pela comparação do CNPJ do comprador com o dos pedidos anteriores ligados a empresas e com o CNPJ da empresa, se a empresa guardar um
  - a busca da empresa existente; ver `CompanySettings`/`TenantEntity`, que guardam `Contact`/`Address`; se não houver CNPJ na empresa, a comparação usa só os pedidos anteriores
- Test: `tests/SipatOnline.Application.UnitTests/Tenancy/Entries/JoinOrderToCompanyTests.cs`

**Interfaces:**
- Consumes: `RenewalAccess.ApplyAsync` (Task 8); `ChangeCompanyStatus` (inativar a empresa criada por engano).
- Produces: `JoinOrderToCompanyCommand(Guid OrderId, Guid CompanyId)`. O pedido passa a ter `RenewsCompanyId = CompanyId`. Se já estiver pago ou liberado, aplica a renovação. Se o pedido já tinha criado empresa, essa empresa é inativada (nunca apagada), com auditoria `"tenant.joined"` apontando para a empresa existente.

- [ ] **Step 1: Write the failing tests**
  - `Paid_order_joined_renews_the_existing_company`
  - `Waiting_boleto_joined_renews_when_paid`
  - `Company_made_by_the_order_is_turned_off_not_deleted`
  - `Order_already_a_renewal_cannot_be_joined_again`
  - `Unknown_company_is_not_found`

- [ ] **Step 2: Run them and see them fail**

Run: `dotnet test tests/SipatOnline.Application.UnitTests --filter "FullyQualifiedName~JoinOrderToCompany"`

- [ ] **Step 3: Implement**

- [ ] **Step 4: Run them and see them pass** (mesmo comando)

- [ ] **Step 5: Commit** — `feat(prazo): the operation joins a returning customer's order to its company`

---

> **Daqui em diante é tela (React/TSX/Tailwind).** Avisar o usuário para trocar para o Sonnet, se ele quiser (memória "avisar antes de front"), antes de começar a Task 10.

### Task 10: Painel da empresa — faixas, cadeados e tela de SIPAT encerrada

**Files:**
- Modify:
  - `src/Web/SipatOnline.Web/src/plans/PlanContext.tsx`: o estado ganha `accessUntil: string | null` e `closed: boolean`, lidos de `/api/admin/capabilities`
- Create:
  - `src/Web/SipatOnline.Web/src/access/AccessStrip.tsx`: faixa dos 7 dias ou de encerrada, com "Fazer outra SIPAT"
  - `src/Web/SipatOnline.Web/src/access/ClosedCompanyScreen.tsx`: colaborador e coordenador
  - `src/Web/SipatOnline.Web/src/access/renew.ts`: `POST /api/admin/renewals` → `window.location.assign(url)`
- Modify:
  - `src/Web/SipatOnline.Web/src/api/http.ts`: a recusa global trata `sipat.company_closed` (mostra a tela fechada para quem não administra; para o administrador, um aviso curto) e `sipat.training_ended`
  - o layout do painel, onde o `CompanyAdminNav` é montado: `AccessStrip` no alto de todas as páginas
  - a tela de login, que mostra a mensagem de `sipat.company_closed` com a data
  - `src/Web/SipatOnline.Web/src/sipatBuilder/SipatsPage.tsx`, os botões de escrita do editor e da grade: com `closed`, cadeado cinza e clique que explica. Treinamento com `sipatPhase` concluído e empresa com prazo: Editar, Reativar e Excluir com cadeado; Duplicar livre. A trava é para a empresa, não para a operação.
  - "Novo treinamento", "Usar este treinamento", Colaboradores (incluir/importar), Autocadastro, Identidade visual e Vídeos da empresa: cadeado com `closed`
- Test:
  - `src/Web/SipatOnline.Web/src/access/AccessStrip.test.tsx`
  - `ClosedCompanyScreen.test.tsx`
  - acrescentar casos em `SipatsPage.test.tsx`

**Interfaces:**
- Consumes: `/api/admin/capabilities` `{ accessUntil, closed }` (Task 4), `POST /api/admin/renewals` (Task 8), os códigos de recusa (Global Constraints).
- Produces: `useAccess(): { accessUntil: Date | null; closed: boolean; daysLeft: number | null }`, exportado de `PlanContext.tsx`.

- [ ] **Step 1: Write the failing tests**
  - `shows the 7-day strip with the date`
  - `no strip 8 days before`
  - `closed strip with the button`
  - `operator sees the strip and no locks`
  - `closed screen shows "A SIPAT da Aurora terminou em 15/01/2027."`
  - `ended training: edit, reactivate and delete locked, duplicate free`

  Os textos são os das Global Constraints, exatos.

- [ ] **Step 2: Run them and see them fail**

Run (em `src/Web/SipatOnline.Web`): `npx vitest run src/access src/sipatBuilder/SipatsPage.test.tsx`

- [ ] **Step 3: Implement**

Linguagem visual do painel atual: cinza neutro, sem metal de plano, só Tailwind nas classes, sem CSS próprio.

- [ ] **Step 4: Run tests, lint and build**

Run: `npm run lint && npm test && npm run build`. Expected: tudo passa.

- [ ] **Step 5: Commit** — `feat(prazo): the panel says when the SIPAT closes, and a closed one only reads`

---

### Task 11: OPS — coluna, filtro, "Prazo de uso", Nova empresa e Pendentes

**Files:**
- Create: `src/Web/SipatOnline.Web/src/companies/CompanyAccessDialog.tsx`: data, "+30 dias", "Sem prazo" e motivo
- Modify:
  - `src/Web/SipatOnline.Web/src/companies/CompaniesPage.tsx`: coluna "Aberta até", filtros "Encerradas" e "Vencem em 7 dias" e item de menu "Prazo de uso"
  - `CreateCompanyDialog.tsx`: campo "Aberta até", preenchido com hoje + 30 em Brasília e com a opção "Sem prazo"
  - o cabeçalho da empresa dentro da OPS, junto do plano
  - `src/Web/SipatOnline.Web/src/entries/EntriesPage.tsx`: marca "Renovação · {empresa}", marca "CNPJ de cliente: {empresa}" e ação "Juntar à empresa {empresa}"
  - `src/Web/SipatOnline.Web/src/api.ts` (ou `api/companies.ts`, onde estão `changeCompanyStatus` e `changeCompanyPlan`): `changeCompanyAccess(id, accessUntil, reason)` e `joinOrderToCompany(orderId, companyId)`
- Test:
  - `CompanyAccessDialog.test.tsx`
  - acrescentar casos em `CreateCompanyDialog.test.tsx` e `EntriesPage.test.tsx`

**Interfaces:**
- Consumes: `PUT /api/platform/companies/{id}/access` e `accessUntil` do overview (Task 3); `knownCompany`, `isRenewal` e `POST /api/platform/entries/{orderId}/join/{companyId}` (Tasks 8 e 9).

- [ ] **Step 1: Write the failing tests**
  - `column reads "15/01/2027 · vence em 4 dias" / "Encerrada em 11/12/2026" / "Sem prazo"`
  - `+30 dias from today`
  - `Sem prazo sends null`
  - `create dialog starts at today + 30`
  - `Juntar asks before joining and calls the route`

- [ ] **Step 2: Run them and see them fail**

Run: `npx vitest run src/companies src/entries`

- [ ] **Step 3: Implement**

- [ ] **Step 4: Run tests, lint and build** (`npm run lint && npm test && npm run build`)

- [ ] **Step 5: Commit** — `feat(prazo): the operation sees and moves every company's last day`

---

### Task 11b: OPS — tela "Ciclo de vida" (fluxograma + etapa de cada empresa)

Pedido do operador em 18/12/2026: "algo simples mas visual"; na mesma tela, o fluxo com quantas empresas há em cada etapa e outra visão que mostra em qual etapa está cada empresa.

**Files:**
- Create: `src/Web/SipatOnline.Web/src/companies/LifecyclePage.tsx`, `src/Web/SipatOnline.Web/src/companies/lifecycleStage.ts` (etapa de uma empresa a partir dos dados que a lista de empresas já recebe), testes `lifecycleStage.test.ts` e `LifecyclePage.test.tsx`
- Modify: o menu da operação (item "Ciclo de vida", junto de Empresas) e a rota da página

**Etapas (uma por empresa, nesta ordem de decisão):**
1. **Inativa** — `isActive = false` (o Inativar da OPS ou boleto bloqueado).
2. **Aguardando liberação** — pedido do site com entrada `Waiting` (o que Pendentes já mostra).
3. **Sem prazo** — ativa e `accessUntil = null` (todas as atuais até a operação pôr data; demonstrações).
4. **Encerrada** — `accessUntil` antes de hoje em Brasília.
5. **Vence em 7 dias** — `accessUntil` entre hoje e hoje + 7.
6. **Aberta** — o resto.

**Interfaces:**
- Consumes: `accessUntil` e `isActive` do overview de empresas (Task 3); a entrada do pedido (`entry`) — se o overview não trouxer, acrescentar um campo `entry` ao overview no servidor, só leitura.
- Produces: `lifecycleStage(company, today): Stage` (função pura) e a página.

**Tela (linguagem visual do painel, só Tailwind):**
- Duas abas na mesma tela (pedido do operador: "separando com outra abinha"): **Fluxo** e **Empresas**.
- Aba **Fluxo**: o fluxo: Compra no site / Venda direta → Aguardando liberação → Aberta (com o ramo "vence em 7 dias") → Encerrada (só o administrador lê), e a seta de volta "Fazer outra SIPAT" para Aberta. Cada caixa mostra o número de empresas. Ao lado, as caixas soltas "Sem prazo" e "Inativas".
- Clicar numa caixa abre a aba Empresas já filtrada por aquela etapa.
- Aba **Empresas**: a lista, empresa · etapa (selo com a cor da caixa) · aberta até · ação "Prazo de uso" (abre o mesmo diálogo da Task 11). Usa a paginação e ordenação comuns (100 por página).

**Interação (pedido do operador, 18/12/2026: "caixas lindas", ver a empresa e movê-la para a etapa que quisermos, respeitando as regras):**
- Na aba Fluxo, cada caixa mostra as empresas como cartões (logo ou inicial, nome, "aberta até"); com muitas, os primeiros e "+N". Clicar num cartão abre o resumo da empresa (plano, pessoas, aberta até, etapa, últimas mudanças de prazo) com as ações permitidas.
- Arrastar um cartão para outra caixa (ou escolher "Mover para…" no resumo, para quem não arrasta) pede confirmação dizendo o que vai acontecer, e só então chama a rota que já existe. Caixas que não aceitam aquela empresa ficam apagadas durante o arraste.
- Movimentos permitidos (`lifecycleMoves.ts`, função pura, testada):
  - Sem prazo → Aberta: pede a data (padrão hoje + 30) → `PUT /api/platform/companies/{id}/access`.
  - Aberta / Vence em 7 dias → Encerrada: "Encerrar hoje" → data = ontem em Brasília, motivo obrigatório.
  - Encerrada → Aberta: reabrir, pede a data (padrão hoje + 30), motivo.
  - Aberta / Encerrada → Sem prazo: "Sem prazo", motivo.
  - Aguardando liberação → Aberta: libera a entrada (a mesma ação de Pendentes).
  - Aguardando liberação → Inativa: bloqueia a entrada (a mesma ação de Pendentes).
  - Qualquer ativa → Inativa: o Inativar de hoje (`/status`). Inativa → volta: Reativar.
  - Ninguém entra em "Aguardando liberação" (só uma compra põe lá) nem em "Vence em 7 dias" (é consequência da data).
  - Empresas de demonstração não se movem para Encerrada.
- **Renovações** (pedido do operador, 18/12/2026: "quantas vezes a empresa renovou"): número mostrado no cartão (selo "↻ 2"), no resumo e numa coluna da aba Empresas, ordenável.
  - Conta: pedidos de renovação pagos e não desfeitos (`RenewsCompanyId` = a empresa, Task 8) **mais** as reaberturas feitas pela operação (Encerrada → Aberta, e todo `Prazo de uso` que leva uma empresa encerrada de volta a aberta), lidas da auditoria `tenant.access_until` com a origem "reabertura". A compra que abriu a empresa não conta.
  - No resumo, a lista das vezes: data, origem (site ou operação) e até quando ficou aberta.
  - Servidor: o overview de empresas ganha `renewals` (int), só leitura, calculado numa consulta (sem N+1); a reabertura pela operação grava a origem " · reabertura" no detalhe da auditoria (ajuste em `ChangeCompanyAccess`: quando a data antiga já passou e a nova é hoje ou depois).
- O servidor continua decidindo: se a rota recusar, o cartão volta e a mensagem aparece. A tela nunca inventa estado.
- Visual: cartões claros com sombra leve, a cor de cada etapa só no topo da caixa e no selo, cantos arredondados, arraste suave; com "reduzir movimento" ligado, sem animação (o Windows do operador pede isso). Só Tailwind. Teclado: cartão focável, Enter abre o resumo.
- Arrastar e soltar: usar o que o projeto já tiver; se não tiver, HTML5 drag and drop nativo (sem biblioteca nova).

- [ ] **Step 1: Write the failing tests** — `lifecycleMoves` para cada movimento permitido e recusado; `lifecycleStage` para cada etapa e para a virada (último dia ainda Aberta; dia seguinte Encerrada; 7 dias antes Vence em 7 dias); a página mostra os números certos e filtra ao clicar.
- [ ] **Step 2: Run and see them fail** — `npx vitest run src/companies/lifecycle`
- [ ] **Step 3: Implement**
- [ ] **Step 4: Run tests, lint and build** — `npm run lint && npm test && npm run build`
- [ ] **Step 5: Commit** — `feat(prazo): the operation sees every company's stage of life on one screen`

---

### Task 12: Site — checkout de renovação, aviso de CNPJ e textos

**Files:**
- Modify:
  - `src/Site/src/checkout/CheckoutPage.tsx`: com `?renovar=`, chama `POST /api/site/orders/renewal`, trava empresa e endereço, preenche o comprador e manda `renewalTicket` no pedido. Bilhete inválido → mensagem "Este link de renovação venceu. Peça outro no painel da empresa." Sem `?renovar=`, ao sair do campo CNPJ chama `known-company` e mostra o aviso da spec (4c), sem travar.
  - `src/Site/src/checkout/payment.ts` (envio do pedido): campo `renewalTicket`
  - `src/Site/src/checkout/Done.tsx` ou o passo de criar a senha: numa renovação, não pede senha e diz "Sua SIPAT está aberta de novo até {data}. Entre com a sua conta de sempre."
  - `src/Site/src/landing/Faq.tsx`: a resposta do prazo ganha "Depois, o administrador continua com acesso aos relatórios e certificados."
  - `OrderWords.cs`: e-mail de renovação paga
- Test:
  - `src/Site` tem Vitest? Conferir `src/Site/package.json`. Se tiver, `CheckoutPage.renewal.test.tsx`; se não, o build (`npm run build` em `src/Site`) é a verificação.

**Interfaces:**
- Consumes: `POST /api/site/orders/renewal`, `POST /api/site/orders/known-company` e o campo `renewalTicket` em `POST /api/site/orders` (Tasks 8 e 9).

- [ ] **Step 1: Write the failing test** (se houver Vitest no site)
  - `renewal locks company and address and skips the password`
  - `known CNPJ shows the notice and still lets buy`

- [ ] **Step 2: Implement**

- [ ] **Step 3: Verify**

Run em `src/Site`: `npm ci && npm run build` (e `npm test`, se existir). Expected: passa.

- [ ] **Step 4: Commit** — `feat(prazo): the site renews a customer's own company and warns a returning one`

---

### Task 13: Versão, notas e PR

**Files:**
- Modify:
  - `VERSION`: 1.61.0
  - `src/Web/SipatOnline.Web/src/patchNotes/releases.ts`: entrada 1.61.0 em linguagem de cliente: prazo de uso, relatórios guardados depois da SIPAT, "Fazer outra SIPAT"

- [ ] **Step 1: Run the architecture scoreboard** (memória "rodar o placar de arquitetura") e formatação: `dotnet format whitespace SipatOnline.slnx --verify-no-changes --no-restore`
- [ ] **Step 2: Front** em `src/Web/SipatOnline.Web`: `npm run lint && npm test && npm run build`
- [ ] **Step 3: Commit** — `docs(versao): the company's time of use goes out as 1.61.0`
- [ ] **Step 4: Push e PR para `dev`**

O texto do PR diz:
- que, ao subir, toda empresa fica sem prazo e nada muda;
- as escolhas da spec;
- que a integração só rodou no CI.

Merge só com o .NET do PR verde (memória "VM por PR"). Produção só com autorização.

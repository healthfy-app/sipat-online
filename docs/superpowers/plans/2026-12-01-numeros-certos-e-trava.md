# 1.17.0: números certos, "Para quem" à vista e a trava entre administradores

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Um PR só:** o usuário pediu (01/12/2026) que as três partes do desenho saiam juntas, na 1.17.0. Este plano é o da primeira parte; as outras duas (todo mundo é colaborador, coordenadores) seguem o desenho, que traz as regras e os fluxos.

**Goal:** os números de um treinamento contam só quem o recebe, quem está sem unidade tem um lugar só dele, um treinamento nunca nasce para a empresa inteira sem alguém escolher, e um administrador não inativa nem renomeia outro.

**Architecture:** no servidor, um `PeopleScope` (todos, algumas unidades, sem unidade) substitui o `unitId` solto nas consultas de pessoas; o público entra na criação do treinamento, na mesma transação; a trava entra em `UserApplicationService`. Na tela, uma função só (`receiving`) diz de quem são os números, e o seletor do topo ganha "Empresa inteira" e "Sem unidade".

**Tech Stack:** .NET 10, EF Core/PostgreSQL, React 19 + Vite + Tailwind v4, vitest, xUnit + Testcontainers.

**Spec:** `docs/superpowers/specs/2026-12-01-administradores-e-coordenadores-design.md` (aprovado em 01/12/2026), seções 5.2, 5.3, 6 (administrador), 7 e 8, e a trava da ordem de entrega. A coluna Coordenador e os papéis são das versões seguintes.

## Global Constraints

- Nenhuma migração nesta versão; nada muda "Para quem", entrega, andamento ou certificado do que já existe.
- Textos exatos: "Empresa inteira", "Sem unidade", "Para quem", "Escolha a unidade", "Definir depois", "Colocar em uma unidade".
- Empresa sem unidade ativa: nada de "Sem unidade", "Para quem" ou coluna nova.
- Estilo só com Tailwind no JSX. Português simples na tela; código e testes em inglês, como no resto.
- Não rodar a suíte .NET inteira neste PC (memória); compilar e deixar a integração para o CI. `dotnet format whitespace SipatOnline.slnx --verify-no-changes` antes do PR.

## Review Focus

1. Treinamento único (sem seletor): os números também são só de quem o recebe (Task 5).
2. Duplicar um treinamento cuja unidade foi desativada: a cópia leva o mesmo público, não vira "Empresa inteira" (Task 3).
3. Inativar o último administrador por `PUT /users/{id}/status` com dois pedidos ao mesmo tempo: um deles recebe 409 (Task 1, trava na linha da empresa).
4. Unidade lembrada no navegador que virou "Sem unidade" e ninguém mais está sem unidade: volta para "Empresa inteira" (Task 6).
5. "Definir depois" na planilha não apaga a unidade de quem já tem uma (Task 8: célula vazia continua não apagando).

---

### Task 1: a trava entre administradores

**Files:** Modify `.../Identity.Application/Users/{IUserAccountStore,UserApplicationService}.cs`, `.../Infrastructure/Identity/{AdminAccounts,EfUserAccountStore,CompanyAccountService}.cs`. Test: `tests/SipatOnline.Application.UnitTests/Users/UserApplicationServiceTests.cs`, `tests/SipatOnline.IntegrationTests/CompanyAccessApiTests.cs`.

**Interfaces — Produces:** `IUserAccountStore.IsAdministratorAsync(TenantId, UserId, ct) : Task<bool>`; `IUserAccountStore.OthersAdministerAsync(TenantId, UserId leaving, ct) : Task<bool>` (trava a linha da empresa até o fim da transação); `AdminAccounts.LockCompanyAsync(db, tenant, token)`, `AdminAccounts.OthersAdministerAsync(db, tenant, Guid[] leaving, token)`.

- [ ] Testes de unidade (falham antes): `ChangeActiveStatus_AClientAdminCannotTouchAnAdministrator` → `identity.forbidden` e conta intacta; `Rename_AClientAdminCannotRenameAnotherAdministrator` → `identity.forbidden`; `Rename_AnAdministratorMayCorrectItsOwnName` → sucesso; `ChangeActiveStatus_NobodyInactivatesItself` → `identity.self`; `ChangeActiveStatus_TheOperationCannotInactivateTheLastAdministrator` → `identity.admin.last`; `ChangeActiveStatus_TheOperationInactivatesAnAdministratorWhenAnotherStays` → sucesso.
- [ ] Implementar: em `ChangeActiveStatusAsync`, dentro da transação, na ordem: própria conta (só ao inativar) → administrador só pela operação ou pelo administrador principal → último administrador. Em `RenameAsync`: administrador que não é a própria conta só pela operação ou pelo principal.
- [ ] Integração: `An_administrator_cannot_inactivate_or_rename_another_one` (403 nas duas rotas, conta intacta).
- [ ] Rodar só `UserApplicationServiceTests`; commit.

### Task 2: `PeopleScope` e "Sem unidade" nas consultas

**Files:** Create `src/BuildingBlocks/Application/.../PeopleScope.cs`, `src/Infrastructure/.../Identity/PeopleScopeQueries.cs`. Modify: `ListUsersRequest`, `IUserAccountStore`, `EfUserAccountStore`, `UserManagementEndpoints`, `ParticipantProfileService`, `ILearningStore`, `LearningService`, `EfLearningStore`, `LearningEndpoints`, `LearningEngagementEndpoints`, `CommentModerationService`/`CommentEndpoints`, `SignupDeskService`/`SignupEndpoints`, `GameRankingService`/`GameRankingEndpoints`, `CompanyRegistryService`. Test: `UnitFilterApiTests.cs`.

**Interfaces — Produces:** `record PeopleScope(IReadOnlyCollection<Guid>? Units, bool Unplaced)` com `Everyone`, `Of(Guid? unitId, bool? unplaced)`, `Includes(Guid? unitId)`; `IQueryable<PlatformIdentityUser>.Within(PeopleScope)`; todas as rotas com `unitId` aceitam `unplaced=true`; `CompanyRegistry` ganha `int People` e `int Unplaced` (com acesso; `Unplaced` é 0 em empresa sem unidade ativa) e `RegistryItem.PeopleCount` conta só quem tem acesso.

- [ ] Teste de integração: `Who_has_no_unit_comes_apart_and_never_under_a_unit` (participants, profiles, participation, certificates com `unplaced=true`; `registry.unplaced`).
- [ ] Implementar; compilar; commit.

### Task 3: o público gravado com o treinamento

**Files:** Create `.../Sipats.Application/Sipats/SipatEventAudience.cs`. Modify `SipatEventDataRequest`, `ISipatEventStore`, `SipatEventApplicationService.CreateAsync`, `EfSipatEventStore`, `TrainingAudienceService` (validação reaproveitada), `SipatPlanEndpoints` (from-ready manda a empresa inteira), `SipatEventEndpoints` (códigos). Test: `SipatEventApplicationServiceTests.cs`, `TrainingAudienceApiTests.cs`, `TrainingAudienceScenario.cs`.

**Interfaces — Produces:** `SipatEventDataRequest(Title, Description, StartsAt, EndsAt, IReadOnlyList<SipatEventTarget>? Targets = null, Guid? AudienceFrom = null)`; `ISipatEventStore.AddAsync(SipatEvent, SipatEventAudience, ct) : Task<Result<bool>>`; `TrainingAudienceService.CheckAsync(db, tenant, wanted, known, token) : Task<DomainError?>`. Códigos: `sipat.audience.required` (400), `audience.unit.invalid`, `audience.sector.invalid`, `audience.too_many`.

- [ ] Integração: criar com `targets` lê de volta e a entrega segue; criar sem dizer em empresa com unidades → 400 e nada gravado; `targets: []` → empresa inteira; `audienceFrom` copia até unidade desativada; unidade de outra empresa → 400 e nada gravado; empresa sem unidades cria sem dizer.
- [ ] Implementar; compilar; commit.

### Task 4: a lista da operação por unidade

**Files:** `PlatformEndpoints`, `PlatformUserDirectoryService`, `IPlatformUserDirectoryStore`, `EfPlatformUserDirectoryStore`, `PlatformCompanyEmployeeSummary` (+ `Guid? UnitId`, `string? UnitName`, `string? SectorName`). Test: `PlatformApiTests.cs`.

- [ ] Teste: `?unitId=` e `?unplaced=true` filtram, e a linha diz a unidade. Implementar; commit.

### Task 5: de quem são os números (tela)

**Files:** `participantProgress.ts`, `dashboard/{byUnit,companyDashboardData,companyExcelReport}.ts`, `TenantLearningDashboardPage.tsx`, `participantReports.ts`, testes ao lado.

**Interfaces — Produces:** `receiving(participants, participation) : { people, rows, outside }`: `people` = ativos com pelo menos um dia entregue nas linhas do treinamento; `rows` = as linhas deles; `outside` = ativos sem nenhum.

- [ ] Testes: só quem recebe conta; inativo fora; linhas de quem não está na lista (administrador) fora; treinamento único vale igual; `outside` certo. Visão geral, Excel e gráficos recebem o mesmo conjunto.
- [ ] Implementar (cartões "Recebem", "Concluíram"; "Por unidade" só com quem recebe; "Sem unidade" separada); commit.

### Task 6: "Empresa inteira" e "Sem unidade" no topo, a faixa

**Files:** `trainings/unitScope.tsx`, `api.ts` (`NO_UNIT = 'none'` → `unplaced=true`), Create `collaborators/UnplacedNotice.tsx`; páginas que seguem o topo (Visão geral, Colaboradores, comentários, ranking, fila do autocadastro, operação).

**Interfaces — Produces:** `useUnitScope()` ganha `place: string | null` (`NO_UNIT`, o id ou null), `unplaced: boolean`, `unplacedCount: number`.

- [ ] Testes em `unitScope.test.tsx`: opções com números, "Sem unidade" só quando há alguém, lembrada e esquecida. Implementar; commit.

### Task 7: "Para quem" ao criar, duplicar, publicar e nos cartões

**Files:** Create `trainings/AudiencePicker.tsx` (miolo do `AudienceDialog`), `trainings/PublishDialog.tsx`; Modify `AudienceDialog`, `audienceLabel` ("Empresa inteira"), `BuilderSetup`, `SipatBuilderPage`, `SipatsPage`, `TrainingSelect` (linha "Para quem"), `useTrainingFilter` (começar em todos).

- [ ] Testes: criar com unidade no topo já marcada; com "Empresa inteira" nada marcado e "Montar a grade" travado; duplicar manda `audienceFrom` e abre "Para quem"; publicar diz nome e número; cartão mostra "Empresa inteira". Implementar; commit.

### Task 8: unidade escolhida ao adicionar e na planilha

**Files:** `AddCollaboratorsDialog.tsx`, `CollaboratorsPage.tsx` (abre em todos os treinamentos; "mais N não recebem · mostrar"), testes.

- [ ] Testes: sem escolher, não adiciona; "Definir depois" adiciona sem unidade; a planilha separa as linhas sem unidade e só confirma depois da escolha. Implementar; commit.

### Task 9: operação: "Colaboradores", unidade do menu

**Files:** `companies/{CompanyPage,CompanyNav}.tsx`, `api.ts`, testes. Implementar; commit.

### Task 10: versão

- [ ] `VERSION` 1.17.0, entrada em `patchNotes/releases.ts`, `npm run build`, testes da tela, `dotnet build`, formatação; PR → dev → produção; tag.

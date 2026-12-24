# Parceiros, etapa 1 (Base): plano de construção

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Parceiros criados pela OPS, com portal e marca próprios, painel de empresas em cartões, entrada nas empresas dele com a lista do que o gestor pode, e a OPS vendo como o parceiro. Sem cobrança (etapas 2 e 3 têm planos próprios).

**Architecture:** O parceiro é um tenant com `Kind = Partner`; a empresa aponta para ele por `PartnerId`. O gestor entra numa empresa pelo mesmo trilho `X-Sipat-Company` da OPS, que ganha um segundo caso; ao aceitar, o middleware põe na requisição o papel `ActingPartner`, e um portão por metadado de rota (`AllowPartner`) recusa com 404 tudo o que não foi declarado.

**Tech Stack:** .NET 10, ASP.NET Core minimal APIs, EF Core + PostgreSQL, xUnit + Testcontainers; React + TypeScript + Vite, Tailwind v4 + shadcn/ui, Vitest.

**Spec:** `docs/superpowers/specs/2026-12-18-parceiros-revendedores-design.md` (itens 1 a 5, 8 e 9; o item 10, etapa 1)

## Global Constraints

- Branch de trabalho: `feat/parceiros-base`, criada da `origin/dev` atualizada, em worktree próprio (o checkout principal é compartilhado).
- Nomes: "Parceiro" no sistema, "Gestor" na tela, papel `PartnerManager`; "revendedor" só no site (etapa 2).
- Empresa de venda direta não muda de comportamento. Testes atuais da OPS que esperam 403 no cabeçalho de empresa continuam esperando 403.
- Recusa do gestor (empresa de outro parceiro, de venda direta, inexistente, inativa, rota não declarada): **404**.
- `X-Sipat-Partner` só aceita GET.
- Estilo só com Tailwind no JSX, celular com variantes `max-[…]`; nada de CSS próprio novo.
- Listas com mais de 100 itens usam a paginação comum (100 por página).
- Migração escrita à mão (o `dotnet ef` está bloqueado nesta máquina); conferir `HasPendingModelChanges() == false` com um console no scratchpad.
- Rodar o placar de arquitetura antes do PR. Não rodar a suíte .NET inteira localmente: o CI valida.
- Um commit por tarefa; `VERSION` sobe um MINOR no último commit; entrada nova em `src/Web/SipatOnline.Web/src/patchNotes/releases.ts`.
- Tarefas 8 e 9 são de tela: trocar a sessão para o Sonnet antes delas.

## Review Focus

1. Gestor manda `X-Sipat-Company` de uma empresa que **foi desligada dele** depois do login: tem que dar 404 já no pedido seguinte (nada de cache do vínculo).
2. Parceiro **inativado** pela OPS com o gestor logado: o host do parceiro responde 404 e o cabeçalho de empresa também.
3. Rota nova de `/api/admin/*` criada amanhã sem `AllowPartner`: recusada para o gestor e o teste de portas falha até alguém decidir.
4. A OPS em "Ver como o parceiro" faz um PUT com `X-Sipat-Partner` (botão esquecido na tela): recusado no servidor.
5. Chave do parceiro igual à de uma empresa existente (ou "ops"): recusada na criação, com a mesma mensagem de chave em uso.

Os testes de cada linha estão nas tarefas 3, 4, 5 e 7.

---

### Task 1: Dado do parceiro (tenant com tipo, vínculo e CNPJ)

**Files:**
- Create: `src/Modules/Tenancy/Domain/SipatOnline.Tenancy.Domain/Tenants/TenantKind.cs`
- Create: `src/Modules/Tenancy/Domain/SipatOnline.Tenancy.Domain/Tenants/Cnpj.cs`
- Modify: `src/Modules/Tenancy/Domain/SipatOnline.Tenancy.Domain/Tenants/Tenant.cs`, `TenantErrors.cs`
- Modify: `src/Infrastructure/SipatOnline.Infrastructure/Tenancy/TenantEntity.cs`, `TenantEntityConfiguration.cs`
- Create: `src/Infrastructure/SipatOnline.Infrastructure/Tenancy/TenantKinds.cs`
- Create: `src/Infrastructure/SipatOnline.Infrastructure/Migrations/20270124100000_AddPartners.cs` (+ `.Designer.cs`, snapshot)
- Modify: o mapeamento entidade ↔ domínio do `ITenantStore` (onde hoje chama `Tenant.Reconstitute`)
- Test: `tests/SipatOnline.Domain.UnitTests/Tenancy/PartnerTenantTests.cs`

**Interfaces:**
- Produces:
  - `enum TenantKind { Company = 0, Partner = 1 }`
  - `Cnpj.Create(string?) -> Result<Cnpj>` (14 dígitos, dígitos verificadores; aceita com ou sem máscara; `Value` só dígitos)
  - `Tenant.Kind`, `Tenant.PartnerId : TenantId?`, `Tenant.Cnpj : Cnpj?`
  - `Tenant.CreatePartner(string? key, string? name, string? cnpj, DateTimeOffset createdAt) -> Result<Tenant>`
  - `Tenant.LinkToPartner(Tenant partner) -> Result<Tenant>`; `Tenant.UnlinkFromPartner() -> bool`
  - `TenantErrors.PartnerCannotHavePartner`, `TenantErrors.NotAPartner`, `TenantErrors.CnpjInvalid`
  - Entidade: `int Kind` (padrão 0), `Guid? PartnerId`, `string? Cnpj` (`varchar(14)`), índice em `PartnerId`, FK `PartnerId → tenants.Id` (restrict).
  - `TenantKinds`: `IQueryable<TenantEntity> Companies(this IQueryable<TenantEntity>)` (`Kind == 0`) e `Partners(...)` (`Kind == 1`).

- [ ] **Step 1: Testes que falham** em `PartnerTenantTests`:
  - `CreatePartner_needs_a_valid_cnpj`: `CreatePartner("segura", "Segura Mais", "11.222.333/0001-81", now)` sucede com `Kind == Partner`, `Cnpj.Value == "11222333000181"`; com `"123"` falha com `CnpjInvalid`; com `null` falha com `CnpjInvalid`.
  - `A_company_links_only_to_a_partner`: empresa `LinkToPartner(parceiro)` → `PartnerId == parceiro.Id`; `LinkToPartner(outraEmpresa)` falha `NotAPartner`; `parceiro.LinkToPartner(outroParceiro)` falha `PartnerCannotHavePartner`.
  - `Unlink_returns_false_when_there_was_no_partner`.
- [ ] **Step 2:** `dotnet test tests/SipatOnline.Domain.UnitTests --filter PartnerTenantTests` → FAIL (não compila).
- [ ] **Step 3:** Implementar o domínio e `Reconstitute` com `kind`, `partnerId`, `cnpj` (parâmetros novos no fim, com padrão `Company`/null para não mexer nos chamadores existentes).
- [ ] **Step 4:** Entidade, configuração, `TenantKinds`, migração `AddPartners` (três colunas, índice, FK) e o mapeamento do store.
- [ ] **Step 5:** Conferir o modelo: console no scratchpad que abre o `PlatformDbContext` e imprime `HasPendingModelChanges()` → `False`.
- [ ] **Step 6:** `dotnet test tests/SipatOnline.Domain.UnitTests --filter PartnerTenantTests` → PASS.
- [ ] **Step 7:** Commit `feat(parceiros): tenant do tipo parceiro, vínculo da empresa e CNPJ`.

### Task 2: O parceiro nunca aparece como empresa

**Files:**
- Modify (aplicar `.Companies()`): `Identity.Infrastructure/Platform/EfPlatformCompanyQueries.cs:27`, `Identity.Infrastructure/Persistence/EfPlatformUserManagementStore.cs:14`, `Engagement.Infrastructure/Chat/EfChatSwitches.cs:17`, `Engagement.Infrastructure/Comments/CompanyCommentsReport.cs:13`, `Engagement.Infrastructure/Comments/VideoLikeReportService.cs:50`, `Infrastructure/Learning/EfPlaybackQualityDashboardStore.cs:101`, `Api/Endpoints/PlatformCourseCatalogEndpoints.cs:226` (atribuir treinamento só a empresas) e toda listagem de tenants do financeiro, do mapa e dos Pendentes que aparecer num `git grep -n "Tenants" -- src` (as que filtram por um id específico ficam como estão).
- Test: `tests/SipatOnline.IntegrationTests/Tenancy/Partners/PartnerIsNotACompanyTests.cs`, `tests/SipatOnline.IntegrationTests/Tenancy/Partners/PartnerScenario.cs`

**Interfaces:**
- Consumes: `TenantKinds.Companies()`, `Tenant.CreatePartner`, `Tenant.LinkToPartner` (Task 1).
- Produces: `PartnerScenario.StartAsync()` com `Operator`, `PartnerA` (tenant + gestor `GestorA`), `PartnerB` (+ `GestorB`), `CompanyOfA`, `CompanyOfB`, `DirectCompany` (venda direta, com admin), e `StatusOf(client, method, path, body, company?: Guid, partner?: Guid, host?: string)`. Modelo: `CoordinatorScenario`/`LevelsScenario`. O gestor é criado direto no banco nesta tarefa (a rota da OPS vem na Task 7).

- [ ] **Step 1:** Teste `A_partner_is_never_listed_as_a_company`: operador chama `/api/platform/dashboard`, a lista de empresas do chat, os relatórios de comentários e curtidas da plataforma e o painel de qualidade; nenhuma resposta contém o id nem o nome de `PartnerA`/`PartnerB`; `CompanyOfA` aparece. E `Assigning_a_training_to_a_partner_is_refused`: atribuir um treinamento da operação a `PartnerA.Id` → 400/409 (o mesmo código de empresa inexistente).
- [ ] **Step 2:** `dotnet test tests/SipatOnline.IntegrationTests --filter PartnerIsNotACompanyTests` → FAIL.
- [ ] **Step 3:** Aplicar `.Companies()` nos arquivos listados.
- [ ] **Step 4:** Mesmo comando → PASS.
- [ ] **Step 5:** Commit `feat(parceiros): o parceiro fica fora de toda lista de empresas`.

### Task 3: Endereço e trava do host do parceiro; papel e sessão do gestor

**Files:**
- Modify: `BuildingBlocks.Application/PlatformRoles.cs` (`PartnerManager`, `ActingPartner`)
- Modify: `Tenancy.Infrastructure/TenantHostCache.cs` (guarda o tipo)
- Modify: `Api/TenantResolutionMiddleware.cs`
- Modify: `Tenancy.Application/Branding/TenantBrandingResponse.cs`, `GetCompanyBranding.cs` (`PartnerPortal`)
- Modify: `Identity.Application/Sessions/GetSession.cs` e o `IdentitySession` (`Resells`)
- Modify: a recusa de autocadastro (`/api/signup/*`) no host de parceiro → 404
- Test: `tests/SipatOnline.IntegrationTests/Tenancy/Partners/PartnerHostTests.cs`; `tests/SipatOnline.Application.UnitTests/...` do `GetSession` se já houver testes dele

**Interfaces:**
- Produces:
  - `PlatformRoles.PartnerManager = "PartnerManager"`; `PlatformRoles.ActingPartner = "ActingPartner"` (nunca gravado em conta; posto na requisição pela Task 4).
  - `TenantHostCache.GetActiveAsync(string key, Func<CancellationToken, Task<HostTenant?>> load, CancellationToken)` → `HostTenant?`; `sealed record HostTenant(TenantId Id, TenantKind Kind)`.
  - `IRequestTenantContext.SetCurrentPortal(TenantKind kind)` / `ITenantContext.CurrentPortalKind : TenantKind?` (o tipo do **host**, separado do tenant corrente, que a Task 4 troca pela empresa).
  - `TenantBrandingResponse.PartnerPortal : bool`.
  - `IdentitySession.Resells : bool` (papel `PartnerManager`), serializado como `can.resell` no front.
- Regra no `TenantResolutionMiddleware`, host de parceiro: passa só `/api/identity/*`, `/api/session`, `/api/tenant/branding`, `/api/tenant/logo/*`, `/api/tenant/banner/*`, `/api/partner/*`, e as rotas de empresa com `X-Sipat-Company` (`/api/admin/*`, `/api/tenant/branding`, `/api/tenant/certificate-template`); o resto → 404 "Empresa não encontrada."

- [ ] **Step 1:** Testes em `PartnerHostTests`:
  - `The_partner_address_answers_its_brand`: GET `/api/tenant/branding` no host `segura.<BaseDomain>` → 200 com `partnerPortal: true` e o nome do parceiro.
  - `The_partner_address_has_no_company_doors`: no host do parceiro, logado como `GestorA`, sem cabeçalho: `/api/admin/users`, `/api/learning/...` (uma rota de participante), `/api/chat/...`, `/api/signup/available` → 404.
  - `A_manager_does_not_sign_in_at_a_company_address`: login de `GestorA` no host de `CompanyOfA` → recusado (o mesmo código de conta de outra empresa).
  - `The_session_of_a_manager_resells`: `/api/session` no host do parceiro → `resells: true`, `learns: false`.
  - `An_inactive_partner_address_is_gone` (Review Focus 2): OPS inativa `PartnerA`; o próximo pedido de `GestorA` no host → 404.
- [ ] **Step 2:** `dotnet test tests/SipatOnline.IntegrationTests --filter PartnerHostTests` → FAIL.
- [ ] **Step 3:** Implementar papéis, cache com `HostTenant`, middleware, branding e sessão. `TenantHostCache.Forget` continua sendo chamado nas mudanças de tenant (inclusive inativar parceiro).
- [ ] **Step 4:** Mesmo comando → PASS; rodar também `--filter OpenDoorsTests` (não pode mudar).
- [ ] **Step 5:** Commit `feat(parceiros): endereço do parceiro, trava do host e sessão do gestor`.

### Task 4: Entrar numa empresa pelo trilho da OPS, com auditoria

**Files:**
- Rename/Modify: `Api/PlatformCompanyContextMiddleware.cs` → `Api/CompanyContextMiddleware.cs` (mantém `HeaderName = "X-Sipat-Company"`)
- Modify: `Api/TenantAuthorizationMiddleware.cs`, `Api/Program.cs` (nome do middleware)
- Modify: `src/Web/.../api/http.ts` não muda nesta tarefa
- Test: `tests/SipatOnline.IntegrationTests/Tenancy/Partners/PartnerCompanyContextTests.cs`

**Interfaces:**
- Consumes: `PartnerScenario`, `HostTenant`/`CurrentPortalKind`, `PlatformRoles.PartnerManager`/`ActingPartner`.
- Produces:
  - Caso 2 aceito quando: `CurrentPortalKind == Partner`, papel `PartnerManager`, claim de tenant = tenant do host, empresa lida **no banco a cada pedido** (sem cache do vínculo) com `IsActive`, `Kind == Company`, `PartnerId == tenant do host`. Então: `tenantContext.SetCurrentTenant(empresa)`, `context.User.AddIdentity(new ClaimsIdentity([new Claim(ClaimTypes.Role, PlatformRoles.ActingPartner)], "partner"))` e `context.Items["sipat:partner"] = partnerId`.
  - Rotas aceitas para o cabeçalho no caso 2: as mesmas do caso 1 mais `/api/admin/chat` (leitura, Task 5).
  - Caso 2 recusado → 404 "Empresa ativa não encontrada."; caso 1 recusado → como hoje (403/404).
  - `TenantAuthorizationMiddleware`: aceita o caso 2 (o claim é o tenant do host, não o tenant corrente).
  - Auditoria: `IAuditTrail` grava `tenant.entered` com `{ company, actor, via: "operation" | "partner", partner? }`, no máximo uma vez por usuário e empresa a cada 8 h (chave em `IMemoryCache`).
- [ ] **Step 1:** Testes em `PartnerCompanyContextTests`:
  - `A_manager_enters_only_companies_of_their_partner`: `GestorA` com cabeçalho `CompanyOfB`, `DirectCompany`, `Guid.NewGuid()` em qualquer rota de `/api/admin/*` → 404. (O 200 com `CompanyOfA` é testado na Task 5, quando as políticas aceitam o gestor.)
  - `An_unlinked_company_closes_at_once` (Review Focus 1): OPS desliga `CompanyOfA` de `PartnerA` (direto no banco nesta tarefa); o pedido seguinte de `GestorA` → 404.
  - `The_operation_header_still_answers_403`: operador com cabeçalho fora do host da OPS → 403 (comportamento atual).
  - `Entering_is_written_once`: dois pedidos de `GestorA` em `CompanyOfA` → uma linha `tenant.entered` com `via = partner`; um pedido do operador → uma linha com `via = operation`.
- [ ] **Step 2:** `--filter PartnerCompanyContextTests` → FAIL.
- [ ] **Step 3:** Implementar. A auditoria é gravada no middleware, ao aceitar o cabeçalho, antes da autorização da rota: o teste de auditoria vale mesmo com a política ainda recusando o gestor.
- [ ] **Step 4:** Mesmo comando → PASS; rodar `--filter CrossCompanyProbeTests` e os testes que usam o cabeçalho da OPS.
- [ ] **Step 5:** Commit `feat(parceiros): o gestor entra nas empresas dele pelo trilho da OPS, com registro`.

### Task 5: O portão do gestor (lista do que é permitido)

**Files:**
- Create: `src/BuildingBlocks/Endpoints/.../PartnerAccess.cs` (enum + metadado + extensão)
- Create: `src/Api/SipatOnline.Api/PartnerGateMiddleware.cs` (logo depois do `CompanyContextMiddleware` no `Program.cs`)
- Modify: `Infrastructure/InfrastructureServiceCollectionExtensions.cs` (políticas `ManageCompany` e `ManageUnits` aceitam `ActingPartner`)
- Modify: `Identity.Infrastructure/Persistence/EfCompanyReach.cs` (`ActingPartner` → `CompanyReach.Administrator`)
- Modify: os mapeamentos das rotas de `/api/admin/*` de cada módulo (declarar `AllowPartner`), separando leitura e escrita de Comentários e Chat
- Test: `tests/SipatOnline.IntegrationTests/Tenancy/Partners/PartnerDoorsTests.cs`

**Interfaces:**
- Produces:
  - `enum PartnerAccess { Read, Write }`; `sealed record PartnerAccessMetadata(PartnerAccess Access)`; `RouteHandlerBuilder AllowPartner(this RouteHandlerBuilder, PartnerAccess access)` (também para `RouteGroupBuilder`).
  - `PartnerGateMiddleware`: se o usuário tem `ActingPartner` e o endpoint não tem `PartnerAccessMetadata`, ou tem `Read` e o método não é GET/HEAD → 404 "Empresa não encontrada.".
- Declarações (spec item 4):
  - `Write`: treinamentos (criar, dias, vídeos, jogos, datas, publicar, duplicar, "Usar este treinamento"), conteúdos e vídeos da empresa, jogos, colaboradores e unidades (incluir, importar, editar, inativar, excluir colaborador), identidade visual e capa, modelo de certificado, **convidar administrador** (só a rota de criar/convidar).
  - `Read`: Visão geral e relatórios, Onde as pessoas estão, certificados (ver, baixar, baixar todos), comentários (lista), curtidas, ranking, chat da empresa (conversas entre pessoas da empresa).
  - Sem declaração (recusa): rebaixar e excluir administrador, inativar/excluir administrador, plano, limite, prazo, inativar empresa, configurar/responder/silenciar comentários, enviar no chat, **todo o canal "Ajuda e suporte"** (leitura e escrita), Monitor de Desempenho, `/api/platform/*`.
- [ ] **Step 1:** `PartnerDoorsTests`, no padrão do `OpenDoorsTests`/`CoordinatorDoorsTests`:
  - `What_a_manager_may_do_inside_a_company`: lista literal `"GET /api/admin/..."`/`"POST /api/admin/..."` das rotas com `PartnerAccessMetadata`, com a permissão; o teste enumera o `EndpointDataSource` e compara com a lista (Review Focus 3: rota nova sem decisão falha aqui).
  - `A_manager_enters_a_company_of_their_partner`: `GestorA` com cabeçalho `CompanyOfA` na Visão geral → 200.
  - `A_manager_reads_comments_but_does_not_answer`: `GestorA` em `CompanyOfA`: GET comentários → 200; POST resposta → 404; GET curtidas → 200.
  - `A_manager_does_not_see_the_help_channel`: GET das conversas de ajuda → 404; GET do chat da empresa → 200; POST mensagem → 404.
  - `A_manager_invites_but_does_not_remove_administrators`: convidar administrador → 200/201; `DELETE /api/admin/users/{id}/administrator` → 404; `PUT .../status` de um administrador → 404.
  - `A_manager_never_reaches_the_quality_monitor`: as rotas do Monitor de Desempenho com o cabeçalho → 404.
- [ ] **Step 2:** `--filter PartnerDoorsTests` → FAIL.
- [ ] **Step 3:** Implementar metadado, middleware, políticas, alcance e as declarações.
- [ ] **Step 4:** `--filter "PartnerDoorsTests|PartnerCompanyContextTests|CoordinatorDoorsTests|OpenDoorsTests|CompanyLevelsApiTests"` → PASS.
- [ ] **Step 5:** Commit `feat(parceiros): o que o gestor faz dentro da empresa, por lista no servidor`.

### Task 6: API do painel e da identidade do parceiro

**Files:**
- Create: `src/Modules/Tenancy/Application/SipatOnline.Tenancy.Application/Partners/` (`GetPartnerCompanies.cs`, `PartnerCompanyCard.cs`, `IPartnerCompanyQueries.cs`)
- Create: `src/Modules/Tenancy/Infrastructure/.../Partners/EfPartnerCompanyQueries.cs`
- Create: `src/Modules/Tenancy/Endpoints/.../Partners/PartnerEndpoints.cs`
- Modify: `Api/TenantResolutionMiddleware.cs` ou um middleware pequeno para `X-Sipat-Partner` no host da OPS
- Test: `tests/SipatOnline.IntegrationTests/Tenancy/Partners/PartnerPanelApiTests.cs`

**Interfaces:**
- Produces:
  - `GET /api/partner/companies` → `PartnerCompanyCard[]`:
    `record PartnerCompanyCard(Guid Id, string Key, string Name, string? LogoReference, CompanyPlan Plan, int People, int? MaxPeople, string? CurrentTraining, int? CurrentTrainingCompletedPercent, DateTimeOffset? LastActivityAt, bool IsActive)`. Uma consulta agregada por métrica, agrupada por empresa (`GroupBy` + `ToDictionary`), só `Companies()` com `PartnerId` do parceiro corrente. "Treinamento em andamento" = o publicado cujo período contém hoje; sem ele, o último que terminou.
  - `GET /api/partner/summary` → `record PartnerSummary(string Name, int Companies, int People, int TrainingsRunning)` (o "vencem em 7 dias" entra com o RAFA-0009).
  - `GET/PUT /api/partner/identity`: lê e muda logo, cores e capa do **tenant do parceiro**, reaproveitando o caso de uso de aparência da empresa (`ChangeCompanyAppearance`) com o tenant do host.
  - Política nova `ManagePartner` = papel `PartnerManager` **e** `CurrentPortalKind == Partner`; ou operador com `X-Sipat-Partner` (só GET).
  - `X-Sipat-Partner: <guid>`: aceito só no host da OPS, para `PlatformOperator` sem tenant, em `GET /api/partner/*`, parceiro existente e `Kind == Partner`; define o parceiro corrente. Qualquer outro método com o cabeçalho → 403.
- [ ] **Step 1:** Testes em `PartnerPanelApiTests`:
  - `A_manager_sees_only_their_companies`: `GestorA` → cartões com `CompanyOfA`, sem `CompanyOfB` nem `DirectCompany`; números de pessoas batem com o banco.
  - `The_operation_sees_as_the_partner`: operador com `X-Sipat-Partner: PartnerA` → a mesma resposta de `GestorA`.
  - `Seeing_as_the_partner_never_writes` (Review Focus 4): operador com `X-Sipat-Partner` em `PUT /api/partner/identity` → 403 e nada muda.
  - `A_manager_changes_the_partner_brand`: `PUT /api/partner/identity` com cor nova → 200; `GET /api/tenant/branding` no host do parceiro mostra a cor.
  - `A_company_admin_never_reaches_the_panel`: admin de `CompanyOfA` no host da empresa em `/api/partner/companies` → 404.
- [ ] **Step 2:** `--filter PartnerPanelApiTests` → FAIL.
- [ ] **Step 3:** Implementar.
- [ ] **Step 4:** Mesmo comando → PASS.
- [ ] **Step 5:** Commit `feat(parceiros): painel e identidade do parceiro na API, e a OPS vendo como ele`.

### Task 7: Parceiros na OPS (API)

**Files:**
- Create: `src/Modules/Tenancy/Application/.../Partners/CreatePartner.cs`, `AddPartnerManager.cs`, `LinkCompanyToPartner.cs`, `UnlinkCompanyFromPartner.cs`, `ListPartners.cs`
- Modify: `Tenancy/Endpoints/.../Partners/PartnerEndpoints.cs` (grupo `/api/platform/partners`, política `ManagePlatform`)
- Modify: `Identity.Endpoints/.../Platform/PlatformDirectoryEndpoints.cs` e `PlatformCompanyOverview` (campos `PartnerId`, `PartnerName`)
- Modify: criação de empresa pela OPS (`ProvisionCompany`) com `partnerId` opcional
- Test: `tests/SipatOnline.IntegrationTests/Tenancy/Partners/PartnerOperationApiTests.cs`

**Interfaces:**
- Produces:
  - `GET /api/platform/partners` → `record PartnerOverview(Guid Id, string Key, string Name, string Cnpj, string? LogoReference, bool IsActive, int Companies, int People, DateTimeOffset CreatedAt)`.
  - `POST /api/platform/partners` `{ key, name, cnpj, manager: { name, email, password } }` → 201 com o id; cria o tenant parceiro e o primeiro gestor (`PartnerManager`, `TenantId` = parceiro). Chave em uso (empresa, parceiro, "ops") → 409 com a mesma mensagem de `KeyTaken`.
  - `POST /api/platform/partners/{id}/managers` `{ name, email, password }` → 201.
  - `PUT /api/platform/partners/{id}/status` `{ isActive }` → reaproveita o Inativar (e `TenantHostCache.Forget`).
  - `PUT /api/platform/companies/{id}/partner` `{ partnerId }` e `DELETE /api/platform/companies/{id}/partner`.
  - Auditoria: `partner.created`, `partner.manager_added`, `tenant.partner_linked`, `tenant.partner_unlinked`.
- [ ] **Step 1:** Testes:
  - `The_operation_creates_a_partner_with_its_first_manager`: POST → 201; o gestor faz login no host do parceiro e `/api/session` dá `resells: true`.
  - `A_partner_key_cannot_take_a_company_key` (Review Focus 5): POST com a chave de `CompanyOfA` → 409; com `"ops"` → 409/400 (o que `TenantKey` já faz).
  - `A_company_linked_to_a_partner_shows_it_on_the_dashboard`: PUT partner → `/api/platform/dashboard` traz `partnerName`.
  - `Linking_to_a_company_is_refused`: PUT com `partnerId` de uma empresa → 400 (`NotAPartner`).
  - Trocar o `PartnerScenario` para criar parceiros e gestores por estas rotas.
- [ ] **Step 2:** `--filter PartnerOperationApiTests` → FAIL.
- [ ] **Step 3:** Implementar; adicionar as rotas novas ao `RouteContract` se o teste de contrato pedir.
- [ ] **Step 4:** `--filter "Partner"` → PASS.
- [ ] **Step 5:** Commit `feat(parceiros): a OPS cria parceiros, gestores e liga empresas`.

### Task 8: Telas do parceiro (trocar para o Sonnet)

**Files:**
- Create: `src/Web/SipatOnline.Web/src/partners/` (`PartnerHomePage.tsx`, `PartnerCompanyCard.tsx`, `PartnerSummaryBar.tsx`, `PartnerIdentityPage.tsx`, `PartnerNav.tsx`, `api.ts`) + testes `.test.tsx`
- Modify: `src/api/session.ts` (`platformPortal` → também `partnerPortal`; `can.resell`), `src/api/http.ts` (cabeçalho de empresa também quando o gestor administra), `src/App.tsx` (rotas `/parceiro`, `/parceiro/identidade`; guard `resold`; modo empresa do gestor com `sessionStorage`; landing do gestor = `/parceiro`; faixa "Parceiro {nome} · Administrando {empresa} · Voltar ao painel")
- Modify: `CompanyAdminNav` (esconder o que o gestor não tem: administradores além de convidar, plano, ajuda e suporte; botões de responder e silenciar em Comentários; envio no chat)

**Interfaces:**
- Consumes: `GET /api/partner/companies`, `GET /api/partner/summary`, `GET/PUT /api/partner/identity`, `session.can.resell`, `TenantBranding.partnerPortal`.
- Produces: `PartnerHomePage({ seeAs?: string })` reutilizada pela OPS na Task 9; com `seeAs`, cartões sem o botão "Entrar" e sem "Nova empresa".

- [ ] **Step 1:** Testes Vitest: `PartnerHomePage` mostra um cartão por empresa com logo (ou iniciais), nome, endereço, `PlanMedal`, "31 de 50 pessoas", nome do treinamento e "64% concluído", e o botão Entrar; com `seeAs`, nenhum botão Entrar; estado vazio "Sua primeira empresa começa aqui"; na área de Comentários com `can.resell` em modo empresa, sem botão Responder.
- [ ] **Step 2:** `npm test -- partners` → FAIL.
- [ ] **Step 3:** Implementar no desenho da spec (item 5): cartão largo, um por linha, logo 64 px, linguagem do ranking/`/learning`, cor de destaque do parceiro, uma coluna no celular com `max-[…]`. Ordem: atenção primeiro (inativas por último), depois nome. Busca por nome; paginação comum acima de 100.
- [ ] **Step 4:** `npm run lint && npm test && npm run build` → sem erros.
- [ ] **Step 5:** Conferir no navegador (ambiente local do worktree): login de gestor, painel, entrar na empresa, faixa, Comentários só leitura, voltar ao painel; prints em tamanho real 1280×593 e 375×812.
- [ ] **Step 6:** Commit `feat(parceiros): painel do parceiro em cartões, identidade e modo empresa do gestor`.

### Task 9: Parceiros na tela da OPS (Sonnet)

**Files:**
- Create: `src/Web/SipatOnline.Web/src/partners/PlatformPartnersPage.tsx`, `CreatePartnerDialog.tsx`, `AddManagerDialog.tsx`, `LinkPartnerDialog.tsx` + testes
- Modify: `OperationNav.tsx` (item "Parceiros"), `App.tsx` (`/platform/parceiros`, `/platform/parceiros/:id/ver`), `companies/CompaniesTable.tsx` (coluna e filtro "Parceiro"), menu de ações da empresa ("Ligar a um parceiro" / "Desligar do parceiro"), `CreateCompanyDialog.tsx` (campo opcional Parceiro), `src/api/http.ts` (`X-Sipat-Partner` só em GET `/api/partner/*` quando em "ver como")

**Interfaces:**
- Consumes: Task 7 (rotas da OPS) e `PartnerHomePage({ seeAs })` (Task 8).

- [ ] **Step 1:** Testes Vitest: lista de parceiros em cartões com CNPJ formatado, empresas e pessoas; "Ver como o parceiro" abre o painel com a faixa "Vendo como {parceiro} · Voltar à plataforma" e sem Entrar; a tabela de empresas filtra por parceiro; `http.ts` nunca manda `X-Sipat-Partner` num PUT.
- [ ] **Step 2:** `npm test -- partners companies` → FAIL.
- [ ] **Step 3:** Implementar.
- [ ] **Step 4:** `npm run lint && npm test && npm run build`.
- [ ] **Step 5:** Conferir no navegador como operador: criar parceiro, adicionar gestor, ligar empresa, ver como o parceiro; prints em tamanho real.
- [ ] **Step 6:** Commit `feat(parceiros): menu Parceiros na OPS e ver como o parceiro`.

### Task 10: Versão, notas e PR

**Files:**
- Modify: `VERSION` (MINOR +1), `src/Web/SipatOnline.Web/src/patchNotes/releases.ts`

- [ ] **Step 1:** Placar de arquitetura (`dotnet test tests/SipatOnline.ArchitectureTests`) → PASS; `dotnet format whitespace SipatOnline.slnx --verify-no-changes --no-restore` → sem mudanças.
- [ ] **Step 2:** Entrada em `releases.ts`: "Parceiros: a SIPAT Online cria parceiros que cuidam de várias empresas, cada um com seu portal e sua marca." (texto para o operador; o participante não vê diferença).
- [ ] **Step 3:** Commit `chore: versão X.Y.0 com parceiros (etapa 1)`.
- [ ] **Step 4:** Push e PR para `dev` com o resumo, a lista do que o gestor pode e os prints; o CI roda a suíte .NET inteira.

# Fase 1 — O padrão e o módulo piloto (Tenancy): plano de implementação

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Objetivo:** criar o padrão de acesso a dados e deixar o módulo Tenancy inteiro nele, sem mudar o que as telas recebem. O padrão é: rota → caso de uso → porta → EF.

**Arquitetura:**
- Três projetos novos: `BuildingBlocks.Endpoints`, `Tenancy.Infrastructure` e `Tenancy.Endpoints`.
- O vocabulário dos planos vira núcleo compartilhado em `BuildingBlocks.Application/Plans`, com a porta de leitura `ICompanyPlans`.
- Cada ação de Tenancy vira uma classe `IUseCase<TRequest, TResponse>`.
- O banco fica atrás de portas implementadas em `Tenancy.Infrastructure`.
- As rotas só traduzem HTTP, com um tradutor único de erro.

**Tecnologia:** .NET 10, ASP.NET Core Minimal APIs, EF Core 10 + Npgsql, xUnit 2.9, Testcontainers.

**Roteiro:** `docs/superpowers/specs/2026-12-09-refatoracao-solid-design.md` (seções 6 a 9). Mapa: `docs/superpowers/specs/2026-12-09-refatoracao-mapa-de-classes.md` (seções "Fase 1").

## Restrições globais

- Regras do PR (roteiro, seção 8):
  - é refatoração;
  - contrato de rotas igual, salvo a coluna `meta=` das 17 rotas com `RequirePlan` (Tarefa 6);
  - nenhuma migration;
  - testes existentes verificam o mesmo;
  - caracterização antes de mexer em rota sem teste;
  - placar estrito: cada linha que desce ou sai é atualizada no mesmo commit.
- Três diferenças de comportamento, cada uma em commit próprio e explicada no PR:
  - a correção da auditoria (Tarefa 2);
  - o campo `code` nos 7 erros das rotas de empresa da operação, que hoje saem sem ele (Tarefa 7);
  - o campo `code`, e o código no `title`, nos erros da aparência da empresa, que hoje saem só com o `detail` (Tarefa 8).

  O front não reage a nenhum código `tenant.*` e mostra `detail ?? title` (`api.ts`), e o `detail` não muda.
- Regras P1 a P9 do roteiro valem para Tenancy:
  - rota sem `PlatformDbContext`;
  - um caso de uso por classe, `sealed`, com `HandleAsync(request, ct)` → `Result<T>`;
  - porta com até 8 métodos;
  - leitura por DTO;
  - erros num catálogo, com `ErrorKind`;
  - `Options` com `ValidateOnStart`;
  - nomes de plano só no `PlanCatalog`;
  - até 300 linhas e um tipo por arquivo, namespace igual à pasta, até 6 dependências no construtor.
  
  A P5 (filtro global) fica para a Fase 2.
- Referências permitidas:
  - `Tenancy.Endpoints` → `Tenancy.Application` + `BuildingBlocks.Endpoints`;
  - `Tenancy.Infrastructure` → `Tenancy.Application` + `SipatOnline.Infrastructure`;
  - `BuildingBlocks.Endpoints` → `BuildingBlocks.Application` + ASP.NET Core.
  
  Nada em `BuildingBlocks` referencia módulo, infraestrutura ou API.
- Mensagens ao usuário em pt-BR, copiadas como estão hoje (nenhuma palavra muda).
- CRLF. Em todo arquivo novo ou mexido, rode `dotnet format whitespace SipatOnline.slnx --no-restore --include <arquivos>` e depois `--verify-no-changes`.
- Build local com `-nodeReuse:false -p:UseSharedCompilation=false`. Nada de suíte inteira. Docker ligado só durante a rodada de integração da tarefa.
- Arquivo movido com `git mv`, para a revisão ver o movimento.
- Commit termina com `Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>`.

## Foco da revisão

1. Rota movida que perde uma convenção do grupo: tag, `RequireAuthorization`, `WithName`, limite de corpo, `/` no fim do caminho. O contrato de rotas tem de sair igual.
2. O bloqueio `FOR UPDATE` do limite de pessoas fora da transação de quem chama: o `PeopleLimit` continua recebendo o `PlatformDbContext` de quem chama.
3. Empresa desativada tem de parar de responder na hora. O `Forget` do cache de endereço não pode se perder na mudança para caso de uso.
4. Operação dentro de uma empresa (`X-Sipat-Company`): continua passando pelo `RequirePlan` e vendo a identidade da empresa com o endereço da operação.
5. Caso de uso que não resolve no contêiner da API só quebraria na primeira chamada. Um teste resolve todos.

Testes que cobrem cada item: o contrato de rotas (1); `CompanySettingsApiTests` (3) e os testes de plano e acesso de hoje (2 e 4); `UseCaseResolutionTests` (5).

## Mapa de arquivos

| Onde | O que nasce ou muda |
| --- | --- |
| `src/BuildingBlocks/Domain/.../ErrorKind.cs`, `DomainError.cs` | tipo do erro, que decide o status HTTP |
| `src/BuildingBlocks/Application/.../` | `IUseCase`, `IPlatformHost`, um tipo por arquivo (`AccountPower`, `CompanyLevel`, `ICompanyReach`, `IApplicationTransaction`) |
| `src/BuildingBlocks/Application/.../Plans/` | `CompanyPlan`, `PlanFeature`, `PlanFeatures`, `CompanyCapabilities`, `CompanyVideoQuota`, `PlanCatalog`, `ICompanyPlans` |
| `src/BuildingBlocks/Endpoints/SipatOnline.BuildingBlocks.Endpoints/` (novo) | `ErrorResults`, `ResultHttp`, `PlanGate`, `RequiresPlan` |
| `src/Modules/Tenancy/Domain/.../Tenants/TenantErrors.cs` | erros do domínio de Tenancy |
| `src/Modules/Tenancy/Application/.../` | `TenancyErrors`, casos de uso e portas em `Companies/`, `Branding/` e `Appearance/` |
| `src/Modules/Tenancy/Infrastructure/SipatOnline.Tenancy.Infrastructure/` (novo) | `TenancyModule`, `TenancyOptions`, `TenantHostCache`, `Persistence/Ef*`, `Adapters/PngLogo` |
| `src/Modules/Tenancy/Endpoints/SipatOnline.Tenancy.Endpoints/` (novo) | `TenancyEndpoints`, `Platform/`, `Branding/`, `Appearance/` |
| `src/Api/SipatOnline.Api/Endpoints/` | `TenantImageEndpoints` (GET da logo e do banner), `PlatformEndpoints` sem as rotas de empresa; saem `TenantEndpoints`, `TenantAppearanceEndpoints` e `PlanGate` |
| `docs/adr/0001-padrao-de-acesso-a-dados.md` | a decisão, com fontes |

---

### Task 1: Caracterização das rotas de empresa da operação

Hoje nenhum teste cobre `PUT .../people-limit`, `PUT .../avatar-3d` e `PUT .../status`. Os testes daqui fixam o que elas respondem antes de mexer.

**Files:**
- Create: `tests/SipatOnline.IntegrationTests/Tenancy/Companies/CompanySettingsApiTests.cs`

**Interfaces:**
- Consumes: o montador do `CompanyPlanApiTests` (fábrica, cliente da operação em `ops.localhost`, `Send` com antiforgery, criação de empresa por `POST /api/platform/companies`). Copie o que for privado de lá; não altere aquele arquivo.
- Produces: nada.

- [ ] **Step 1: Escrever os testes** (todos `[DockerFact]`, uma empresa nova por teste)
  - `People_limit_takes_a_number_or_nothing_and_refuses_the_rest`:
    - `{ maxPeople = 50 }` → 200 `{"maxPeople":50}`;
    - `{ maxPeople = (int?)null }` → 200 `{"maxPeople":null}`;
    - `0` e `1_000_001` → 400, `title` `tenant.people_limit.invalid`, `detail` "O limite de acessos deve ser um número a partir de 1, ou ficar em branco para não ter limite.";
    - empresa inexistente → 404, `title` `tenant.people_limit.not_found`.
  - `Avatar_3d_switch_shows_in_the_company_branding`:
    - `{ enabled = false }` → 200 `{"avatar3d":false}`, e `GET /api/tenant/branding` no endereço da empresa traz `avatar3d` false;
    - `true` → 200 e `avatar3d` true;
    - empresa inexistente → 404 `tenant.avatar_3d.not_found`.
  - `A_deactivated_company_stops_answering_at_once_and_comes_back`:
    - `{ isActive = false }` → 200 `{"isActive":false}`, e `GET /api/tenant/branding` no endereço da empresa → 404 na mesma hora;
    - `true` → 200, e o GET volta a 200;
    - empresa inexistente → 404 `tenant.status.not_found`.
  - `A_company_created_with_plan_and_limit_keeps_both`:
    - `POST` com `plan = "Ouro"` e `maxPeople = 30` → 201;
    - `PUT .../people-limit` com 30 de novo → 200;
    - `POST` com `maxPeople = 0` → 400 `tenant.people_limit.invalid`, mesmo `detail`;
    - `POST` com `plan = "Platina"` → 400 `tenant.plan.invalid`, `detail` "Escolha um plano válido: Bronze, Prata, Ouro ou Diamante.".
  - `Operator_changes_leave_an_audit_trail`: depois de `PUT plan`, `PUT people-limit` (valor novo), `PUT avatar-3d` (valor novo) e `PUT status` (valor novo), contar em `AuditEntries` as ações abaixo. Os números fixam o que acontece hoje:

    | Ação | Registros hoje |
    | --- | --- |
    | `tenant.plan.changed` | 0 |
    | `tenant.people_limit.changed` | 0 |
    | `tenant.avatar_3d.disabled` | 1 |
    | `tenant.deactivated` | 0 |

    A auditoria é escrita depois do `SaveChanges`, e o `EfAuditTrail` só adiciona o registro ao contexto. A Tarefa 2 corrige isso.
  - `Appearance_refusals_keep_their_status_and_message`: num cliente admin de empresa Ouro, cada `PUT /api/tenant/branding/appearance` abaixo responde o status e o `detail` de hoje. O `CompanyAccessApiTests` só confere o status de três recusas do banner.

    | Pedido | Status | `detail` |
    | --- | --- | --- |
    | logo e `removeLogo` juntos | 400 | "Escolha entre enviar uma logo ou remover a atual." |
    | logo com 349.529 caracteres | 413 | "Envie uma logo PNG de até 256 KB." |
    | logo que não é base64 | 400 | "O arquivo da logo não é válido." |
    | logo com 349.528 caracteres (262.146 bytes) | 413 | "Envie uma logo PNG de até 256 KB." |
    | logo que não é PNG | 400 | "Envie um PNG válido de até 256 KB e 2000 × 2000 pixels." |
    | banner e `removeBanner` juntos | 400 | "Escolha entre enviar um banner ou remover o atual." |
    | banner que não é base64 | 400 | "O arquivo do banner não é válido." |
    | banner com 1.500.001 bytes | 413 | "Envie um banner de até 1,5 MB." |
    | banner que não é imagem | 400 | "Envie um banner em PNG, JPEG ou WebP de até 1,5 MB." |
    | cor `"azul"` | 400 | a mensagem de `TenantBranding.Create` para cor inválida |
  - Os testes não conferem a ausência de `code`, que muda nas Tarefas 7 e 8. Nas recusas da aparência também não conferem o `title`, que hoje é o padrão do status e passa a ser o código (Tarefa 8); nas rotas da operação o `title` já é o código e fica.
- [ ] **Step 2: Rodar.** `dotnet test tests/SipatOnline.IntegrationTests --filter "FullyQualifiedName~CompanySettingsApiTests"`. Expected: 5 passam (caracterização: fixa o que existe).
- [ ] **Step 3: Morder.** Troque um status esperado (por exemplo 404 → 403), rode, veja falhar e desfaça.
- [ ] **Step 4: Formatar e commitar.** `test(tenancy): the operator's company settings keep what they answer today`.

### Task 2: A auditoria das mudanças de plano, limite e status é gravada

**Files:**
- Modify: `src/Infrastructure/SipatOnline.Infrastructure/Tenancy/TenantPlanService.cs` (`SetAsync`, `SetMaxPeopleAsync`, `SetActiveAsync`)
- Modify: `tests/SipatOnline.IntegrationTests/Tenancy/Companies/CompanySettingsApiTests.cs`

- [ ] **Step 1: Mudar o teste** `Operator_changes_leave_an_audit_trail` para esperar 1 registro de cada ação.
- [ ] **Step 2: Rodar.** Expected: FAIL, com 0 registros em `tenant.plan.changed`.
- [ ] **Step 3: Corrigir.** Nos três métodos, `audit.WriteAsync` passa para antes do `db.SaveChangesAsync`, como já faz o `SetAvatar3dAsync`. Mantenha o comentário "written before the save, so that the two go to the database together".
- [ ] **Step 4: Rodar** o `CompanySettingsApiTests` e o `CompanyPlanApiTests`. Expected: passam.
- [ ] **Step 5: Commitar.** `fix(tenancy): plan, people limit and status changes keep their audit record`.

### Task 3: ADR 0001, BuildingBlocks com um tipo por arquivo e `ErrorKind`

**Files:**
- Create: `docs/adr/0001-padrao-de-acesso-a-dados.md`
- Create: `src/BuildingBlocks/Domain/SipatOnline.BuildingBlocks.Domain/ErrorKind.cs`
- Modify: `src/BuildingBlocks/Domain/SipatOnline.BuildingBlocks.Domain/DomainError.cs`
- Create: em `src/BuildingBlocks/Application/SipatOnline.BuildingBlocks.Application/`, os arquivos `AccountPower.cs`, `CompanyLevel.cs`, `ICompanyReach.cs` (saem de `CompanyReach.cs`) e `IApplicationTransaction.cs` (sai de `IApplicationUnitOfWork.cs`)
- Modify: `tests/SipatOnline.ArchitectureTests/Baselines/scoreboard.txt` (saem as linhas `file-types` dos dois arquivos)
- Test: `tests/SipatOnline.Domain.UnitTests/BuildingBlocks/DomainErrorTests.cs`

**Interfaces:**
- Produces:
  - `public enum ErrorKind { Validation, Forbidden, NotFound, Conflict, Gone, TooLarge, Unprocessable, TooManyRequests, Unavailable }`;
  - `public sealed record DomainError(string Code, string Message, ErrorKind Kind = ErrorKind.Validation)`.

  As 201 criações de hoje continuam compilando.

- [ ] **Step 1: Teste** `An_error_is_a_validation_error_unless_it_says_otherwise`:
  - `new DomainError("a", "b").Kind == ErrorKind.Validation`;
  - `new DomainError("a", "b", ErrorKind.NotFound).Kind == ErrorKind.NotFound`.
- [ ] **Step 2: Rodar.** `dotnet test tests/SipatOnline.Domain.UnitTests --filter "FullyQualifiedName~DomainErrorTests"`. Expected: não compila (`Kind` não existe).
- [ ] **Step 3: Implementar** o `ErrorKind` e o parâmetro em `DomainError`. Separar os quatro tipos em arquivos próprios, sem mudar nada dentro deles.
- [ ] **Step 4: Escrever o ADR.** Contexto: o que o roteiro mediu. Decisão:
  - o padrão P1 a P9 e os nomes;
  - `IUseCase`;
  - portas `I<Coisa>Store` (escrita) e `I<Assunto>Queries` (leitura, DTO);
  - catálogo de erros com `ErrorKind` e um tradutor;
  - `Options` para o que se configura e constante para regra de negócio;
  - vocabulário dos planos como núcleo compartilhado;
  - `Add<Módulo>Module` e `Map<Módulo>Endpoints`.

  Alternativas descartadas, com motivo: MediatR, repositório genérico e manter os serviços. Consequências, e as fontes do roteiro (seção 12).
- [ ] **Step 5: Rodar** os testes do Domain e de arquitetura. Expected: passam. O placar acusa as duas linhas `file-types` que saíram; apague-as.
- [ ] **Step 6: Commitar.** `refactor(building-blocks): one type per file and an error says which kind it is`.

### Task 4: `BuildingBlocks.Endpoints`, tradutor único e `IUseCase`

**Files:**
- Create: `src/BuildingBlocks/Endpoints/SipatOnline.BuildingBlocks.Endpoints/SipatOnline.BuildingBlocks.Endpoints.csproj` (`FrameworkReference Microsoft.AspNetCore.App` e `ProjectReference` para `BuildingBlocks.Application`)
- Create: `.../ErrorResults.cs`, `.../ResultHttp.cs`
- Create: `src/BuildingBlocks/Application/SipatOnline.BuildingBlocks.Application/IUseCase.cs`
- Create: `src/Infrastructure/SipatOnline.Infrastructure/UseCaseRegistration.cs`
- Modify: `SipatOnline.slnx` (pasta `/src/BuildingBlocks/Endpoints/`), `tests/SipatOnline.Application.UnitTests/*.csproj` e `tests/SipatOnline.ArchitectureTests/*.csproj` (referência ao projeto novo), `tests/SipatOnline.ArchitectureTests/ModuleDependencyTests.cs`
- Test: `tests/SipatOnline.Application.UnitTests/Endpoints/ErrorResultsTests.cs`, `tests/SipatOnline.IntegrationTests/Platform/UseCaseRegistrationTests.cs` (sem Docker)

**Interfaces:**
- Produces:
  - `public interface IUseCase<in TRequest, TResponse> { Task<Result<TResponse>> HandleAsync(TRequest request, CancellationToken cancellationToken); }`;
  - `public static class ErrorResults`, com:
    - `IResult Problem(DomainError error)`: status pelo `Kind`, `title` = código, `detail` = mensagem e extensão `code`;
    - `int StatusOf(ErrorKind kind)`;
  - `public static class ResultHttp { IResult ToHttp<T>(this Result<T> result, Func<T, IResult> success) }`;
  - `public static IServiceCollection AddUseCases(this IServiceCollection services, Assembly assembly)`. Registra como `Scoped` toda classe concreta que implementa `IUseCase<,>`, por ela mesma e pela interface.

- [ ] **Step 1: Testes.**
  - `Each_kind_answers_with_its_status` (`Theory`): Validation → 400, Forbidden → 403, NotFound → 404, Conflict → 409, Gone → 410, TooLarge → 413, Unprocessable → 422, TooManyRequests → 429, Unavailable → 503.
  - `The_problem_carries_code_title_and_detail`: `Assert.IsType<ProblemHttpResult>`. `ProblemDetails.Title`, `Detail` e `Extensions["code"]` iguais ao erro.
  - `Registers_each_use_case_as_itself_and_as_its_interface`: um `SampleUseCase` do próprio assembly de teste resolve das duas formas num escopo.
  - `BuildingBlocks_reference_no_module_infrastructure_or_api`: os três assemblies de BuildingBlocks não referenciam `SipatOnline.*.Application` dos módulos, `SipatOnline.Infrastructure` nem `SipatOnline.Api`.
- [ ] **Step 2: Rodar.** Expected: não compila (tipos não existem).
- [ ] **Step 3: Implementar.**
- [ ] **Step 4: Rodar** o `Application.UnitTests`, o `ArchitectureTests` e o `UseCaseRegistrationTests`. Expected: passam. O `Reads_every_product_assembly` passa a listar `SipatOnline.BuildingBlocks.Endpoints`.
- [ ] **Step 5: Commitar.** `feat(building-blocks): one error translator, use cases and their registration`.

### Task 5: Projetos `Tenancy.Infrastructure` e `Tenancy.Endpoints`, com a infraestrutura de Tenancy movida

**Files:**
- Create: os dois `.csproj`:
  - `Tenancy.Infrastructure` → `Tenancy.Application` + `SipatOnline.Infrastructure`;
  - `Tenancy.Endpoints` → `Tenancy.Application` + `BuildingBlocks.Endpoints`, com `FrameworkReference`.
- Move (`git mv`):
  - `Infrastructure/.../Tenancy/EfTenantStore.cs` → `Tenancy.Infrastructure/Persistence/EfTenantStore.cs`;
  - `TenantHostCache.cs` → `Tenancy.Infrastructure/TenantHostCache.cs`.
- Create: `Tenancy.Infrastructure/TenancyModule.cs`, `Tenancy.Endpoints/TenancyEndpoints.cs`
- Modify:
  - `InfrastructureServiceCollectionExtensions.cs`: saem os registros de `TenantHostCache`, `ITenantStore`, `TenantProvisioningService`, `TenantBrandingService` e do validador de identidade visual;
  - `Program.cs`, `SipatOnline.Api.csproj`, `SipatOnline.slnx`, os `.csproj` de teste;
  - `ModuleDependencyTests.cs`;
  - quem usa `SipatOnline.Infrastructure.Tenancy.TenantHostCache` com o nome completo: `PlatformEndpoints`, `TenantResolutionMiddleware`.

**Interfaces:**
- Produces:
  - `public static IServiceCollection AddTenancyModule(this IServiceCollection services, IConfiguration configuration)`;
  - `public static IEndpointRouteBuilder MapTenancyEndpoints(this IEndpointRouteBuilder endpoints)`, que fica vazio até a Tarefa 7.

  O `Program.cs` chama os dois.

- [ ] **Step 1: Teste** `Module_layers_point_one_way`, com cinco conferências:
  - `Tenancy.Application` não referencia `Tenancy.Infrastructure`, `Tenancy.Endpoints` nem `SipatOnline.Infrastructure`;
  - `Tenancy.Endpoints` não referencia `SipatOnline.Infrastructure`, `Tenancy.Infrastructure` nem `SipatOnline.Api`;
  - `Tenancy.Infrastructure` não referencia `SipatOnline.Api` nem `Tenancy.Endpoints`;
  - no `Reads_every_product_assembly` entram `SipatOnline.Tenancy.Infrastructure` e `SipatOnline.Tenancy.Endpoints`;
  - a regra de `TenantHostCache` em `EfTenantStore` não muda.
- [ ] **Step 2: Rodar.** Expected: não compila ou falha (assemblies não existem).
- [ ] **Step 3: Criar os projetos, mover e registrar.** O `TenancyModule` registra exatamente o que saiu do `InfrastructureServiceCollectionExtensions`, com o mesmo tempo de vida.
- [ ] **Step 4: Rodar**, sem Docker: `ArchitectureTests` e `RouteContractTests|TenantInventoryTests`. Com Docker: `CompanySettingsApiTests|CompanyAccessApiTests`. Expected: passam. O contrato de rotas não muda. Se um arquivo movido tinha linha no placar, a linha troca de caminho.
- [ ] **Step 5: Commitar.** `refactor(tenancy): its own infrastructure and endpoints projects`.

### Task 6: Vocabulário dos planos no núcleo, `ICompanyPlans` e `PlanGate` em `BuildingBlocks.Endpoints`

**Files:**
- Create, em `src/BuildingBlocks/Application/SipatOnline.BuildingBlocks.Application/Plans/`:
  - `CompanyPlan.cs`, `PlanFeature.cs`, `PlanFeatures.cs`, `CompanyCapabilities.cs`, `CompanyVideoQuota.cs`: conteúdo de hoje, um tipo por arquivo;
  - `PlanCatalog.cs`, com o `TryParse` de hoje mais `Names`;
  - `ICompanyPlans.cs`.
- Delete: `src/Infrastructure/SipatOnline.Infrastructure/Tenancy/CompanyPlan.cs`. O `IsReadyTheme` sai: ninguém usa.
- Create: `Tenancy.Infrastructure/Persistence/EfCompanyPlans.cs`
- Move: `src/Api/SipatOnline.Api/Endpoints/PlanGate.cs` → `src/BuildingBlocks/Endpoints/SipatOnline.BuildingBlocks.Endpoints/PlanGate.cs`
- Create: `.../RequiresPlan.cs`
- Modify:
  - `TenantPlanService`: `GetAsync`, `CurrentAsync` e `CapabilitiesAsync` passam a delegar ao `ICompanyPlans`;
  - os lambdas de rota que só leem o plano recebem `ICompanyPlans`: `CertificateTemplate`, `CompanyVideo`, `LearningEngagement`, `SipatPlan`, `TrainingEditor`, `TenantEndpoints` e `TenantAppearanceEndpoints`;
  - os nomes completos `SipatOnline.Infrastructure.Tenancy.<Tipo do plano>` passam para o nome curto;
  - `<Using Include="SipatOnline.BuildingBlocks.Application.Plans" />` em `Api`, `Infrastructure` e `Tenancy.*`; `<Using Include="SipatOnline.BuildingBlocks.Endpoints" />` em `Api`;
  - `tests/SipatOnline.IntegrationTests/Baselines/route-contract.txt`.
- Test: `tests/SipatOnline.Application.UnitTests/Plans/PlanCatalogTests.cs`

**Interfaces:**
- Produces:
  - `ICompanyPlans { Task<CompanyPlan> GetAsync(Guid tenantId, CancellationToken cancellationToken); Task<CompanyPlan> CurrentAsync(CancellationToken cancellationToken); Task<CompanyCapabilities> CapabilitiesAsync(CancellationToken cancellationToken); }`;
  - `PlanCatalog.TryParse(string? value, out CompanyPlan plan)`;
  - `PlanCatalog.Names` = `"Bronze, Prata, Ouro ou Diamante"`;
  - `public sealed record RequiresPlan(PlanFeature Feature)`.

  O `RequirePlan` continua adicionando o filtro e passa também a adicionar `new RequiresPlan(feature)` como metadado.

- [ ] **Step 1: Testes.**
  - `Plan_names_read_without_case_and_nothing_else`:
    - `"Bronze"`, `"prata"`, `"OURO"` e `"Diamante"` são aceitos;
    - `"Platina"`, `""`, `null` e `"7"` são recusados (`Enum.IsDefined`);
    - `null` deixa `Bronze`.
  - `Names_list_every_plan_in_order`: `PlanCatalog.Names` é igual ao texto acima.
- [ ] **Step 2: Rodar.** Expected: não compila.
- [ ] **Step 3: Mover e implementar.** O `EfCompanyPlans` usa as mesmas consultas do `TenantPlanService` de hoje e é registrado no `TenancyModule`.
- [ ] **Step 4: Rodar o `RouteContractTests`.** Expected: falha. As 17 linhas com `RequirePlan` ganham `meta=RequiresPlan { Feature = … }`, e nada mais muda. Confira o `.received.txt` linha a linha e copie-o sobre a base.
- [ ] **Step 5: Rodar** o `Application.UnitTests`, o `ArchitectureTests` e o contrato. Com Docker: `CompanyPlanApiTests|CompanySettingsApiTests|CrossCompanyProbeTests`. Expected: passam.
- [ ] **Step 6: Commitar.** `refactor(plans): the plan vocabulary is shared, read through one port, and each gated route shows its plan`.

### Task 7: Casos de uso das empresas da operação e as rotas em `Tenancy.Endpoints`

**Files:**
- Create, em `src/Modules/Tenancy/Application/SipatOnline.Tenancy.Application/`:
  - `TenancyErrors.cs`;
  - em `Companies/`: `ListCompanies.cs`, `ListCompaniesQuery.cs`, `ProvisionCompany.cs`, `CreateCompany.cs`, `CreateCompanyResult.cs` (se precisar), `ChangeCompanyPlan.cs`, `ChangeCompanyPlanCommand.cs`, `ChangeCompanyPeopleLimit.cs`, `ChangeCompanyPeopleLimitCommand.cs`, `ChangeCompanyAvatar3d.cs`, `ChangeCompanyAvatar3dCommand.cs`, `ChangeCompanyStatus.cs`, `ChangeCompanyStatusCommand.cs`, `ICompanySettingsStore.cs`, `CompanySettings.cs`, `CompanyPeopleLimit.cs`.
- Delete: `Provisioning/TenantProvisioningService.cs`. Vira `ListCompanies` e `ProvisionCompany`; os testes dele passam para esses dois.
- Create: `Tenancy.Infrastructure/Persistence/EfCompanySettingsStore.cs`
- Create: em `Tenancy.Endpoints/Platform/`, os arquivos `PlatformCompanyEndpoints.cs`, `ChangeCompanyPlanRequest.cs`, `ChangePeopleLimitRequest.cs`, `ChangeAvatar3dRequest.cs`, `ChangeCompanyStatusRequest.cs` (os quatro records saem de `PlatformEndpoints.cs`)
- Modify:
  - `PlatformEndpoints.cs`: saem as 6 rotas de empresa (lista, criação, plano, limite, 3D e status). As de identidade, funcionários, painel e usuários ficam, com o mesmo grupo `/api/platform/companies` para funcionários;
  - `TenantPlanService.cs`: saem `SetAsync`, `SetMaxPeopleAsync`, `SetAvatar3dAsync` e `SetActiveAsync`;
  - `PeopleLimit.cs`: `Maximum`, `ErrorCode` e `Message` delegam ao `CompanyPeopleLimit`;
  - `TenancyModule`, `TenancyEndpoints`.
- Test: `tests/SipatOnline.Application.UnitTests/Tenancy/Companies/*Tests.cs`, com fakes no mesmo arquivo como no `TenantBrandingServiceTests`

**Interfaces:**
- Consumes: `IUseCase`, `ErrorResults`/`ResultHttp`, `ICompanyPlans`, `PlanCatalog`, `ErrorKind`.
- Produces:
  - `ICompanySettingsStore { Task<CompanySettings?> FindAsync(Guid companyId, CancellationToken cancellationToken); Task SaveAsync(CompanySettings settings, CancellationToken cancellationToken); }`;
  - `CompanySettings(Guid Id, string Key, CompanyPlan Plan, int? MaxPeople, bool Avatar3dDisabled, bool IsActive)`.
  - `SaveAsync` grava o que mudou num `SaveChanges`, junto com a auditoria escrita antes, e faz `TenantHostCache.Forget(Key)` quando o status muda.
  - Casos de uso:

    | Caso de uso | Entrada | Saída |
    | --- | --- | --- |
    | `ListCompanies` | `ListCompaniesQuery` | `IReadOnlyList<TenantSummary>` |
    | `ProvisionCompany` | `CreateTenantRequest` | `TenantSummary` |
    | `CreateCompany` | `CreateTenantRequest` | `TenantSummary` |
    | `ChangeCompanyPlan` | `ChangeCompanyPlanCommand(Guid CompanyId, string? Plan)` | `CompanyPlan` |
    | `ChangeCompanyPeopleLimit` | `ChangeCompanyPeopleLimitCommand(Guid CompanyId, int? MaxPeople)` | `int?` |
    | `ChangeCompanyAvatar3d` | `ChangeCompanyAvatar3dCommand(Guid CompanyId, bool Enabled)` | `bool` |
    | `ChangeCompanyStatus` | `ChangeCompanyStatusCommand(Guid CompanyId, bool IsActive)` | `bool` |

    `CreateCompany` faz, em ordem: plano válido, limite válido, `ProvisionCompany`, `ChangeCompanyPlan` (sem plano: Bronze) e `ChangeCompanyPeopleLimit` (só com limite). São os mesmos passos e a mesma auditoria de hoje.
  - `TenancyErrors` tem um membro por código de hoje, com a mesma mensagem e este `Kind`:
    - `tenant.plan.invalid`, `tenant.people_limit.invalid` e `tenant.provisioning.actor_required`: `Validation`;
    - `*.forbidden`: `Forbidden`;
    - `*.not_found`: `NotFound`;
    - `tenant.key.duplicate` e `tenant.people_limit.reached`: `Conflict`.

    A mensagem de `tenant.plan.invalid` é montada com `PlanCatalog.Names`.
  - `CompanyPeopleLimit` em `Companies/`: `Maximum = 1_000_000`, `ErrorCode = "tenant.people_limit.reached"`, `bool IsValid(int? maxPeople)` e o `Message(limit, room, told)` de hoje.

- [ ] **Step 1: Testes de unidade** (um arquivo por caso de uso). Em cada um:
  - quem não é a operação, ou é a operação dentro de uma empresa → `Forbidden`, com o código de hoje;
  - empresa inexistente → `NotFound`;
  - sem mudança → sucesso e nenhum registro de auditoria, salvo o plano, que hoje registra sempre (a criação conta com isso);
  - com mudança → um registro, com a ação de hoje, escrito antes do `SaveAsync` (o fake guarda a ordem).

  Específicos:
  - `ChangeCompanyPlan`: nome inválido → `tenant.plan.invalid` antes de consultar a operação, como a rota faz hoje.
  - `ChangeCompanyPeopleLimit`: a ordem é proibido, inválido, inexistente, como hoje.
  - `ChangeCompanyStatus`: o resultado traz o `IsActive` pedido.
  - `CreateCompany`: sem plano chama `ChangeCompanyPlan` com Bronze; sem limite não chama `ChangeCompanyPeopleLimit`.
- [ ] **Step 2: Rodar.** Expected: não compila.
- [ ] **Step 3: Implementar** os casos de uso, a porta e as rotas.
  - As rotas mantêm o grupo, `WithTags("Company provisioning")`, `RequireAuthorization("ManagePlatform")`, o mesmo `WithName` e os mesmos corpos de sucesso: `new { plan = … }`, `new { maxPeople }`, `new { avatar3d }`, `new { isActive }` e o `Created` com o endereço.
  - Os erros saem pelo `ErrorResults.Problem`. Fica igual o status, o `title` e o `detail`, e passa a vir o `code`.
- [ ] **Step 4: Rodar.** Sem Docker: `Application.UnitTests`, `ArchitectureTests` e `RouteContractTests` (o contrato não muda). Com Docker: `CompanySettingsApiTests|CompanyPlanApiTests|PlatformApiTests|CompanyAccessApiTests|EmptyPlatformApiTests`. Expected: passam. As linhas do placar que mudaram são atualizadas, e nenhuma sobe.
- [ ] **Step 5: Commitar em dois commits.**
  - `refactor(tenancy): the operator's company actions are use cases behind one store`;
  - `refactor(tenancy): errors from the company routes carry their code like every other error`. Neste fica só a troca para `ErrorResults` nas rotas que não tinham `code`, separado para a revisão ver.

### Task 8: Identidade visual, aparência e imagens como casos de uso

**Files:**
- Create: `src/BuildingBlocks/Application/SipatOnline.BuildingBlocks.Application/IPlatformHost.cs`; `src/Infrastructure/SipatOnline.Infrastructure/PlatformHost.cs`
- Create, em `Tenancy.Application/Branding/`: `GetCompanyBranding.cs`, `GetCompanyBrandingQuery.cs`, `UpdateCompanyBranding.cs`, `ICompanyBrandingQueries.cs`, `CompanyBrandingView.cs`. Delete: `TenantBrandingService.cs`; os testes dele passam para os dois casos de uso.
- Create, em `Tenancy.Application/Appearance/`: `ChangeCompanyAppearance.cs`, `ChangeCompanyAppearanceCommand.cs`, `ICompanyAppearanceStore.cs`, `ILogoValidator.cs`, `GetCompanyLogo.cs`, `GetCompanyBanner.cs`, `ICompanyImages.cs`, `CompanyImage.cs`, `TenantImageLimits.cs`
- Move: `PortalBannerValidator.cs` → `Tenancy.Application/Appearance/` (é puro), e o `TenantBannerReference` em arquivo próprio
- Create, em `Tenancy.Infrastructure/Persistence/`: `EfCompanyBrandingQueries.cs`, `EfCompanyAppearanceStore.cs`, `EfCompanyImages.cs`. `Tenancy.Infrastructure/Adapters/PngLogo.cs` implementa `ILogoValidator` chamando o `PngLogoValidator`, que fica em `SipatOnline.Infrastructure/Tenancy`: ele decodifica a imagem com o PdfSharp, e o avatar do Engagement também o usa.
- Create, em `Tenancy.Endpoints`:
  - `Branding/TenantBrandingEndpoints.cs` (GET e PUT `/api/tenant/branding`);
  - `Appearance/TenantAppearanceEndpoints.cs` (PUT `/api/tenant/branding/appearance`) e `Appearance/TenantAppearanceRequest.cs`.
- Create: `src/Api/SipatOnline.Api/Endpoints/TenantImageEndpoints.cs`, com o GET da logo e do banner pelo `LightPicture`, chamando os casos de uso.
- Delete: `src/Api/SipatOnline.Api/Endpoints/TenantEndpoints.cs`, `TenantAppearanceEndpoints.cs`
- Create: `src/Modules/Tenancy/Domain/SipatOnline.Tenancy.Domain/Tenants/TenantErrors.cs`. As mensagens de `Tenant`, `TenantBranding`, `TenantKey` e `TenantName` vão para lá, sem mudar texto nem código.

**Interfaces:**
- Produces:
  - `IPlatformHost { bool Matches(string host); }`;
  - casos de uso:

    | Caso de uso | Entrada | Saída |
    | --- | --- | --- |
    | `GetCompanyBranding` | `GetCompanyBrandingQuery(bool OnPlatformHost)` | `TenantBrandingResponse` |
    | `UpdateCompanyBranding` | `UpdateTenantBrandingRequest` | `TenantBrandingResponse` |
    | `ChangeCompanyAppearance` | `ChangeCompanyAppearanceCommand(string PrimaryColor, string SecondaryColor, string? LogoBase64, bool RemoveLogo, string? BannerBase64, bool RemoveBanner)` | `TenantBrandingResponse` |
    | `GetCompanyLogo` | `string Key` | `CompanyImage?` |
    | `GetCompanyBanner` | `string Key` | `CompanyImage?` |

  - `ICompanyBrandingQueries.FindAsync(TenantId, ct)` → `CompanyBrandingView?`, com a identidade visual, o plano, `Avatar3dDisabled` e o tamanho do banner, numa consulta só, como hoje;
  - `ICompanyAppearanceStore`, com até 4 métodos: ler a aparência de hoje e gravar logo, banner e identidade visual, salvos no commit da transação;
  - `ICompanyImages.FindLogoAsync(string key, ct)` e `FindBannerAsync(string key, ct)` → `CompanyImage?`;
  - `ILogoValidator.IsValid(byte[] png)`;
  - `TenantImageLimits`: os números de hoje (logo 256 KB e 2000 px, base64 até `349_528`, banner 1,5 MB, larguras 640 e 1600).

- [ ] **Step 1: Testes de unidade.**
  - `GetCompanyBranding`:
    - endereço da operação sem empresa → identidade da plataforma (`"platform"`, `"SIPAT Online"`, cores padrão, `PlatformPortal` true);
    - plano sem `CustomBranding` → cores padrão, sem logo e sem banner;
    - com banner → `/api/tenant/banner/{key}?v={tamanho em hexa}`;
    - `Avatar3d` = não desligado;
    - a operação dentro da empresa recebe `PlatformPortal` true com a identidade da empresa.
  - `ChangeCompanyAppearance`: cada recusa na ordem de hoje, com o código e a mensagem copiados da rota atual:
    - sem plano;
    - sem empresa ou ator;
    - logo e remover juntos;
    - logo grande demais;
    - base64 inválido;
    - PNG inválido;
    - e as quatro do banner.

    No sucesso, a referência da logo é `/api/tenant/logo/{key}?v={16 primeiros hexa do SHA-256}`, e a auditoria `tenant.appearance.updated` é escrita antes do commit.
  - `UpdateCompanyBranding`: os casos do `TenantBrandingServiceTests` de hoje.
- [ ] **Step 2: Rodar.** Expected: não compila.
- [ ] **Step 3: Implementar.**
  - As rotas mantêm grupo, tag (`"Tenant"`), políticas, `RequestSizeLimit(2_400_000)` e os cabeçalhos `Cache-Control` e `X-Content-Type-Options` da logo e do banner.
  - O PUT de aparência sem o plano responde `PlanGate.Refused(PlanFeature.Branding, "Logo e cores da empresa estão disponíveis a partir do plano Ouro.", "tenant.branding.unavailable")`, como hoje.
- [ ] **Step 4: Rodar.** Sem Docker: `Application.UnitTests`, `Domain.UnitTests`, `ArchitectureTests` e `RouteContractTests`. Com Docker: `CompanyAccessApiTests|CompanyPlanApiTests|OpenDoorsTests|IdentityApiTests|PlatformApiTests|CrossCompanyProbeTests`. Expected: passam.
  - No placar saem as linhas `endpoint-database` de `TenantEndpoints.cs` e `TenantAppearanceEndpoints.cs`, e a linha `constructor-dependencies` do `TenantBrandingService`.
  - Nenhuma linha nova para arquivo de Tenancy.
- [ ] **Step 5: Commitar.** `refactor(tenancy): branding, appearance and images are use cases and the routes hold no database`.

### Task 9: `Options`, constantes e as travas `timespans`, `urls` e `plan-names` (C#)

**Files:**
- Create: `Tenancy.Infrastructure/TenancyOptions.cs`, com seção `SipatOnline:Tenancy`, `HostCacheLifetime` padrão de 30 segundos, validado maior que zero e `ValidateOnStart`
- Modify: `TenantHostCache.cs`, que lê a duração das `Options`; `TenancyModule.cs`
- Modify: `tests/SipatOnline.ArchitectureTests/Scoreboard/CodeHygieneRules.cs` e `CodeHygieneTests.cs`; `Baselines/scoreboard.txt`
- Test: `tests/SipatOnline.IntegrationTests/TenancyOptionsTests.cs` (sem Docker)

**Interfaces:**
- Produces:
  - `CodeHygieneRules.Timespans()`, `Urls()` e `PlanNamesInCSharp()` → `IReadOnlyDictionary<string, int>`, só com os arquivos acima de zero;
  - o `ReportOnly()` passa a ter `colors`, `messages`, `tenant-filters` e `plan-names-ts`.

- [ ] **Step 1: Testes.**
  - `Host_cache_lifetime_must_be_positive`: um host com `SipatOnline:Tenancy:HostCacheLifetime=00:00:00` não sobe e diz o nome da chave.
  - `Timespans_outside_options_do_not_grow`, `Urls_outside_options_do_not_grow` e `Plan_names_in_csharp_do_not_grow`: `ScoreboardFile.Load().Enforce(...)` com limite 0.
- [ ] **Step 2: Rodar.** Expected: o primeiro falha (sobe sem validar); os três do placar falham porque não há linhas.
- [ ] **Step 3: Implementar.**
  - Gerar as linhas pelo `.received.txt` e conferir que nenhum arquivo de `src/Modules/Tenancy` aparece. Se aparecer, tire o valor para `Options` ou constante antes de gravar a base.
  - Atualizar a tabela do placar no roteiro (seção 10), com os números novos e a coluna "trava desde".
- [ ] **Step 4: Rodar** o `ArchitectureTests` e o `TenancyOptionsTests`. Expected: passam.
- [ ] **Step 5: Commitar.** `refactor(tenancy): its timings are options, and timespans, urls and plan names stop growing`.

### Task 10: P1 a P9 em Tenancy e todo caso de uso resolve

**Files:**
- Create: `tests/SipatOnline.ArchitectureTests/TenancyPatternTests.cs`
- Create: `tests/SipatOnline.IntegrationTests/Platform/UseCaseResolutionTests.cs` (sem Docker)
- Modify: `docs/superpowers/specs/2026-12-09-refatoracao-mapa-de-classes.md`, onde os destinos mudaram por decisão desta fase

- [ ] **Step 1: Testes.**
  - `Tenancy_has_no_allowance_on_the_scoreboard`: nenhuma linha do `scoreboard.txt` tem chave em `src/Modules/Tenancy/` ou tipo `SipatOnline.Tenancy.`.
  - `Tenancy_namespaces_follow_the_folders`: em cada `.cs` de `src/Modules/Tenancy`, o `namespace X;` é o nome do projeto mais as pastas.
  - `Tenancy_errors_live_in_their_catalogs`: nenhum `new DomainError(` em Tenancy fora de `TenancyErrors.cs` e `TenantErrors.cs`.
  - `Use_cases_are_sealed_and_do_one_thing`: toda classe que implementa `IUseCase<,>` é `sealed` e tem um só método público, o `HandleAsync`.
  - `Every_use_case_resolves_from_the_api`: num escopo do `SipatOnlineApiFactory` sem banco, cada `IUseCase<,>` dos assemblies de produto resolve.
- [ ] **Step 2: Rodar.** Expected: passam se as tarefas anteriores seguiram o padrão. Qualquer falha é corrigida no código, não no teste.
- [ ] **Step 3: Morder.** Deixe um `new DomainError(` num caso de uso e veja `Tenancy_errors_live_in_their_catalogs` falhar. Desfaça.
- [ ] **Step 4: Rodar** o `ArchitectureTests` e o `UseCaseResolutionTests`. Expected: passam.
- [ ] **Step 5: Commitar.** `test(tenancy): the pilot module keeps the pattern`.

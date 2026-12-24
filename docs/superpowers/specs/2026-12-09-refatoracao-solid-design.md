# Roteiro de refatoração do SIPAT Online

**Data:** 09/12/2026 · **Base:** `origin/dev` `01c45636` (versão 1.37.0) · **Situação:** feito. Em 24/12/2026 está tudo na `dev`. Em produção, na 1.71.1, está tudo menos a segunda revisão (os PRs a partir do [PR 505](https://github.com/healthfy-app/sipat-online/pull/505))

**Como ler:** as seções 1 a 8 e o texto de cada fase são o plano de 09/12/2026. O que existe hoje está nos blocos "Como ficou", na coluna de 24/12/2026 do placar (seção 10) e nas decisões da seção 12. Os números de hoje foram medidos na `dev`, no commit `2bc39efc`, com os PRs até o [PR 514](https://github.com/healthfy-app/sipat-online/pull/514) dentro.

**Anexos:**
- [Mapa de classes](2026-12-09-refatoracao-mapa-de-classes.md): os 821 tipos do back-end e os 321 arquivos do front, um por linha, com destino e o que muda.
- [Plano da Fase 0](../plans/2026-12-09-refatoracao-fase-0-rede-de-seguranca.md)

## 1. O pedido e o porquê

O que você pediu:
- um plano de mudança no código "sem quebrar nada", seguindo SOLID;
- "tudo organizadinho classe a classe" e "não quero classes gigantes";
- projetos `.csproj` novos, se for preciso;
- tirar tudo que é fixo no código e tudo que está sujando;
- acima de tudo, resolver as consultas direto no banco com **um padrão**.

**Por que agora:** o SIPAT Online funciona e tem uma boa rede de testes, mas o código cresceu concentrado. Hoje:
- uma rota pode abrir o banco e montar a consulta ali mesmo;
- cada arquivo de rota repete o próprio jeito de filtrar a empresa e de devolver erro;
- poucos arquivos gigantes concentram a maior parte das mudanças.

Isso dificulta a revisão, aumenta a chance de uma empresa ver dado de outra e deixa cada mudança mais lenta.

## 2. Objetivos

1. **Um padrão único de acesso ao banco.** Onde der, o compilador garante: a rota não enxerga o banco e a regra de negócio não enxerga o EF.
2. **Empresa isolada por padrão.** Um filtro global por empresa no `PlatformDbContext` substitui os 183 filtros escritos à mão.
3. **Organizado classe a classe.** Um tipo por arquivo, cada arquivo no projeto e na pasta do seu módulo, namespace igual à pasta.
4. **Nada gigante.** No máximo 300 linhas por arquivo, 8 métodos por interface e 6 dependências por construtor.
5. **Nada fixo no código.**
   - Prazos, limites e endereços ficam em `Options` validadas na subida.
   - Planos e papéis ficam num lugar só.
   - Mensagens ficam num catálogo por módulo.
   - Cores ficam no tema do front.
6. **Placar que só melhora.** Cada regra tem um teste que falha quando alguém piora e também quando melhora sem a linha acompanhar, para o número não voltar a subir; a mensagem mostra o que mudou e as linhas a escrever.

**Fora do escopo:**
- trocar o banco ou o ORM;
- microsserviços;
- um `DbContext` por módulo (ver 5.C);
- redesenhar telas;
- traduzir as mensagens do back-end. O catálogo deixa isso pronto; a tradução fica para depois.

**Seria fracasso, mesmo que "funcione":**
- qualquer mudança que empresa, coordenador ou participante perceba;
- deploy em horário de treinamento;
- PR grande demais para revisar;
- o padrão novo convivendo com o velho sem data para acabar;
- travar o trabalho das sessões Código e Dev.

## 3. Restrições

- **Continuidade em primeiro lugar.** Há treinamentos no ar desde 07/12/2026 (Dônima, Triwatt e Damare).
- **Produção só com autorização.** Deploy antes das 06:00 ou depois das 22:00 (Brasília), e nunca no primeiro dia de SIPAT de uma empresa.
- **Fluxo de branches:** `dev` → branch → PR para `dev` → validação na dev → PR de `dev` para `main`. Nada direto em `main` ou `dev`.
- **Outras sessões no mesmo repositório.** As sessões Código e Dev mexem nos mesmos arquivos, então:
  - PRs pequenos, um módulo por vez;
  - mover arquivo quente (`api.ts`, `App.tsx`, `PlatformCourseCatalogEndpoints.cs`) só com janela combinada.
- **PC com pouca memória.** A suíte .NET inteira roda no CI; localmente, só os testes do PR, com `--filter`.
- **Nenhuma migration** neste programa. `HasPendingModelChanges` continua falso (já testado em `LearningEngagementApiTests`).
  - Como ficou: a refatoração não teve nenhuma. As correções da revisão técnica de 21/12 tiveram dez, e a dublagem com uma voz por pessoa, mais uma. Todas estão em produção desde a 1.71.0 e só acrescentam: tabela, coluna, índice ou chave. A segunda revisão, de 24/12, tem mais quatro, só na `dev`: duas acrescentam uma coluna, uma limpa o que vídeos e treinamentos apagados deixaram e uma solta mensagens já julgadas. A das categorias também desfaz a ligação de um treinamento com uma categoria já apagada. A lista, com o motivo de cada uma, está na seção 9, em "Correção da revisão técnica de 21/12".
- **Front:**
  - só Tailwind, sem CSS novo;
  - `/learning` visualmente idêntico;
  - antes de tarefa de tela, aviso para trocar para o Sonnet.

## 4. Como está hoje

Os números foram medidos em `origin/dev` `01c45636`. O mapa de classes tem o detalhe, classe por classe.

| O que | Hoje |
| --- | --- |
| Back-end (C#, sem migrations) | 39.684 linhas, 275 arquivos, 821 tipos |
| Arquivos com mais de um tipo | 127 de 275 (o pior tem 48) |
| Código dentro dos módulos | 20% (8.026 linhas). A `Infrastructure` tem 23.975 e a `Api` tem 7.407 |
| Arquivos de rota que usam o `PlatformDbContext` | 11, com 83 usos; somam 142 das cerca de 340 rotas |
| Serviços da `Infrastructure` que usam o banco direto | 41: 37 misturam regra e banco, 4 são só consultas |
| Filtros de empresa escritos à mão | 183 em 43 arquivos. Nenhum filtro global, sem RLS |
| Cópias do tradutor de erro para HTTP (`ToProblem`) | 16, uma em cada arquivo de rota |
| Maiores interfaces | `ILearningStore` com 22 métodos, `IPlatformCourseCatalogStore` com 20 |
| Maior número de dependências num construtor | `SipatPlanService`, 11 |
| Arquivos acima de 300 linhas | 32 em C# e 32 em TS. O maior é o `api.ts`, com 2.865 |
| Prazos fixos (`TimeSpan.From…(número)`) | 66 em 30 arquivos |
| Mensagens em português soltas no C# | 737 em 117 arquivos |
| Front: cores `#hex` fixas | 417 em 75 arquivos |
| Front: nomes de plano escritos à mão | 78 em 20 arquivos |
| Dados de demonstração dentro da `Infrastructure` | 1.298 linhas em 6 arquivos |

**O que já está bom, e o plano aproveita:**
- `Result<T>` e `DomainError(Code, Message)` no `BuildingBlocks.Domain`, FluentValidation e testes de dependência entre projetos.
- Portas `I*Store` que já existem em Sipats, Tenancy, Identity e Learning.
- Nenhum `TODO`, `catch` vazio, `#pragma`, `.Wait()` ou `!.` no código de produção.
- 448 testes .NET, sendo 264 com banco de verdade, e 821 casos de teste no front.
- **O fluxo de Treinamentos já segue o padrão:** `SipatEventEndpoints` (171 linhas) → `SipatEventApplicationService` (298) → `ISipatEventStore` (5 métodos) → `EfSipatEventStore` (157). O plano não inventa um estilo novo: leva este para o sistema inteiro e o deixa mais fino.

## 5. Caminhos considerados

**A. Só pastas e testes de arquitetura.**
- Mantém os projetos de hoje e organiza as pastas; quem garante as regras são os testes.
- É barato, mas a rota continua *podendo* abrir o banco, e um teste esquecido deixa passar.

**B. Projetos por módulo para rotas e infraestrutura, com persistência comum (o escolhido).**
- Cada módulo ganha dois projetos: `SipatOnline.<Módulo>.Endpoints` e `SipatOnline.<Módulo>.Infrastructure`.
- O `PlatformDbContext`, as entidades (numa pasta por módulo) e as migrations ficam no projeto comum `SipatOnline.Infrastructure`.
- O compilador impede a rota de ver o banco e a regra de ver o EF.
- Não mexe no esquema do banco e não precisa de migration.
- Os relatórios que cruzam módulos (pessoas × unidades × progresso) continuam possíveis no lado de leitura.

**C. Um `DbContext` por módulo**, como no [modular-monolith-with-ddd](https://github.com/kgrzybek/modular-monolith-with-ddd).
- É a fronteira mais forte.
- Mas divide 64 tabelas e 74 migrations, quebra os relatórios que juntam módulos e exige migration em produção.
- Fica como passo futuro, só se B não bastar.

**Por que B:** você pediu separação forte e liberou projetos novos. B dá a garantia do compilador justamente no que mais te importa, o acesso ao banco, sem tocar no banco de produção.

## 6. O padrão de acesso ao banco

### 6.1 Caminho de toda requisição

```
HTTP
 └─ Rota ............. SipatOnline.<Módulo>.Endpoints
      lê o pedido, chama UM caso de uso, devolve o Result como HTTP
 └─ Caso de uso ...... SipatOnline.<Módulo>.Application/<Área>/
      confere quem pede e o pedido, aplica a regra (Domain), devolve Result<T>
      a recusa é um DomainError do catálogo do módulo
 └─ Porta ............ interface no Application
      I<Agregado>Store    escrita: carrega e salva um agregado
      I<Assunto>Queries   leitura: devolve DTO pronto, nunca entidade
 └─ Implementação .... SipatOnline.<Módulo>.Infrastructure/Persistence
      Ef<Agregado>Store, Ef<Assunto>Queries (AsNoTracking + Select)
 └─ PlatformDbContext . SipatOnline.Infrastructure, com o filtro global por empresa
```

O plano punha o FluentValidation nesse passo. O pacote saiu no [PR 466](https://github.com/healthfy-app/sipat-online/pull/466), porque nenhum código o usava mais: o caso de uso confere o pedido, e o domínio confere os próprios valores.

### 6.2 Regras e como cada uma fica garantida

As travas citadas na coluna da direita são testes do placar. A Fase 0 cria as primeiras; as outras ligam quando a alternativa existir (seção 11, item 8).

| # | Regra | Garantia |
| --- | --- | --- |
| P1 | A rota não usa `PlatformDbContext`, entidade nem `IQueryable`: só chama um caso de uso | O projeto `<Módulo>.Endpoints` não referencia a `Infrastructure`, então o compilador barra. Até a mudança de projeto, vale a trava `endpoint-database` |
| P2 | Um caso de uso por classe, com nome de ação (`PublishTraining`) e método `HandleAsync(pedido, ct)` que devolve `Result<T>` | Travas `file-lines` e `constructor-dependencies`, mais revisão |
| P3 | Escrita só por `I<Agregado>Store`: um por agregado, até 8 métodos | Trava `interface-methods` |
| P4 | Leitura por `I<Assunto>Queries`, que devolve DTO; entidade nunca sai da `Infrastructure` | O Application não referencia a `Infrastructure` (já testado) |
| P5 | A empresa é filtrada pelo filtro global `Tenant`. `IgnoreQueryFilters(["Tenant"])` só nas consultas da operação, numa lista fechada | Trava `tenant-filters` a partir da Fase 2, mais a sonda entre empresas da Fase 0 |
| P6 | Erro de regra é `Result` com um `DomainError` do catálogo do módulo (`<Módulo>Errors`). Exceção só para falha de verdade. Um tradutor só de `Result` para HTTP | Trava `texts` (no plano, `messages`), ligada no [PR 467](https://github.com/healthfy-app/sipat-online/pull/467), e `ModulePatternTests`; os 16 `ToProblem` viraram um, o `ErrorResults` |
| P7 | Valor ajustável (prazo, limite, endereço) fica em `Options` com `ValidateOnStart`. Constante de negócio fica num tipo só (`PlatformRoles` já existe; `PlanCatalog` é novo) | Travas `timespans`, `urls` e `plan-names` |
| P8 | Um módulo não usa o interior de outro. Quando precisar, usa o projeto `<Outro>.Contracts` | `ModuleDependencyTests` ampliado |
| P9 | Arquivo com até 300 linhas, um tipo por arquivo, namespace igual à pasta, construtor com até 6 dependências | Travas `file-lines`, `file-types` e `constructor-dependencies`; o namespace é conferido por `ModulePatternTests`, no lugar da regra IDE0130 |

O [PR 464](https://github.com/healthfy-app/sipat-online/pull/464) acrescentou duas regras, escritas no [ADR 0001](../../adr/0001-padrao-de-acesso-a-dados.md): P10, o endereço da API é escrito pela rota ou num arquivo só dele (`ApiAddressTests`), e P11, cada módulo grava só as próprias tabelas (`ModuleWriteTests`).

### 6.3 Exemplo: aparência da empresa (módulo piloto)

O exemplo é o código de 24/12/2026, com alguns trechos cortados. No plano, os nomes eram ilustrativos.

```
Modules/Tenancy/
  Application/SipatOnline.Tenancy.Application/
    Appearance/ChangeCompanyAppearance.cs          caso de uso de escrita
    Appearance/ChangeCompanyAppearanceCommand.cs   o pedido dele
    Appearance/AppearanceErrors.cs                 catálogo de erros do assunto
    Appearance/ICompanyAppearanceStore.cs          porta de escrita
    Branding/GetCompanyBranding.cs                 caso de uso de leitura
    Branding/ICompanyBrandingQueries.cs            porta de leitura
    TenancyErrors.cs                               o que é de mais de um assunto
  Infrastructure/SipatOnline.Tenancy.Infrastructure/
    Persistence/EfCompanyAppearanceStore.cs
    Persistence/EfCompanyBrandingQueries.cs
    TenancyModule.cs                               registra casos de uso, portas e Options, um assunto por vez
  Endpoints/SipatOnline.Tenancy.Endpoints/
    Appearance/TenantAppearanceEndpoints.cs
    Appearance/TenantAppearanceRequest.cs          o corpo da rota
    TenancyEndpoints.cs                            mapeia as rotas do módulo
```

```csharp
// Caso de uso: uma ação, uma classe. Confere o pedido e recusa com o erro do catálogo, antes de gravar
public sealed class ChangeCompanyAppearance(
    ITenantContext tenantContext,
    ICurrentActor actor,
    ICompanyAppearanceStore companies,
    ILogoValidator logos,
    AuditedChange audited,
    AuditLines lines) : IUseCase<ChangeCompanyAppearanceCommand, TenantBrandingResponse>
{
    public async Task<Result<TenantBrandingResponse>> HandleAsync(ChangeCompanyAppearanceCommand command, CancellationToken cancellationToken)
    {
        if (tenantContext.CurrentTenantId is not { } companyId || string.IsNullOrWhiteSpace(actor.UserId))
            return Result<TenantBrandingResponse>.Failure(AppearanceErrors.Forbidden);
        if (command.RemoveLogo && command.LogoBase64 is not null)
            return Result<TenantBrandingResponse>.Failure(AppearanceErrors.LogoOrRemove);
        // … do mesmo jeito: a logo, o banner, a empresa e as cores

        // a mudança, a linha do histórico e a confirmação, numa transação só
        await audited.RunAsync(
            async token =>
            {
                await companies.SaveAsync(new CompanyAppearanceChange(…), token);
                return Done.Success;
            },
            _ => lines.In(companyId, CompanyAuditActions.AppearanceUpdated, CompanyAuditActions.Subject, company.Id), cancellationToken);
        return Result<TenantBrandingResponse>.Success(new TenantBrandingResponse(…));
    }
}

// Catálogo: o código, a frase e o tipo, que decide o status HTTP (sem tipo, 400)
public static DomainError Forbidden { get; } = new(
    "tenant.appearance.forbidden", "Você não tem permissão para alterar a aparência da empresa.", ErrorKind.Forbidden);

public static DomainError LogoOrRemove { get; } = new("tenant.appearance.logo_conflict", "Escolha entre enviar uma logo ou remover a atual.");

// Rota: só HTTP
endpoints.MapPut("/api/tenant/branding/appearance", async (
        TenantAppearanceRequest request,
        IUseCase<ChangeCompanyAppearanceCommand, TenantBrandingResponse> changeAppearance,
        CancellationToken cancellationToken) =>
    (await changeAppearance.HandleAsync(request.Command(), cancellationToken)).ToHttp(branding => Results.Ok(branding)))
    .RequireAuthorization("ManageCompany")
    .RequirePlan(PlanFeature.Branding)
    .WithMetadata(new RequestSizeLimitAttribute(TenantImageLimits.AppearanceRequestMaximumBytes));
```

### 6.4 Por que este padrão

- **Escrita por repositório, um por agregado.** O guia de arquitetura .NET da Microsoft recomenda um repositório por agregado e que só os repositórios atualizem o banco ([desenho da persistência](https://learn.microsoft.com/en-us/dotnet/architecture/microservices/microservice-ddd-cqrs-patterns/infrastructure-persistence-layer-design), [com EF Core](https://learn.microsoft.com/en-us/dotnet/architecture/microservices/microservice-ddd-cqrs-patterns/infrastructure-persistence-layer-implementation-entity-framework-core)).
- **Leitura separada do modelo de escrita, no mesmo banco** (CQRS simplificado). É o que o serviço de pedidos do exemplo da Microsoft faz, com `IOrderRepository` para escrever e `IOrderQueries` para ler ([leituras](https://learn.microsoft.com/en-us/dotnet/architecture/microservices/microservice-ddd-cqrs-patterns/cqrs-microservice-reads), [CQRS simplificado](https://learn.microsoft.com/en-us/dotnet/architecture/microservices/microservice-ddd-cqrs-patterns/apply-simplified-microservice-cqrs-ddd-patterns)).
- **Host fino e rotas por módulo.**
  - O host só compõe os módulos, como no [modular-monolith-with-ddd](https://github.com/kgrzybek/modular-monolith-with-ddd).
  - Cada módulo tem um projeto `<Módulo>.Endpoints` com Minimal APIs, como no [Wolfix.Server](https://www.mintlify.com/Dmytro-Butnyk/Wolfix.Server/architecture).
  - A camada de apresentação fica dentro do módulo, como no [PMart.Modular.Api.Template](https://www.nuget.org/packages/PMart.Modular.Api.Template).
- **Sem MediatR.** Ele virou comercial em 02/07/2025 ([anúncio](https://www.jimmybogard.com/automapper-and-mediatr-commercial-editions-launch-today/)). Um caso de uso como classe simples, resolvida pelo DI, faz o mesmo sem custo.
- **Filtro por empresa.**
  - Os filtros nomeados do EF Core 10 permitem desligar só o filtro de empresa quando a operação precisa ([filtros globais](https://learn.microsoft.com/en-us/ef/core/querying/filters), [multiempresa](https://learn.microsoft.com/en-us/ef/core/miscellaneous/multitenancy)).
  - "Empresa nula é dado da plataforma, e a operação não tem filtro" é o modelo do [ABP](https://abp.io/docs/latest/framework/architecture/multi-tenancy).
- **Options validadas na subida:** [padrão de Options](https://learn.microsoft.com/aspnet/core/fundamentals/configuration/options).
- **Exceção não é fluxo normal:** [boas práticas de exceções](https://learn.microsoft.com/en-us/dotnet/standard/exceptions/best-practices-for-exceptions).

## 7. Estrutura final dos projetos

**Resposta à sua pergunta sobre `.csproj`: sim, vale criar.** São 14 projetos novos, porque é o projeto que deixa o compilador barrar a rota que tenta abrir o banco.

```
src/
  Api/SipatOnline.Api                     host: Program, middlewares, telemetria e imagens; só compõe os módulos
  BuildingBlocks/
    Domain/SipatOnline.BuildingBlocks.Domain              Result, DomainError, TenantId (já existe)
    Application/SipatOnline.BuildingBlocks.Application    IUseCase (novo), IApplicationUnitOfWork, ITenantContext
    Endpoints/SipatOnline.BuildingBlocks.Endpoints        NOVO: Result → HTTP, PlanGate, peças comuns das rotas
  Infrastructure/
    SipatOnline.Infrastructure            persistência comum: PlatformDbContext, entidades por módulo,
                                          migrations, unidade de trabalho, contexto da empresa
    SipatOnline.DevelopmentData           NOVO: dados de demonstração, só em Development
  Modules/
    Tenancy/     Domain · Application · Infrastructure (NOVO) · Endpoints (NOVO)
    Sipats/      Domain · Application · Infrastructure (NOVO) · Endpoints (NOVO)
    Identity/    Domain · Application · Infrastructure (NOVO) · Endpoints (NOVO)   inclui Cadastro e Perfil
    Engagement/  Domain · Application · Infrastructure · Endpoints (todos NOVOS)  Chat, Comentários, Ajuda
    Learning/    Domain · Application · Infrastructure (NOVO) · Endpoints (NOVO)
```

O projeto `<Módulo>.Contracts` só nasce quando um módulo precisar de outro.

| Projeto | Pode referenciar |
| --- | --- |
| `<Módulo>.Domain` | `BuildingBlocks.Domain` |
| `<Módulo>.Application` | `<Módulo>.Domain`, `BuildingBlocks.Domain`, `BuildingBlocks.Application`, `<Outro>.Contracts` |
| `<Módulo>.Infrastructure` | `<Módulo>.Application`, `SipatOnline.Infrastructure` |
| `<Módulo>.Endpoints` | `<Módulo>.Application`, `BuildingBlocks.Endpoints` |
| `SipatOnline.Infrastructure` | `BuildingBlocks.*`; `<Módulo>.Domain` só quando uma entidade usa um tipo do domínio |
| `SipatOnline.Api` | todos (é ele que compõe) |

Cada módulo expõe só duas entradas:
- `services.Add<Módulo>Module(configuration)`, no `<Módulo>.Infrastructure`;
- `app.Map<Módulo>Endpoints()`, no `<Módulo>.Endpoints`.

O `Program.cs` só chama essas duas.

Como ficou:
- **Projetos:** são 31 em `src`; eram 12. Entraram os 14 previstos e cinco `<Módulo>.Contracts`, um por módulo.
- **Contratos:** o primeiro foi o do Learning ([PR 442](https://github.com/healthfy-app/sipat-online/pull/442)). Os de Sipats, Identity e Engagement vieram no [PR 444](https://github.com/healthfy-app/sipat-online/pull/444), e o de Tenancy no [PR 451](https://github.com/healthfy-app/sipat-online/pull/451). Quem publica e quem usa cada um está no [ADR 0001](../../adr/0001-padrao-de-acesso-a-dados.md).
- **Referências além da tabela:**
  - o `<Módulo>.Infrastructure` também referencia os contratos dos módulos que usa;
  - o `SipatOnline.Infrastructure` referencia os cinco `Domain`, porque as tabelas usam os tamanhos e os estados definidos neles, e o `Identity.Contracts`, por causa do endereço da foto (`ProfilePictureAddress`);
  - o `Learning.Infrastructure` conhece o `Sipats.Domain`, por causa da situação do treinamento. É a única linha de `ModuleDependencyTests.Crossings`.
- **Entradas:** `Add<Módulo>Module()` não recebe mais a configuração, porque cada `Options` lê a própria seção. O Learning tem uma segunda entrada, `AddLearningVideos(configuration)`, que liga o armazenamento, a conversão, as legendas e as dublagens dos vídeos. As rotas do Identity entram por `MapIdentityModuleEndpoints()`.
- **Host:** o `Program.cs` tem 17 linhas. A ordem dos passos de um pedido, as rotas e os comandos ficam em `Api/Hosting`. A telemetria continua no Api; as rotas de imagens foram para os módulos donos delas.

## 8. Regras de todo PR

1. É refatoração **ou** mudança de comportamento, nunca as duas.
2. O contrato das rotas (Fase 0) não muda. Se mudar, o PR explica e atualiza o arquivo à vista.
3. Nenhuma migration; `HasPendingModelChanges` continua falso. Valeu para a refatoração. Depois dela vieram onze, que só acrescentam (seção 3).
4. Uma mudança por PR (mover; ou uma rota sem banco; ou dividir uma classe), um commit por melhoria.
5. Os testes que já existem passam sem mudar o que verificam; só `using` e namespace podem mudar.
6. Rota sem teste ganha teste de caracterização antes de mexer, para fixar o que ela faz hoje ([Feathers](https://en.wikipedia.org/wiki/Characterization_test)).
7. O placar só melhora.
8. Caminho: CI verde → merge na `dev` → deploy da dev → conferir as telas afetadas → produção só com autorização, fora do horário de treino.
9. Desfazer é reverter o PR. Nenhum PR deixa algo que impeça o revert.

**Sobre testes novos:** a regra "sem testes novos" vale para correção rápida e não serve aqui. Sem teste de proteção não dá para prometer "sem quebrar nada". Só entram testes de proteção (contrato, caracterização, arquitetura, placar), nada de cobertura por cobertura. Se você discordar, é aqui que o plano muda.

## 9. Fases

As fases 0 a 3b tiveram plano detalhado, em `docs/superpowers/plans/2026-12-09-refatoracao-*.md`. Para as outras, a referência foi este roteiro, mais o mapa de classes.

Cada "Como ficou" das fases 1 a 3b conta como a fase terminou, com os nomes daquele dia. O que mudou de nome depois está numa tabela no fim da Fase 3b. Da Fase 3c em diante, os nomes são os de 24/12/2026.

### Fase 0 — Rede de segurança (só testes; nada muda no ar)

Seis testes, um PR e um commit por teste ([plano detalhado](../plans/2026-12-09-refatoracao-fase-0-rede-de-seguranca.md)):
1. **Contrato das rotas:** método, caminho, autorização, limite de requisições, antiforgery e parâmetros de cada uma das cerca de 340 rotas.
2. **Trava `endpoint-database`:** só os 11 arquivos de rota de hoje podem usar o `PlatformDbContext`, e o número de usos só pode diminuir.
3. **Travas `file-lines` e `file-types`:** arquivo novo tem até 300 linhas e um tipo; os grandes de hoje não crescem. Os outros números (prazos, URLs, planos, cores, mensagens, filtros à mão) só são mostrados.
4. **Inventário de empresa:** toda entidade aparece com a sua coluna de empresa (obrigatória, opcional ou nenhuma).
5. **Sonda entre empresas:**
   - a empresa A pede todas as suas rotas GET com os ids da empresa B, e nada da B pode aparecer;
   - o mesmo vale para a operação agindo dentro da A.
6. **Travas `interface-methods` (8) e `constructor-dependencies` (6).**

Saída: CI verde e o placar inicial gravado. Se a sonda achar vazamento, tudo para: vira incidente e correção própria antes de seguir.

### Fase 1 — O padrão e o módulo piloto (Tenancy)

1. ADR 0001 "Padrão de acesso a dados" em `docs/adr/`, com o conteúdo da seção 6.
2. `BuildingBlocks`:
   - `IUseCase` e registro por convenção;
   - o projeto `BuildingBlocks.Endpoints`, com o tradutor único de `Result` para HTTP, que substitui os 16 `ToProblem`;
   - o `PlanGate` muda para lá, e o `RequirePlan` passa a gravar o recurso do plano como metadado da rota. Hoje ele é só um filtro, que o contrato das rotas não enxerga. Com o metadado, o contrato mostra o plano na coluna `meta=` das 17 chamadas, antes que a Fase 3 mova essas rotas.
3. Projetos `Tenancy.Infrastructure` e `Tenancy.Endpoints`; mover tudo de Tenancy, um tipo por arquivo.
4. Rotas de Tenancy sem banco (`TenantAppearanceEndpoints` e `TenantEndpoints`), com teste de caracterização antes. `/api/tenant/appearance` não tem nenhum teste hoje.
5. `TenantPlanService` e `PeopleLimit` viram casos de uso com porta.
6. Valores fixos de Tenancy vão para `Options` e `TenancyErrors`; nasce o `PlanCatalog` com os nomes dos planos. As travas `timespans`, `urls` e `plan-names` (C#) passam a valer.
7. As regras P1 a P9 valem para Tenancy sem lista de exceção, salvo a P5, que depende do filtro global da Fase 2.

**Ponto de decisão:** você revisa o piloto e aprova ou corrige o padrão antes de ele ir para os outros módulos.

### Fase 2 — Empresa isolada por padrão

- **O filtro:** o filtro nomeado `Tenant` entra no `PlatformDbContext` para toda entidade do inventário com coluna de empresa. A regra é: empresa atual nula (operação, tarefas em segundo plano) **ou** `TenantId` igual à empresa atual.
- **Dado da plataforma:** nas entidades com empresa opcional, `TenantId` nulo também aparece.
- **Entidades sem coluna de empresa que pertencem a uma** (por exemplo, a ligação vídeo–assunto) ganham filtro pelo pai, ou ficam documentadas como dado da plataforma.
- **Identity:** as tabelas ficam de fora no começo, porque o login passa por elas.
- **Filtros à mão:** continuam por enquanto (filtrar duas vezes não muda o resultado) e saem módulo a módulo na Fase 3. A trava `tenant-filters` liga aqui.

Saída: um teste que prova, entidade por entidade, que o filtro existe; sonda verde; nenhuma tela diferente.

Como ficou (Fase 2):

- **O filtro:** `CompanyFilter` (em `Infrastructure/Persistence`; na raiz até o [PR 454](https://github.com/healthfy-app/sipat-online/pull/454)) põe o filtro `Tenant` em toda tabela com coluna de empresa (`TenantId` ou `OwnerTenantId`). O `PlatformDbContext` recebe o `ITenantContext` e lê a empresa a cada consulta.
- **Identity:** fica de fora só a tabela de pessoas (`PlatformIdentityUser`), porque o login procura a pessoa antes de conferir a empresa dela com a do endereço. Unidades, setores, coordenadores e regras de perfil têm coluna de empresa e ganham o filtro.
- **Sem coluna:** as tabelas de curso, vídeo e jogo (aulas, ligações, legendas, marcos, capas) são alcançadas pelo pai, que tem o filtro. As outras são dado da plataforma. `CompanyFilterTests` lista cada uma com o motivo.
- **Lista fechada:** `AcrossCompanies()` desliga o filtro. Ela entra em 9 consultas de 7 arquivos, todas de propósito:
  - o que é privado das outras empresas (assuntos e vídeos);
  - os treinamentos de alguma empresa, fora dos modelos;
  - a recusa de jogo de outra empresa;
  - a chave de autocadastro, única na plataforma;
  - a sessão de qualidade com id de outra empresa;
  - a biblioteca de jogos da operação.

  `CompanyFilterExceptionsTests` trava essa lista. Em 24/12/2026 são 17 consultas de 14 arquivos. As que entraram depois são as páginas de quem cuida de várias empresas (a operação e o parceiro), presas às empresas pedidas, e a recusa de um endereço do YouTube ou do Vimeo que outra empresa já cadastrou.

### Fase 3 — Os outros módulos no padrão

Ordem:
- **3a Sipats:** pequeno e quase no padrão. Aqui se decide a fronteira entre Sipats e Learning, porque o plano e o público do treinamento hoje moram em Learning.
- **3b Identity**, com Cadastro e Perfil.
- **3c Engagement:** módulo novo, com Chat, Comentários e Ajuda.
- **3d Learning:** o maior, com um PR por área (catálogo, vídeos, legendas, jogos, progresso, certificados, distribuição).

Em cada módulo, os PRs vêm nesta ordem:
1. Mover para os projetos novos, um tipo por arquivo (mecânico).
2. Rotas sem banco, um arquivo de rota por PR.
3. Regras para casos de uso, um serviço por PR.
4. Dividir classes e interfaces grandes.
5. Valores fixos e mensagens para `Options` e o catálogo; tirar os filtros de empresa à mão.

Saída de cada módulo: as regras P1 a P9 valendo 100% para ele.

Como ficou (Fase 3a, Sipats):
- **Projetos:** `Sipats.Endpoints` e `Sipats.Infrastructure` são novos. O host liga o módulo com `AddSipatsModule()` e `MapSipatsEndpoints()`.
- **Casos de uso:** o serviço de 9 dependências virou sete casos de uso, um por ação. O que eles têm em comum está em três classes pequenas: quem pode, salvar com auditoria e achar ou mudar um treinamento.
- **Erros:** as mensagens estão em `SipatEventErrors` (domínio) e `SipatsErrors` (casos de uso). O status HTTP vem do tipo do erro, pelo tradutor único; o `ToProblem` do arquivo de rotas saiu.
- **Empresa:** a loja de treinamentos não filtra mais a empresa à mão; quem filtra é o filtro global. Os casos de uso recusam a requisição sem empresa antes de ler.
- **Fronteira com o Learning:** plano, público e alcance continuam no Learning até a Fase 3d (ADR 0002).
- **Testes de padrão:** valem para Tenancy e Sipats (`ModulePatternTests`) e para as camadas dos dois (`ModuleDependencyTests`).

Como ficou (Fase 3b-1, contas de usuário):
- **Projetos:** `Identity.Endpoints` e `Identity.Infrastructure` são novos. O host liga o módulo com `AddIdentityModule()` e `MapIdentityModuleEndpoints()`. O nome `MapIdentityEndpoints` já era do login, que fica no Api até a 3b-3.
- **Casos de uso:** o serviço de 10 dependências virou sete casos de uso. Os dois serviços da Infrastructure, credenciais e administradores, viraram mais cinco, no Application. O que eles têm em comum está em quatro classes pequenas: quem pede, achar a conta, salvar com auditoria e as pessoas da empresa.
- **Banco:** fica atrás de três portas novas (`ICompanyPeopleStore`, `ICredentialStore` e `ICompanyAccountStore`). A ordem das verificações, das travas e da auditoria é a mesma de antes.
- **Erros:** as mensagens estão em `IdentityErrors`. O status das rotas que mudaram de lugar vem do tipo do erro; o `ToProblem` do Api ficou só para as rotas que ainda estão lá.
- **Learning:** a conta nova recebe os treinamentos já no ar pela porta `IParticipantArrival`. A rota não chama mais o Learning direto.
- **Testes de padrão:** as camadas do Identity entram em `ModuleDependencyTests`. O módulo entra em `ModulePatternTests` quando a 3b terminar.

Como ficou (Fase 3b-2, equipe e coordenação):
- **Casos de uso:** `GetCompanyTeam`, `SetCoordination` e `DelegateCoordination` substituem três métodos do `UnitCoordination`. O banco fica atrás da porta `ICoordinationStore`, e a tela da equipe é lida por `ICompanyTeamQueries`.
- **O que ficou fora do módulo:** o `UnitCoordination` encolheu para o que os serviços de fora ainda usam: tirar a coordenação de quem perde o acesso e listar as unidades de alguém. Os filtros de empresa mudaram de arquivo e o total continua 182.
- **Erros:** as recusas de coordenação estão em `IdentityErrors`, com os mesmos códigos, textos e status (409 para quem não pode coordenar, 400 para unidade e quantidade).

Como ficou (Fase 3b-3, login e sessão):
- **Casos de uso:** entrar, a sessão e sair das duas portas (empresa e operação) são casos de uso do módulo: `SignIn`, `SignInOperator`, `GetSession`, `GetOperatorSession` e `SignOut`, em `Identity.Application/Sessions/`. As rotas estão em `Identity.Endpoints/Sessions/` e não mexem mais no banco nem no cookie.
- **Limite de tentativas:** a contagem por login ficou atrás da porta `ILoginThrottle` (`LoginAttemptLimiter`, no `Identity.Infrastructure`). Os números estão em `LoginRateLimitOptions`, inclusive o prazo que era fixo.
- **Dependências de outros módulos:** o cadastro que espera liberação e o endereço dos vídeos são lidos por portas (`IPendingSignups`, `IVideoStorageOrigin`), com adaptadores no `Identity.Infrastructure`, até o cadastro e o Learning entrarem no padrão.
- **O que saiu de fora do módulo:** o `PlatformOperatorAuthenticationService` deixou de existir. O `EfCompanyReach` e o `TenantClaimsPrincipalFactory` foram para o módulo, com o registro.
- **Respostas:** as recusas do login respondem com o mesmo status, título e texto de antes (`SignInProblems`). O bloco comum ganhou o tipo de erro `Unauthorized` (401).

Como ficou (Fase 3b-4, ficha das pessoas e perfil):
- **Casos de uso:** a ficha das pessoas está em `Identity.Application/Participants/`: a lista, mudar a ficha de uma pessoa e pôr muitas numa unidade ou num setor. O perfil de cada um está em `Identity.Application/Profile/`: meu perfil, a foto, o avatar e os meus dados, com o PDF.
- **Rotas:** estão em `Identity.Endpoints/Participants/` e `Identity.Endpoints/Profile/`. O `ProfileEndpoints` do Api deixou de existir, e o `UserManagementEndpoints` ficou só com a importação.
- **Banco:** fica atrás de cinco portas (`IParticipantRecordStore`, `IParticipantProfileQueries`, `IProfileStore`, `IProfileQueries` e `IPersonalDataQueries`), e o PDF dos meus dados fica atrás de `IPersonalDataDocument`. A ordem das verificações, a auditoria e a entrega dos treinamentos depois de uma mudança são as mesmas de antes.
- **Dependências de outros módulos:** a entrega dos treinamentos depois de mudar a unidade ou o setor passa pela porta `IPlacementSync`. O limite de trocas da foto e do avatar, que é o mesmo do chat, passa por `IChangePace`. Os adaptadores estão no `Identity.Infrastructure`.
- **Regras num lugar só:** a limpeza da foto (`JpegPicture`), a lista de personagens do avatar (`AvatarLooks`) e o endereço da foto (`PictureAddress`) estão no Application.
- **Erros:** as mensagens estão em `ParticipantErrors` e `ProfileErrors`, com os mesmos códigos, textos e status de antes. A única recusa nova (foto não encontrada) não aparece para ninguém, porque a rota da foto continua respondendo 404 sem corpo.
- **O que saiu de fora do módulo:** o `ParticipantProfileService` e os quatro serviços de `ProfileServices.cs` deixaram de existir. Os filtros de empresa escritos à mão mudaram de arquivo, e o total continua 182.

Como ficou (Fase 3b-5, importação da planilha):
- **Caso de uso:** a planilha do RH é o caso de uso `ImportParticipants`, em `Identity.Application/Import/`. O serviço de 604 linhas e 8 dependências virou classes pequenas, uma por parte do trabalho:
  - ler a linha (`SheetLine`) e achar o lugar dela na empresa (`LinePlace`, com as listas em `ImportCatalog`);
  - achar a pessoa e recusar o que não pode (`ImportLineJudge`);
  - atualizar quem existe (`ImportLineUpdate`) ou criar alguém (`ImportLineCreation`);
  - ler a planilha inteira, linha a linha (`ImportPlanner`, `ImportPlan`), e montar a resposta (`ImportReport`);
  - gravar (`ImportWriter`).
- **Rota:** está em `Identity.Endpoints/Import/`. O `UserManagementEndpoints` do Api e o `ParticipantImportService` deixaram de existir.
- **Banco:** fica atrás da porta `IParticipantImportStore`. As senhas (aceitar, guardar e comparar) ficam atrás de `IPasswordRules`, que continua calculando em paralelo. A prévia não grava nada. A gravação é uma transação só, na mesma ordem de antes: vagas, histórico, gravação e confirmação. Depois vêm os setores das unidades e os treinamentos de quem chegou e de quem mudou de lugar.
- **Dependências de outros módulos:** quem chega recebe os treinamentos pela porta `IParticipantArrival`, que ganhou a forma para muitas pessoas de uma vez. Quem muda de unidade ou de setor passa por `IPlacementSync`, a mesma da 3b-4. O texto da recusa por falta de vagas continua sendo do Tenancy: o armazenamento monta, e o caso de uso só repassa.
- **Erros:** as recusas da planilha inteira estão em `ImportErrors`, e as de uma linha, em `ImportLineErrors`. Os códigos, os textos e os status são os mesmos de antes: a falha de gravação continua 400, e a falta de vagas, 409.
- **O que saiu de fora do módulo:** os 3 filtros de empresa escritos à mão mudaram de arquivo, e o total continua 182.

Como ficou (Fase 3b-6, cadastro público):
- **Casos de uso:** as quatro rotas públicas do cadastro são casos de uso em `Identity.Application/Signup/`: o que a tela de login oferece (`GetSignupAvailability`), abrir o formulário (`OpenSignup`), mandar o formulário (`RegisterSignup`) e a situação do pedido (`GetSignupStatus`). O `IPendingSignups` do login agora é o `PendingSignups`. O serviço de 472 linhas e 9 dependências virou classes pequenas, uma por parte do trabalho:
  - achar o link ou a tela de login e dizer por que não recebem (`SignupLinkFinder`);
  - contar as recusas e os formulários de cada endereço (`SignupRefusalCounter`);
  - ler o formulário (`SignupFormReader`) e recusar quem já existe ou já espera (`SignupPersonCheck`);
  - conferir com a lista do RH e a senha (`SignupScreening`);
  - gravar numa transação só (`SignupEntryWriter`) e tentar de novo quando o login é tomado no meio (`SignupEnrollment`);
  - responder pelo recibo do aparelho (`SignupReceipts`).
- **Rotas:** estão em `Identity.Endpoints/Signup/PublicSignupEndpoints.cs`. A rota da foto e as de administração continuam no `SignupEndpoints` do Api até a 3b-7. Os limites por endereço continuam registrados no Api, com os nomes vindos do módulo, até a Fase 4.
- **Banco:** fica atrás de quatro portas: `ISignupLinks`, `ISignupDirectory`, `ISignupRequestQueries` e `ISignupEntryStore`. A transação é do caso de uso. A vaga no link é tomada primeiro, e o login tirado do nome é sorteado com a linha do link travada, como antes. As tentativas ficam atrás de `ILoginAttemptCounter`, que entrou no módulo. O hash de uma senha passou para `IPasswordRules`, com o mesmo limite de processadores.
- **Dependências de outros módulos:** quem entra recebe os treinamentos pela porta `ISignupArrival`. Quando a entrega falha, o adaptador só registra no log, como antes.
- **Regras num lugar só:** a chave, o nome, a senha, a tela de login, a guarda contra chutes, a foto e os campos do formulário estão no Application (`SignupKey`, `SignupName`, `SignupPassword`, `SignupDoor`, `SignupGuard`, `SignupPicture` e `SignupFieldText`). Os três enums também, sem migração. O cache de 30 s virou `SignupOptions.AvailabilityKept`.
- **Erros:** as mensagens estão em `SignupErrors`, com os mesmos códigos, textos e status. O 410, o 429 e o 403 vêm dos tipos `Gone`, `TooManyRequests` e `Forbidden`. A única recusa nova (recibo de ninguém) não aparece para ninguém, porque a rota da situação continua respondendo 404 sem corpo.
- **O que saiu de fora do módulo:** o `SignupService`, o `SignupRules.cs` e o adaptador `SignupWaitingList` deixaram de existir. Os filtros de empresa escritos à mão caíram de 182 para 181, porque o nome da empresa agora é lido pelo id.

Como ficou (Fase 3b-7, links e tela de login na administração):
- **Casos de uso:** a mesa do cadastro e os links são sete casos de uso em `Identity.Application/Signup/Links/`:
  - `GetSignupDesk`, `ChangeSignupDoor`;
  - `CreateSignupLink`, `ChangeSignupLink`, `ChangeSignupLinkKey`, `TrustSignupLink` e `RemoveSignupLink`.
  O `SignupLinkService` (307 linhas, 8 dependências) saiu. As regras ficam no `SignupLinkEditor`, a chave no `SignupLinkKeys`, a tela do link no `SignupLinkViews`, o histórico no `SignupLinkHistory`, quem acha qual link no `SignupLinkAccess` e a gravação no `SignupLinkSaver`.
- **Banco:** fica atrás de `ISignupLinkStore`, `ISignupDeskQueries` e `ISignupPlaceChecks`. O selo da chave (Data Protection) fica atrás de `ISignupKeySeal`. Toda gravação de link esquece o cache da tela de login, como antes.
- **Acesso:** usa o `CompanyPeopleAccess` do módulo, com os mesmos erros e status do serviço antigo.
- **Rotas:** a mesa, os links e a tela de login estão em `Identity.Endpoints/Signup/SignupLinkEndpoints.cs`. Os corpos são os mesmos JSON de antes. Os pedidos, a foto e a lista do RH ficam no Api até a 3b-8.
- **Erros e limites:** estão em `SignupLinkErrors` e `SignupLinkLimits`, com os mesmos códigos, textos e status.

Como ficou (Fase 3b-8, mesa de pedidos e lista do RH):
- **Casos de uso:**
  - a mesa tem oito, em `Identity.Application/Signup/Desk/`: `GetSignupPulse`, `ListSignupRequests`, `ListCleanSignups`, `GetSignupPicture`, `ApproveSignups`, `RefuseSignups`, `UnplaceSignups` e `CorrectSignup`;
  - a lista do RH tem quatro, em `Signup/Roster/`: `ListSignupRoster`, `AddSignupRoster`, `RemoveSignupRosterLine` e `ClearSignupRoster`.
  O `SignupDeskService` (402 linhas, 9 dependências) e o `SignupRosterService` (224 linhas) saíram.
- **Regras puras:** os alertas da mesa (`SignupAlerts.For`) e a junção da planilha com a lista (`SignupRosterMerge`) não usam banco e são testados direto.
- **Banco:** fica atrás de `ISignupQueueQueries`, `ISignupDecisionStore`, `ISignupCorrectionStore`, `ISignupRosterStore` e `ISignupSeats`. A transação é do caso de uso e continua com o mesmo `SELECT … FOR UPDATE` nos pedidos.
- **Dependências de outros módulos:** quem é aprovado recebe os treinamentos pela porta `ISignupAdmissions`. Ela continua sem engolir erro, como antes.
- **Rotas:** estão em `SignupDeskEndpoints` e `SignupRosterEndpoints`, com a foto incluída. No Api sobraram só os limites por endereço (`SignupEndpoints.AddPolicies`), até a Fase 4.
- **Erros:** estão em `SignupDeskErrors` e `SignupRosterErrors`, com os mesmos códigos e textos. O status vem do tipo do erro e bate com o mapa antigo: 404 para pedido decidido e linha sumida, 409 para conflito e limite de pessoas.
- **Resto:** o `SignupRetention` foi para um arquivo próprio. O login tirado do nome agora é uma classe só (`SignupFreeLogins`), usada pelo cadastro público e pela mesa.

Como ficou (Fase 3b-9, unidades e setores da empresa):
- **Casos de uso:** o `CompanyRegistryService` (429 linhas, 8 tipos num arquivo) virou sete, em `Identity.Application/Registry/`: ver, incluir, alterar e tirar da lista unidades e setores, incluir e tirar setores de uma unidade e gravar os campos obrigatórios.
- **Banco:** fica atrás de `IRegistryQueries`, `IRegistryStore` e `IUnitSectorStore`.
- **Acesso e histórico:** quem pode o quê está em `RegistryAccess` (ler; mudar a empresa toda; mudar uma unidade) e o histórico em `RegistryHistory`.
- **Rotas:** saíram do Api e foram para `Identity.Endpoints/Registry`, com as mesmas rotas, nomes e políticas.
- **Campos obrigatórios:** nenhum campo é obrigatório. A rota `PUT /registry/rules` e o tipo `ProfileRules`, que nenhuma tela usava, saíram do código em 23/12/2026; a tabela `identity."CompanyProfileRules"` continua no banco até ser apagada.
- **Setores das pessoas:** `LinkPlacedAsync` virou `PlacedSectorLinks`, no Identity.Infrastructure, onde estão os quatro usos.

Como ficou (Fase 3b-10, listas da operação):
- O `EfPlatformUserDirectoryStore` (408 linhas, no Infrastructure comum) e o `PlatformUserDirectoryService` saíram. A porta única virou quatro, uma por pergunta (empresas, contas, colaboradores de uma empresa, ativar ou desativar), com um adaptador cada em `Identity.Infrastructure/Platform/`.
- O cálculo do progresso de cada pessoa nos treinamentos ficou em uma classe própria (`EmployeeLessonProgress`), fora da paginação.
- Os quatro casos de uso estão em `Identity.Application/Platform/`, e a regra "só a operação, fora de qualquer empresa" está em `PlatformOperatorCheck`.
- As rotas `/api/platform/dashboard`, `/users` (GET) e `/companies/{id}/employees*` foram para o módulo. No Api ficou só a criação de conta (`POST /api/platform/users`).

Como ficou (Fase 3b-11, fim do Identity):
- **Saíram do Infrastructure comum para o módulo:** `UnitCoordination`, `EfPlatformUserManagementStore` e o provisionador do primeiro administrador (`EfInitialClientAdminProvisioner`). O `CompanyPeople` foi apagado: estava registrado, mas ninguém o usava mais desde a 3b-7.
- **Continuam no Infrastructure comum, por decisão:** `CompanyLevels`, `PeopleScopeQueries` (`People`, `Within`, `OnlyAdministrators`), a entidade de conta e as entidades do cadastro. São leituras sobre o contexto compartilhado e são usadas também pelo chat, pelos comentários, pela ajuda e pelos treinamentos. Movê-las para o Identity faria esses módulos dependerem da infraestrutura do Identity.
- **Erros:** todo erro do Identity está num catálogo: `UserErrors` (domínio), `PlatformUserErrors` e `InitialAdminErrors`.
- **Regras de módulo:** o Identity entra no `ModulePatternTests` nas regras de namespace e de catálogo. Não entra na regra "sem nada no placar", porque os filtros por empresa escritos à mão continuam. A tabela de contas fica fora do filtro global (o login acha a pessoa antes de saber a empresa), e a operação lê uma empresa sem ter empresa própria. Nesses dois casos o filtro escrito à mão é o único filtro.

Nomes das fases 1 a 3b que mudaram depois:

| Antes | Em 24/12/2026 | Mudou em |
| --- | --- | --- |
| `UnitCoordination` | tirar e devolver o acesso de alguém é `AccountAccess`, em `Identity.Application/Accounts`; as unidades de cada coordenador estão em `CoordinatedUnits`, em `Identity.Infrastructure/Persistence` | [PR 418](https://github.com/healthfy-app/sipat-online/pull/418) e [PR 462](https://github.com/healthfy-app/sipat-online/pull/462) |
| `SipatEventJournal`, `UserJournal`, `SignupLinkHistory`, `SignupDeskHistory` e `RegistryHistory` | `AuditedChange` e `AuditLines`, iguais para todos os módulos. O que cada assunto escreve está em `SipatLines`, `AccountLines`, `SignupLines` e `RegistryLines` | [PR 455](https://github.com/healthfy-app/sipat-online/pull/455) e [PR 462](https://github.com/healthfy-app/sipat-online/pull/462) |
| `PictureAddress` e `SignupPicture` | o endereço da foto do perfil é `ProfilePictureAddress`, em `Identity.Contracts`, e o da foto do cadastro é escrito na resposta da rota (`SignupWaitingResponse`). Os dois usam a versão de `PictureVersion`, em `Identity.Domain/Profile` | [PR 462](https://github.com/healthfy-app/sipat-online/pull/462) |
| `ISignupArrival` e `ISignupAdmissions` | saíram. Quem entra pelo cadastro recebe os treinamentos na mesma transação; a aprovação está em `SignupAdmission` e `ISignupChecks`, em `Identity.Application/Signup/Desk` | [PR 462](https://github.com/healthfy-app/sipat-online/pull/462) |
| `SignInProblems` | saiu. As recusas do login respondem por `ErrorResults`, como todas as outras | [PR 462](https://github.com/healthfy-app/sipat-online/pull/462) |
| `SignupEndpoints.AddPolicies` | os limites por endereço são `SignupLimitOptions`, na seção `SipatOnline:SignupLimits` | [PR 451](https://github.com/healthfy-app/sipat-online/pull/451) |
| `EmployeeLessonProgress` | o Learning publica `IPeopleProgress`, e o Identity pergunta por ele | [PR 444](https://github.com/healthfy-app/sipat-online/pull/444) |
| `EfPlatformUserManagementStore` | o caso de uso `ProvisionPlatformUser`, em `Identity.Application/Platform` | [PR 437](https://github.com/healthfy-app/sipat-online/pull/437) |
| `EfInitialClientAdminProvisioner` e `InitialAdminErrors` | `AccountOpening`, em `Identity.Application/Accounts`, que a Tenancy chama pelo contrato `ICompanyAccounts` | [PR 444](https://github.com/healthfy-app/sipat-online/pull/444) |
| `ListUsers` e `ManagedUsers` | saíram, com a rota `GET /api/admin/users`, que nenhuma tela chamava | [PR 462](https://github.com/healthfy-app/sipat-online/pull/462) |
| `PublishSipatEvent` | saiu com a rota dele. Quem publica é `LaunchProgram`, no Learning, pela rota `plan/launch` | [PR 466](https://github.com/healthfy-app/sipat-online/pull/466) |
| os filtros de empresa escritos à mão | `OfCompany`, `OfThePlatform` e `InScope`, do `CompanyFilter` | [PR 264](https://github.com/healthfy-app/sipat-online/pull/264), [PR 265](https://github.com/healthfy-app/sipat-online/pull/265) e [PR 451](https://github.com/healthfy-app/sipat-online/pull/451) |
| os validadores do FluentValidation no Identity e no Sipats | saíram, porque repetiam o que o domínio já confere | [PR 462](https://github.com/healthfy-app/sipat-online/pull/462) |

Como ficou (Fase 3c, Engagement, PRs [252](https://github.com/healthfy-app/sipat-online/pull/252) a [257](https://github.com/healthfy-app/sipat-online/pull/257)):
- **Projetos:** o módulo nasceu com Domain, Application, Infrastructure e Endpoints, e ganhou Contracts no [PR 444](https://github.com/healthfy-app/sipat-online/pull/444). O host liga o módulo com `AddEngagementModule()` e `MapEngagementEndpoints()`.
- **Casos de uso:** são 61, em `Engagement.Application`: 22 do chat (`Chat/Conversation`, `Chat/Moderation` e `Chat/Platform`), 24 dos comentários e das curtidas (`Comments/Threads`, `Comments/Moderation` e `Comments/Likes`) e 15 da Ajuda (`Help/Requests`, `Help/Lists` e `Help/Faq`). Os 11 serviços de antes, como `ChatService` (506 linhas) e `HelpDeskService`, deixaram de existir.
- **Regras:** estão no `Engagement.Domain`. A guarda dos textos (`TextGuard`) é a mesma para o chat, os comentários e a Ajuda, e o filtro de palavras (`WordFilter`), para o chat e os comentários. Os dois estão em `Text/`. Os quatro lados da Ajuda (quem pede, o atendimento da empresa, o suporte e a operação) são quatro classes em `Help/Counters/`.
- **Banco:** fica atrás das portas do Application, com 23 adaptadores `Ef*`. Cada mudança grava junto com a sua linha no histórico ([PR 459](https://github.com/healthfy-app/sipat-online/pull/459)).
- **Rotas:** são 61, em `Engagement.Endpoints/Chat`, `Comments` e `Help`.
- **Dependências de outros módulos:** o que mostrar de um vídeo vem de `IVideoCards`, e os treinamentos que a pessoa alcança, de `ITrainingReach`, os dois do Learning. O módulo publica `IPersonWritings`, para a cópia dos dados da pessoa, e implementa `ITrainingTraces`, que apaga o que se disse num treinamento excluído.
- **Erros e prazos:** as recusas estão em `ChatErrors`, `CommentErrors` e `HelpErrors`, no Domain, e os prazos em `ChatOptions`, `CommentOptions` e `HelpOptions`. O que se apaga com o tempo está em `ChatRetention`, `CommentRetention` e `HelpRetention`, rodados por um trabalhador só (`RetentionWorker`).
- **O caminho mudou no meio:** o [PR 253](https://github.com/healthfy-app/sipat-online/pull/253) pôs portas sobre os serviços que existiam, uma por lado da Ajuda. Os PRs [255](https://github.com/healthfy-app/sipat-online/pull/255) a [257](https://github.com/healthfy-app/sipat-online/pull/257) trocaram os serviços e essas portas por casos de uso, e é o que vale.

Como ficou (Fase 3d, Learning, PRs [258](https://github.com/healthfy-app/sipat-online/pull/258) a [262](https://github.com/healthfy-app/sipat-online/pull/262), [264](https://github.com/healthfy-app/sipat-online/pull/264), [437](https://github.com/healthfy-app/sipat-online/pull/437) a [444](https://github.com/healthfy-app/sipat-online/pull/444) e [446](https://github.com/healthfy-app/sipat-online/pull/446)):
- **Projetos:** Domain, Application, Infrastructure, Endpoints e Contracts. O host liga o módulo com `AddLearningVideos(configuration)`, `AddLearningModule()` e `MapLearningEndpoints()`. São 30.772 linhas, 40% do back-end.
- **Casos de uso:** são 181. O `Learning.Application` tem 28 pastas, uma por assunto. Os serviços grandes saíram: `LearningDistributionService` (869 linhas), `LearningService` (832), `SipatPlanService` (632 linhas e 11 dependências), `LearningEngagementService` e `PlatformCourseCatalogService`.
- **Regras:** o que decide sem banco está no `Learning.Domain` (catálogo, jogos, dias, progresso, legendas e qualidade) ou numa classe pura do Application. `DayPlan` decide como um dia entregue vira o que o treinamento tem agora, e `ExtrasPlan` cuida de quando só os extras mudaram. O [PR 443](https://github.com/healthfy-app/sipat-online/pull/443) rodou o código antigo e o novo em 7.500 treinamentos sorteados: a única diferença é a que o PR declara, a de um jogo repetido no mesmo Título.
- **Portas de entrada:** quem abre ou muda uma coisa da empresa passa por `CompanyTrainingDoor` (treinamentos), `CompanyGameDoor` (jogos) ou `CertificateTemplateDoor` (modelo do certificado). Cada uma diz quem entra e em que ordem as recusas saem.
- **Banco:** as quatro portas com mais de 8 métodos (`ILearningStore`, `IPlatformCourseCatalogStore`, `IGameModuleStore` e `IDirectVideoUploadStore`) foram divididas por assunto. São 65 adaptadores `Ef*`.
- **Rotas:** são 180, uma pasta por assunto em `Learning.Endpoints`. O `PlatformCourseCatalogEndpoints`, que tinha 1.237 linhas, deixou de existir.
- **Trabalho em segundo plano:** o que se decide sobre conversão, legenda e dublagem está no Application (`Conversion`, `Captions` e `Dubs`); o ffmpeg e o Workers AI ficam na Infrastructure.
- **Dependências de outros módulos:** só pelos contratos, com a exceção do ADR 0002: as consultas do Learning leem a situação do treinamento como o Sipats a define.
- **Erros:** são 39 catálogos, um por assunto. O status vem do tipo do erro: o [PR 437](https://github.com/healthfy-app/sipat-online/pull/437) comparou os 214 códigos com as tabelas antigas, e nenhum status mudou.

### Fase 4 — Host e limpeza geral

- O `Program.cs` só compõe os módulos, e os limites de requisição vão para `Options`.
- `InfrastructureServiceCollectionExtensions` some: cada módulo registra o seu.
- Os dados de demonstração vão para `SipatOnline.DevelopmentData`.
- `dist/` sai do Git, depois de confirmar que nenhum projeto do Cloudflare Pages lê essa pasta.
- As listas de exceção do placar zeram e as travas viram limite fixo. Onde houver regra do compilador, ela assume: IDE0130 (namespace igual à pasta) e, se adotarmos o StyleCop, SA1402 (um tipo por arquivo).

Como ficou (Fase 4, PRs [265](https://github.com/healthfy-app/sipat-online/pull/265), [266](https://github.com/healthfy-app/sipat-online/pull/266), [451](https://github.com/healthfy-app/sipat-online/pull/451), [454](https://github.com/healthfy-app/sipat-online/pull/454), [455](https://github.com/healthfy-app/sipat-online/pull/455), [466](https://github.com/healthfy-app/sipat-online/pull/466) e [467](https://github.com/healthfy-app/sipat-online/pull/467)):
- **Host:** o `Program.cs` tem 17 linhas. O que ele chama está em `Api/Hosting` (log, observabilidade, HTTP, módulos, a ordem dos passos, as rotas e os comandos) e em `Api/Middleware`.
- **Configuração:** cada assunto tem as suas `Options`. Um valor errado impede a API de subir, e a mensagem diz a chave. Algumas ficaram sem essa conferência, como os proxies e o cofre do pagamento; o motivo está no [PR 451](https://github.com/healthfy-app/sipat-online/pull/451). Os limites de requisição estão nas seções `RequestRates`, `LoginRateLimit`, `SignupLimits` e `WritingPace`, todas de `SipatOnline`.
- **Registro:** o `InfrastructureServiceCollectionExtensions` continua, com sete chamadas, só para o que é de todos: endereços, banco, chaves, contexto do pedido, políticas, ritmo de escrita e retenção. O resto é de cada módulo, um registro por assunto.
- **Entidades:** são 75, um tipo por arquivo, em `Persistence/<Módulo>`, na pasta do módulo que grava a tabela. Onde são muitas, há uma pasta por assunto. O nome da tabela e o esquema não mudaram.
- **Dados de demonstração:** estão em `SipatOnline.DevelopmentData` (34 arquivos), registrado só em desenvolvimento. O que o banco precisa ter no começo é de cada módulo, por `IDatabaseSeed`.
- **Peças comuns:** `AuditedChange` e `AuditLines` (a mudança e a linha do histórico na mesma transação), `Done` (o caso de uso que não tem o que responder), `AfterCommit` (o cache esquecido só depois da confirmação), `Page<T>` e `PageRequest` (listas de 100 em 100) e `SearchPattern` (o texto da busca).
- **Empresa encerrada:** cada rota diz quem ela ainda atende depois do último dia, com `WhenCompanyCloses`. São 45 rotas; antes era uma lista de endereços guardada longe delas.
- **`dist/`:** saiu do Git no [PR 428](https://github.com/healthfy-app/sipat-online/pull/428). O `deploy-cloudflare.yml` monta o portal antes de usar a pasta.
- **Placar:** nenhuma exceção em 24/12/2026. A IDE0130 e a SA1402 não foram ligadas: o `ModulePatternTests` confere o namespace em todo o `src`, e a trava `file-types`, um tipo por arquivo. O que entrou no compilador foi a IDE0005: `using` sem uso reprova no CI.
- **Testes do servidor:** estão em pastas por módulo, como o código ([PR 472](https://github.com/healthfy-app/sipat-online/pull/472)). Valem para eles as mesmas travas do código: um tipo e até 300 linhas por arquivo ([PR 477](https://github.com/healthfy-app/sipat-online/pull/477)).

### Trilha do front (em paralelo; antes de cada tarefa de tela, aviso para trocar para o Sonnet)

- **F1:**
  - `api.ts` dividido por área (`api/<área>.ts`, com `api/index.ts` reexportando tudo);
  - `App.tsx` dividido em `app/`;
  - `fetch` só dentro de `api/`. É o "consulta direto" do front, hoje em 5 arquivos.
- **F2:** pastas por área, um componente exportado por arquivo e nomes de plano num catálogo único.
- **F3:** telas grandes viram componentes e hooks de dados (`use<Coisa>`), com até 300 linhas.
- **F4:** ESLint (typescript-eslint e react-hooks), com placar.
- **F5:**
  - CSS escrito à mão vira Tailwind;
  - cores `#hex` viram tokens do tema;
  - a impressão digital de estilos é conferida antes e depois, e `/learning` fica idêntico.
  - A trava `colors` liga aqui.

Como ficou (trilha do front, PRs [267](https://github.com/healthfy-app/sipat-online/pull/267), [428](https://github.com/healthfy-app/sipat-online/pull/428), [445](https://github.com/healthfy-app/sipat-online/pull/445), [447](https://github.com/healthfy-app/sipat-online/pull/447), [448](https://github.com/healthfy-app/sipat-online/pull/448), [452](https://github.com/healthfy-app/sipat-online/pull/452), [465](https://github.com/healthfy-app/sipat-online/pull/465), [468](https://github.com/healthfy-app/sipat-online/pull/468), [469](https://github.com/healthfy-app/sipat-online/pull/469), [470](https://github.com/healthfy-app/sipat-online/pull/470) e [471](https://github.com/healthfy-app/sipat-online/pull/471)):
- **F1:** o `api.ts` virou `src/api/`, com 35 arquivos, um por assunto; o `index.ts` reexporta os outros. O `App.tsx` caiu de 1.085 para 114 linhas, com o resto em `src/app/`. Fora de `src/api/`, só `telemetry.ts` e `vitals.ts` chamam a API, com o aviso de erro e a medida da página, que não esperam resposta.
- **F2:** os planos têm um lugar só. A tela diz o que está travado, e o plano, o metal e a frase saem de `plans/planCatalog.ts` e `plans/offers.ts`. As pastas novas são por assunto (`app`, `appearance`, `certificate` e `learning/day`, entre outras). Os 63 arquivos que estavam soltos na raiz de `src` foram para a pasta do assunto ([PR 514](https://github.com/healthfy-app/sipat-online/pull/514)); ficaram cinco, fora os testes do `App`. Um arquivo com mais de um componente só existe quando eles são peças pequenas da mesma família, como as de `components/ui/card.tsx`.
- **F3:** nenhum arquivo de produção passa de 300 linhas; eram 32. As telas grandes viraram componentes, ganchos de leitura e cálculo separado. A trava conta também os testes ([PR 474](https://github.com/healthfy-app/sipat-online/pull/474) e [PR 477](https://github.com/healthfy-app/sipat-online/pull/477)). Ficam fora as traduções (`i18n/es.ts` tem 6.198 linhas) e as notas de versão.
- **F4:** o portal, o player e o site dividem as mesmas regras de ESLint, em `src/Web/lint.mjs`: as duas dos hooks do React e o tamanho das funções. Um aviso reprova no CI (`--max-warnings 0`) ([PR 514](https://github.com/healthfy-app/sipat-online/pull/514)). O [PR 471](https://github.com/healthfy-app/sipat-online/pull/471) tirou 110 exportações que nenhum outro arquivo pedia, e a trava `exports` impede que voltem.
- **F5:** o CSS do portal caiu de 9.921 linhas em 16 arquivos para 737 em 5: letras, tema, paleta, animações e o que vale para o elemento (`ui/base.css`). As cores e as curvas têm nome em `ui/palette.css` e `ui/motion.css`. O que mudou na tela está listado no [PR 468](https://github.com/healthfy-app/sipat-online/pull/468), que comparou no Chrome cada tela desenhada pelos testes, no computador e no celular.
- **Peças comuns:** `components/ui/note.tsx` (os avisos), `lib/useServerPage.ts` (a lista que vem do servidor por página), `components/ErrorBoundary.tsx` (a tela que falha não fica em branco) e `lib/limits.ts` (os limites dos campos).
- **Conferido por teste dos dois lados:** os limites (`LimitsOnBothSidesTests`), os planos (`PlanTableTests`), as recusas em espanhol (`SpanishRefusalsTests`) e as contas do progresso e dos pontos, com os exemplos de `tests/shared`.

### Correção da revisão técnica de 21/12

Em 21/12/2026 o código passou por uma revisão técnica, só de leitura. Ela achou 95 pontos no back-end e 40 no front, nenhum deles P0. O relatório ficou fora do Git. No back-end, quase tudo vinha de seis causas: histórico que dependia da ordem das gravações, duas pessoas gravando por cima uma da outra, dois commits onde devia haver um, muitas consultas nos caminhos mais usados, regra fora do Application e peças repetidas.

A correção saiu em duas levas. A primeira, nos PRs [407](https://github.com/healthfy-app/sipat-online/pull/407) a [413](https://github.com/healthfy-app/sipat-online/pull/413), [415](https://github.com/healthfy-app/sipat-online/pull/415) a [421](https://github.com/healthfy-app/sipat-online/pull/421) e [425](https://github.com/healthfy-app/sipat-online/pull/425) a [428](https://github.com/healthfy-app/sipat-online/pull/428), já está em produção. A segunda, nos PRs [449](https://github.com/healthfy-app/sipat-online/pull/449), [450](https://github.com/healthfy-app/sipat-online/pull/450), [452](https://github.com/healthfy-app/sipat-online/pull/452), [453](https://github.com/healthfy-app/sipat-online/pull/453), [456](https://github.com/healthfy-app/sipat-online/pull/456) a [464](https://github.com/healthfy-app/sipat-online/pull/464), [466](https://github.com/healthfy-app/sipat-online/pull/466), [467](https://github.com/healthfy-app/sipat-online/pull/467) e [469](https://github.com/healthfy-app/sipat-online/pull/469), em 24/12/2026 só está na `dev`.

Como ficou (correção da revisão técnica de 21/12):
- **Histórico:** a mudança e a linha dela gravam juntas, por `AuditedChange` ([PR 415](https://github.com/healthfy-app/sipat-online/pull/415) e [PR 455](https://github.com/healthfy-app/sipat-online/pull/455)). Fora o `EfAuditTrail`, nenhum adaptador EF escreve no histórico. Salvar sem mudar nada deixou de criar linha, e a mudança em lote de vídeos e jogos deixa uma linha por item ([PR 457](https://github.com/healthfy-app/sipat-online/pull/457), [PR 462](https://github.com/healthfy-app/sipat-online/pull/462) e [PR 464](https://github.com/healthfy-app/sipat-online/pull/464)).
- **Duas pessoas ao mesmo tempo:** quem muda espera a vez, e só depois lê o que precisa para decidir. A ordem das esperas é sempre a mesma: treinamento, conteúdo e dia ([PR 457](https://github.com/healthfy-app/sipat-online/pull/457)), com a empresa antes dos dias ([PR 461](https://github.com/healthfy-app/sipat-online/pull/461)). A lista, peça por peça, está no [mapa de classes](2026-12-09-refatoracao-mapa-de-classes.md), depois da Fase 4.
- **Banco:** as consultas dos caminhos mais usados diminuíram. O relatório de curtidas faz 10 no lugar de 17 ([PR 459](https://github.com/healthfy-app/sipat-online/pull/459)), e a conferência dos dias de um treinamento (de 14 dias com 10 vídeos cada), 2 no lugar de cerca de 154 ([PR 413](https://github.com/healthfy-app/sipat-online/pull/413)). Os números foram contados no código, não medidos em produção.
- **Rotas:** saíram 20, que nenhuma tela chama mais, e entrou uma, `GET /api/platform/companies/{id}`. A lista está no mapa de classes. Depois entraram as da página da API e a da voz de cada pessoa. O contrato tem 430 linhas.
- **Erros:** a recusa de uma regra responde com código e frase ([PR 458](https://github.com/healthfy-app/sipat-online/pull/458) e [PR 462](https://github.com/healthfy-app/sipat-online/pull/462)). Três respostas levam só o status: 401 para quem está sem sessão, 403 para quem não tem o perfil que a rota pede e 429 para o endereço que passa do limite de pedidos por minuto.
- **Subida para a VM:** o deploy confere `/health/ready`, que só responde com a API no ar e o banco acessível, e volta sozinho para a versão anterior quando a nova não liga ([PR 458](https://github.com/healthfy-app/sipat-online/pull/458)). A volta foi provada numa simulação, não numa VM.
- **Testes:** no GitHub, os testes de banco falham quando não há Docker; antes eram pulados ([PR 457](https://github.com/healthfy-app/sipat-online/pull/457)). Os 19 que convertem vídeo, que o CI sempre pulava, passaram a rodar, com a mesma versão do ffmpeg da imagem da API ([PR 463](https://github.com/healthfy-app/sipat-online/pull/463) e [PR 466](https://github.com/healthfy-app/sipat-online/pull/466)).
- **O que ficou de fora:** está na seção 12.

As dez migrations da correção, a da dublagem, a do desempenho e as quatro da segunda revisão:

| Migration | O que acrescenta | Por quê | PR |
| --- | --- | --- | --- |
| `20270203100000_AddCompanyVideoUploads` | tabela `tenancy."CompanyVideoUploads"` | saber de que empresa é um envio de vídeo desde o começo | [PR 409](https://github.com/healthfy-app/sipat-online/pull/409) |
| `20270203110000_AddChatRemovedIndex` | índice parcial em `chat."Messages"` | achar as mensagens removidas sem ler o grupo inteiro | [PR 411](https://github.com/healthfy-app/sipat-online/pull/411) |
| `20270203120000_AddMissingFilterIndexes` | cinco índices no progresso, nas aulas e nos certificados | consultas que filtravam por colunas sem índice | [PR 417](https://github.com/healthfy-app/sipat-online/pull/417) |
| `20270203130000_AddPartnerDemoIndex` | índice único em `tenancy."Tenants"` | uma empresa de demonstração por parceiro | [PR 415](https://github.com/healthfy-app/sipat-online/pull/415) |
| `20270204120000_AddPortalBannerVersion` | coluna calculada pelo banco em `tenancy."Tenants"` | a capa nova não aparecia quando tinha o tamanho da antiga | [PR 460](https://github.com/healthfy-app/sipat-online/pull/460) |
| `20270204120100_AddCompanyAccessChanges` | tabela `tenancy."CompanyAccessChanges"` e um índice | as mudanças de prazo de uma empresa eram lidas do texto da auditoria | [PR 460](https://github.com/healthfy-app/sipat-online/pull/460) |
| `20270204120200_AddSiteOrderIndexes` | quatro índices em `tenancy."SiteOrders"` | procurar o pedido pela cobrança, pelo CNPJ e pela empresa | [PR 460](https://github.com/healthfy-app/sipat-online/pull/460) |
| `20270204140000_AddCommentQuestions` | coluna `IsQuestion`, calculada pelo banco, e um índice parcial em `comments."Comments"` | saber se um comentário é pergunta era recalculado a cada leitura | [PR 459](https://github.com/healthfy-app/sipat-online/pull/459) |
| `20270204150000_AddGameThatOpensALesson` | coluna opcional `OpensLessonId` em `learning."PlatformCourseModuleLinks"`, com índice e chave | um jogo posto antes do primeiro vídeo ia parar no fim do dia anterior | [PR 461](https://github.com/healthfy-app/sipat-online/pull/461) |
| `20270204160000_AddCourseCategoryKey` | índice e chave da categoria em `learning."PlatformCourses"` | apagar uma categoria deixava o treinamento apontando para o nada. Antes de criar a chave, ela deixa sem categoria os que já estavam assim | [PR 464](https://github.com/healthfy-app/sipat-online/pull/464) |
| `20270204160100_AddVideoCasts` | tabela `learning."PlatformVideoCasts"` | guardar quem fala em cada vídeo e com que voz foi dublado | [PR 475](https://github.com/healthfy-app/sipat-online/pull/475) |
| `20270204160200_AddSiteOrderLetInAt` | coluna `LetInAt` em `tenancy."SiteOrders"` | a empresa bloqueada antes de abrir não ganhava os 30 dias quando entrava | [PR 505](https://github.com/healthfy-app/sipat-online/pull/505) |
| `20270204160300_AddGameQuestionNumbers` | coluna `NextQuestionNumber` em `learning."GameModules"` | a resposta ficava com o lugar da pergunta, e não com a pergunta | [PR 508](https://github.com/healthfy-app/sipat-online/pull/508) |
| `20270204160350_RemoveLeftCatalogRows` | só dados: apaga linhas de vídeos e treinamentos que não existem mais | apagar um vídeo deixava para trás de quem ele era, os assuntos e os planos | [PR 508](https://github.com/healthfy-app/sipat-online/pull/508) |
| `20270204160400_ReleaseJudgedChatMessages` | só dados: solta mensagens de denúncia já julgada | elas ficavam guardadas como prova para sempre | [PR 513](https://github.com/healthfy-app/sipat-online/pull/513) |
| `20270204170000_AddWatchedMilliseconds` | coluna calculada pelo banco em `learning."LearningProgress"` | os relatórios somavam os trechos assistidos a cada leitura | [PR 497](https://github.com/healthfy-app/sipat-online/pull/497) |

Duas reescrevem uma tabela inteira uma vez, na subida: `AddPortalBannerVersion` (empresas) e `AddCommentQuestions` (comentários). O tempo disso com os dados de produção não foi medido ([PR 459](https://github.com/healthfy-app/sipat-online/pull/459) e [PR 460](https://github.com/healthfy-app/sipat-online/pull/460)). A limpeza das categorias, na `AddCourseCategoryKey`, também não foi testada com dados ([PR 464](https://github.com/healthfy-app/sipat-online/pull/464)).

### Segunda revisão, de 24/12

Terminada a correção, o código inteiro foi medido de novo, atrás do que ainda pedia refatoração. Como ficou:

- **Funções grandes no servidor:** 65 métodos passavam de 60 linhas, 7 parâmetros, 15 decisões ou 3 blocos um dentro do outro. Nenhum passa mais ([PR 484](https://github.com/healthfy-app/sipat-online/pull/484) e [PR 485](https://github.com/healthfy-app/sipat-online/pull/485)). A parte que saiu de cada um tem o nome do que faz, e o que andava em listas compridas de parâmetros virou um valor com nome, como `WatchedLesson`, `GrantedVideo`, `CommentVoice` e `TenantRole`. O código antigo e o novo receberam as mesmas entradas, e as respostas foram comparadas inteiras. A trava é o `MethodShapeTests`, com quatro linhas no placar ([PR 487](https://github.com/healthfy-app/sipat-online/pull/487)).
- **Funções grandes no front:** 100 funções passavam de 150 linhas, 20 decisões, 5 parâmetros ou 4 blocos. Nenhuma passa mais ([PR 490](https://github.com/healthfy-app/sipat-online/pull/490), [PR 491](https://github.com/healthfy-app/sipat-online/pull/491), [PR 493](https://github.com/healthfy-app/sipat-online/pull/493), [PR 496](https://github.com/healthfy-app/sipat-online/pull/496)). A trava é o ESLint, igual no portal, no player e no site.
- **Regra no Domain:** a regra que só precisa do Domain saiu do Application, com os erros dela ([PR 492](https://github.com/healthfy-app/sipat-online/pull/492)). O Domain dos cinco módulos passou de 192 para 432 arquivos. É a P12 do [ADR 0001](../../adr/0001-padrao-de-acesso-a-dados.md), e o `DomainRuleTests` acusa a próxima regra fora do lugar.
- **Pastas por assunto:** nenhuma pasta tem mais de 45 arquivos, no servidor ([PR 494](https://github.com/healthfy-app/sipat-online/pull/494)) e nas telas ([PR 514](https://github.com/healthfy-app/sipat-online/pull/514)).
- **Bibliotecas:** as do servidor e o nginx ([PR 489](https://github.com/healthfy-app/sipat-online/pull/489)) e as das telas ([PR 495](https://github.com/healthfy-app/sipat-online/pull/495)) estão em dia. Ficaram de propósito o `three` 0.187 e o `motion` 12. O motivo está no PR.
- **Revisão independente:** cada módulo, a base, o portal, o player, o site, o deploy e os testes foram lidos por quem não tinha escrito o código. Os achados foram corrigidos nos PRs [501](https://github.com/healthfy-app/sipat-online/pull/501), [505](https://github.com/healthfy-app/sipat-online/pull/505), [506](https://github.com/healthfy-app/sipat-online/pull/506), [508](https://github.com/healthfy-app/sipat-online/pull/508), [510](https://github.com/healthfy-app/sipat-online/pull/510), [511](https://github.com/healthfy-app/sipat-online/pull/511), [512](https://github.com/healthfy-app/sipat-online/pull/512) e [513](https://github.com/healthfy-app/sipat-online/pull/513).
- **Peças repetidas:** as telas dividem o envio que trava o botão, a busca que espera a digitação, a lista que se relê e o aviso que some ([PR 482](https://github.com/healthfy-app/sipat-online/pull/482)). No servidor, a fila das legendas e a das dublagens são uma peça só ([PR 481](https://github.com/healthfy-app/sipat-online/pull/481)) .
- **API descrita:** `/api/platform/docs` mostra, só para a operação, o que cada rota recebe e responde, quem pode chamar e para que serve. Tudo é lido do código, e uma rota nova sem isso reprova ([PR 478](https://github.com/healthfy-app/sipat-online/pull/478) e [PR 486](https://github.com/healthfy-app/sipat-online/pull/486)).
- **Espanhol:** todas as telas do portal, e não só a do participante. Um texto novo sem tradução reprova ([PR 479](https://github.com/healthfy-app/sipat-online/pull/479)).
- **Dublagem com mais de uma pessoa:** cada uma ganha a sua voz, e a operação corrige uma sem mexer nas outras ([PR 475](https://github.com/healthfy-app/sipat-online/pull/475) e [PR 480](https://github.com/healthfy-app/sipat-online/pull/480)).
- **Testes:** os do servidor e os do portal estão divididos por assunto, sem perder nenhum ([PR 474](https://github.com/healthfy-app/sipat-online/pull/474) e [PR 477](https://github.com/healthfy-app/sipat-online/pull/477)). O da planilha do RH deixou de depender da velocidade da máquina ([PR 483](https://github.com/healthfy-app/sipat-online/pull/483)).

### Depois da próxima subida para produção, apagar

Cada item desta lista só continua no código ou no banco por causa da versão que está em produção: ela ainda usa isso, e um deploy pode voltar para ela. Depois que a próxima versão estiver no ar, sai:

- a coluna `CustomDomain` de `tenancy."Tenants"` e o índice `IX_Tenants_CustomDomain` ([PR 460](https://github.com/healthfy-app/sipat-online/pull/460));
- a tabela `learning."SipatPrograms"`, com `SipatProgramEntity`, e a coluna `LearningLessons.SectionTitle`, que o código ainda lê ([PR 464](https://github.com/healthfy-app/sipat-online/pull/464));
- a coluna `CardAttempts` de `tenancy."SiteOrders"`, que nenhum código usa mais;
- a tabela `identity."CompanyProfileRules"`, que já saiu do modelo, e a linha dela em `deploy/scripts/delete-company.sql` ([PR 462](https://github.com/healthfy-app/sipat-online/pull/462));
- `FormerSectionName`, em `MailServerOptions` e `SiteMailOptions`, com a leitura em `SiteMailServices` e os exemplos em `StartupOptionsTests`. Antes, `deploy/compose.production.yaml` precisa passar de `SipatOnline__QuoteMail__*` e `SipatOnline__SiteOrders__SiteUrl` para `SipatOnline__Mail__*` e `SipatOnline__Site__SiteUrl` ([PR 460](https://github.com/healthfy-app/sipat-online/pull/460));
- as formas sem página `ListEntries`, `ListSiteOrders` e `ListQuoteRequests`, que respondem quando o pedido vem sem `offset` nem `limit`. As telas já pedem por página ([PR 460](https://github.com/healthfy-app/sipat-online/pull/460) e [PR 469](https://github.com/healthfy-app/sipat-online/pull/469));
- `AccessChangesFromAuditSeed`, que a cada deploy copia do texto da auditoria as mudanças de prazo ([PR 460](https://github.com/healthfy-app/sipat-online/pull/460));
- o campo `Rules` de `CompanyRegistry`, sempre vazio, que uma página de Colaboradores aberta antes da subida ainda lê ([PR 462](https://github.com/healthfy-app/sipat-online/pull/462)).

As colunas, o índice e as tabelas pedem uma migration. O resto não mexe no banco.

## 10. Placar

| Medida | Início (Fase 0) | Fase 3b-6 | Agora (24/12/2026) | Meta | Zera na | Trava desde |
| --- | --- | --- | --- | --- | --- | --- |
| Arquivos de rota que usam o banco | 11 (83 usos) | 9 (79 usos) | 0 | 0 | Fases 1, 3d e 4 | Fase 0 |
| Serviços com regra e banco misturados | 37 | não medido | 0. Dos 37 nomes, 30 saíram, 5 estão no Application sem banco e 2 estão na Infrastructure e só gravam ou copiam | 0 | Fases 1, 3 e 4 | — |
| Filtros de empresa escritos à mão | 183 | 181 em 47 arquivos; parte deles é o único filtro (ver abaixo) | 0 | 0 | Fases 3 e 4 | Fase 2 |
| Arquivos com mais de um tipo | 127 | 106 | 0 | 0 | Fases 1, 3 e 4 | Fase 0 |
| Arquivos acima de 300 linhas (C# / TS) | 32 / 32 | 27 / 32 | 0 / 0. O maior tem 254 / 300 | 0 / 0 | Fase 3 / F3 | Fase 0 |
| Maior interface | 22 métodos (4 interfaces acima de 8) | 22 métodos (4 acima de 8) | 8 métodos | até 8 | Fase 3d | Fase 0 |
| Maior construtor | 11 dependências (29 serviços acima de 6) | 11 dependências (20 acima de 6) | 6 dependências | até 6 | Fases 3 e 4 | Fase 0 |
| Back-end dentro dos módulos | 20% | não medido | 87,4% (73.691 de 84.290 linhas) | 90% ou mais | Fase 3 | — |
| Prazos fixos fora de `Options` | 66 | 63 em 27 arquivos | 0 | 0 | Fases 3 e 4 | Fase 1 |
| Endereços (URLs) no código, fora de `Options` (C# e TS) | não medido | 39 em 21 arquivos | 0. O portal e o player têm, cada um, um arquivo de endereços | 0 | Fase 4 (C#) e F2 (front) | Fase 1 |
| Mensagens soltas no C# | 737 | não medido | 0 fora dos catálogos | 0 fora dos catálogos | Fase 3 | [PR 467](https://github.com/healthfy-app/sipat-online/pull/467) (`texts`) |
| Cores `#hex` no front (app e player) | 418 | não medido | 0 fora dos arquivos de cores | 0 fora do tema | F5 | [PR 465](https://github.com/healthfy-app/sipat-online/pull/465) (`colors`) |
| Nomes de plano escritos à mão (C# e TS, sem testes) | 77 | C# 0 / TS 75 | C# 0 / TS 0 | um lugar só | Fase 1 (C#) e F2 (front) | Fase 1 (C#) e [PR 465](https://github.com/healthfy-app/sipat-online/pull/465) (front) |
| Dados de demonstração na `Infrastructure` | 1.298 linhas | não medido | 0. São 1.115 linhas em `SipatOnline.DevelopmentData` | 0 | Fase 4 | — |
| CSS escrito à mão | 10.313 linhas | não medido | 1.465 linhas (portal 812, player 458 e site 195). O portal e o site não têm classe de tela em folha de estilo | 0 | F5 | [PR 468](https://github.com/healthfy-app/sipat-online/pull/468) (`styled-classes`) |
| Métodos do C# acima de 60 linhas, 7 parâmetros, 15 decisões ou 3 blocos | não medido | não medido | 0 (eram 65) | 0 | Segunda revisão | [PR 487](https://github.com/healthfy-app/sipat-online/pull/487) |
| Funções do front acima de 150 linhas, 20 decisões, 5 parâmetros ou 4 blocos | não medido | não medido | 0 (eram 100) | 0 | Segunda revisão | [PR 514](https://github.com/healthfy-app/sipat-online/pull/514) (ESLint) |

Em 24/12/2026 o `scoreboard.txt`, em `tests/SipatOnline.ArchitectureTests/Baselines`, só tem o cabeçalho: nenhum arquivo é exceção em nenhuma das 19 travas. As últimas a entrar foram `exports` ([PR 471](https://github.com/healthfy-app/sipat-online/pull/471)), um arquivo do front só exporta o que outro arquivo pede, as quatro do tamanho de um método ([PR 487](https://github.com/healthfy-app/sipat-online/pull/487)) e `folder-files`, o número de arquivos numa pasta ([PR 494](https://github.com/healthfy-app/sipat-online/pull/494)). As linhas são contadas como o placar conta (`RepositoryFiles.CountLines`), sem as migrations, os testes, as traduções e as notas de versão. O teste `Prints_what_is_still_hardcoded`, que imprimia as medidas sem trava, não existe mais.

As duas metas que não foram cumpridas como estão escritas:
- **Back-end dentro dos módulos:** faltam 2,6 pontos para os 90%. O que está fora é o banco comum (as 75 entidades e a configuração delas ficam na `Infrastructure`, pelo ADR 0001), o Api, os `BuildingBlocks` e a demonstração.
- **CSS:** o que sobrou são as letras, o tema, a paleta, as animações, o que vale para o elemento e a folha do player, que é um pacote à parte.

Duas correções da Fase 3b-4:
- **Filtros à mão:** até a 3b-3, este placar dizia que os 182 estavam todos cobertos pelo filtro global. Não estão. A tabela de pessoas fica fora do filtro global, e a operação, que não tem empresa, lê as linhas de qualquer uma. Nesses casos, o filtro escrito à mão é o único. Por isso eles não podem ser só apagados: antes, a consulta precisa receber a empresa de outro jeito. Isso fica para a limpeza do fim da 3b. Como ficou: a consulta diz a empresa por `OfCompany` ou `InScope`, do `CompanyFilter` ([PR 264](https://github.com/healthfy-app/sipat-online/pull/264), [PR 265](https://github.com/healthfy-app/sipat-online/pull/265) e [PR 451](https://github.com/healthfy-app/sipat-online/pull/451)).
- **Prazos fixos:** a trava `timespans` não vê números negativos. O fuso de Brasília (`TimeSpan.FromHours(-3)`) está escrito à mão em 5 arquivos e não entra nos 63. Isso fica para a Fase 4. Como ficou: está num lugar só, `Brasilia.Offset` ([PR 266](https://github.com/healthfy-app/sipat-online/pull/266)).

## 11. Decisões que tomei (para você conferir)

1. **Caminho B** (projetos por módulo, persistência comum), não o C.
2. **Tenancy é o piloto.** É pequeno, tem rota sem teste e serviço que mistura regra e banco, então mostra o padrão inteiro.
3. **Engagement é um módulo novo** (Chat, Comentários e Ajuda). Cadastro e Perfil entram em Identity.
4. **Nomes:** `Store` continua para escrita, porque é o nome que o projeto já usa; `Queries` fica para leitura.
5. **Sem MediatR:** caso de uso é uma classe simples.
6. **Limites:** 300 linhas por arquivo, 8 métodos por interface e 6 dependências por construtor.
7. **Testes de proteção entram**, apesar da regra "sem testes novos" (seção 8).
8. **As travas de valores fixos só ligam quando a alternativa existe.** Isso vale para `timespans`, `urls`, `plan-names`, `colors`, `messages` (que virou `texts`) e `tenant-filters`:
   - Options e catálogos na Fase 1;
   - filtro global na Fase 2;
   - tema no F5.

   Até lá, o teste só mostra os números. Assim as sessões Código e Dev não travam no meio do go-live.

## 12. Fica para decidir na fase

- A fronteira entre Sipats e Learning (Fase 3a, com ADR). **Decidido:** o registro do treinamento é do Sipats, e a montagem, a distribuição e o andamento são do Learning, pelo [ADR 0002](../../adr/0002-fronteira-sipats-learning.md) ([PR 240](https://github.com/healthfy-app/sipat-online/pull/240)). O código passou a cumprir no [PR 444](https://github.com/healthfy-app/sipat-online/pull/444).
- `dist/` e o Cloudflare Pages (Fase 4). **Decidido:** `dist/` saiu do Git no [PR 428](https://github.com/healthfy-app/sipat-online/pull/428). Nenhum deploy lia a pasta guardada: cada um monta a sua.
- O primeiro `<Módulo>.Contracts`, quando o `SipatPlanService` deixar de chamar `LearningDistributionService` e `TenantPlanService` direto. **Decidido:** o primeiro foi `SipatOnline.Learning.Contracts` ([PR 442](https://github.com/healthfy-app/sipat-online/pull/442)). Hoje os cinco módulos têm o seu.
- Um `DbContext` por módulo, só se o caminho B não bastar. **Não decidido:** continua um só, com um histórico de migrations. Fica com o operador.

Também ficam com o operador os pontos que a correção da revisão técnica não pôde fechar sozinha:
- **Pedem uma leitura da produção:** o índice único do nome de categoria e de assunto ([PR 458](https://github.com/healthfy-app/sipat-online/pull/458)) e o da matrícula ([PR 462](https://github.com/healthfy-app/sipat-online/pull/462)), para saber antes se há repetidos, e o acerto dos vídeos que as empresas enviaram antes do [PR 407](https://github.com/healthfy-app/sipat-online/pull/407), que continuam sem dono.
- **Antes da próxima subida para produção:** uma consulta de leitura das empresas com `LogoReference` fora de `/api/tenant/logo/`, que ficam sem logo no login ([PR 460](https://github.com/healthfy-app/sipat-online/pull/460)).
- **Pede medição:** o índice de texto para a busca do chat ([PR 459](https://github.com/healthfy-app/sipat-online/pull/459)).
- **Decisões do produto:** criar a conta do parceiro só na aprovação, confirmar o e-mail de quem pede e soltar os endereços das recusas antigas ([PR 460](https://github.com/healthfy-app/sipat-online/pull/460)); os termos de uso e o registro do aceite no site ([PR 449](https://github.com/healthfy-app/sipat-online/pull/449)); e o que sai no PDF do orçamento ([PR 456](https://github.com/healthfy-app/sipat-online/pull/456)).

## 13. Riscos

| Risco | Como evito |
| --- | --- |
| Conflito com o trabalho das outras sessões | Um módulo por vez. PR de mover é mecânico, revisado e mergeado no mesmo dia. Arquivo quente só com janela combinada |
| O filtro global esconder algo de que alguém precisa (operação, tarefas em segundo plano) | Sem empresa no contexto, não há filtro. Lista fechada de exceções, sonda e testes de integração. Deploy fora do horário |
| Renomear tabela sem querer ao mover uma entidade | `HasPendingModelChanges` falso em teste |
| Mudar a API sem querer | Contrato das rotas |
| O programa parar no meio, com dois padrões | Cada módulo termina inteiro antes do próximo; o placar mostra onde parou |
| O placar travar um PR de funcionalidade | A mensagem do teste diz o que fazer. Crescer um arquivo grande exige mudar uma linha do placar no mesmo PR, à vista do revisor |

## 14. Fontes

- Martin Fowler: [Definition of Refactoring](https://martinfowler.com/bliki/DefinitionOfRefactoring.html) e [Strangler Fig](https://martinfowler.com/bliki/StranglerFigApplication.html).
- Google: [Small CLs](https://google.github.io/eng-practices/review/developer/small-cls.html).
- Microsoft, guia de arquitetura .NET:
  - [desenho da persistência](https://learn.microsoft.com/en-us/dotnet/architecture/microservices/microservice-ddd-cqrs-patterns/infrastructure-persistence-layer-design);
  - [persistência com EF Core](https://learn.microsoft.com/en-us/dotnet/architecture/microservices/microservice-ddd-cqrs-patterns/infrastructure-persistence-layer-implementation-entity-framework-core);
  - [leituras](https://learn.microsoft.com/en-us/dotnet/architecture/microservices/microservice-ddd-cqrs-patterns/cqrs-microservice-reads);
  - [CQRS simplificado](https://learn.microsoft.com/en-us/dotnet/architecture/microservices/microservice-ddd-cqrs-patterns/apply-simplified-microservice-cqrs-ddd-patterns).
- Microsoft, EF Core: [filtros globais](https://learn.microsoft.com/en-us/ef/core/querying/filters) e [multiempresa](https://learn.microsoft.com/en-us/ef/core/miscellaneous/multitenancy).
- Microsoft, outros:
  - [Options](https://learn.microsoft.com/aspnet/core/fundamentals/configuration/options);
  - [exceções](https://learn.microsoft.com/en-us/dotnet/standard/exceptions/best-practices-for-exceptions);
  - [IDE0130, namespace igual à pasta](https://learn.microsoft.com/en-us/dotnet/fundamentals/code-analysis/style-rules/ide0130).
- Projetos reais:
  - [kgrzybek/modular-monolith-with-ddd](https://github.com/kgrzybek/modular-monolith-with-ddd);
  - [dotnet/eShop](https://github.com/dotnet/eShop);
  - [Wolfix.Server](https://www.mintlify.com/Dmytro-Butnyk/Wolfix.Server/architecture);
  - [PMart.Modular.Api.Template](https://www.nuget.org/packages/PMart.Modular.Api.Template);
  - [ABP, multiempresa](https://abp.io/docs/latest/framework/architecture/multi-tenancy);
  - [bulletproof-react](https://github.com/alan2207/bulletproof-react).
- Listas de exceção que só diminuem:
  - Shopify Packwerk ([uso](https://github.com/Shopify/packwerk/blob/main/USAGE.md), [retrospectiva](https://shopify.engineering/a-packwerk-retrospective));
  - [Betterer](https://phenomnomnominal.github.io/betterer/docs/introduction).
- Onde mexer primeiro: [CodeScene, hotspots](https://codescene.io/docs/guides/technical/hotspots.html).
- Testes de caracterização: [Feathers](https://en.wikipedia.org/wiki/Characterization_test).
- Um tipo por arquivo: [StyleCop SA1402](https://documentation.help/StyleCop/SA1402.html).
- MediatR comercial: [anúncio de 02/07/2025](https://www.jimmybogard.com/automapper-and-mediatr-commercial-editions-launch-today/).

# ADR 0001 — Padrão de acesso a dados

- **Situação:** aceito em 09/12/2026, na Fase 1 da refatoração. Tenancy foi o módulo piloto; os outros quatro entraram na Fase 3.
- **Roteiro:** `docs/superpowers/specs/2026-12-09-refatoracao-solid-design.md` (seções 4 a 6).

## Contexto

Medido em `origin/dev` `01c45636`:

- 11 arquivos de rota usam o `PlatformDbContext` direto, com 83 usos. Somam 142 das cerca de 340 rotas.
- 37 serviços da `Infrastructure` misturam regra e banco.
- 183 filtros de empresa são escritos à mão, em 43 arquivos.
- 16 cópias do tradutor de erro para HTTP (`ToProblem`), uma em cada arquivo de rota, cada uma com a sua tabela de status.
- 66 prazos fixos fora de configuração.
- 77 nomes de plano escritos à mão.

O fluxo de Treinamentos já segue um caminho limpo: rota → serviço de aplicação → porta → EF. Esta decisão leva esse caminho para o sistema inteiro e o deixa mais fino.

## Decisão

### Caminho de toda requisição

```
Rota ............ SipatOnline.<Módulo>.Endpoints       lê o pedido, chama UM caso de uso, devolve o Result como HTTP
Caso de uso ..... SipatOnline.<Módulo>.Application     valida, aplica a regra do Domain, devolve Result<T>
Regra ........... SipatOnline.<Módulo>.Domain          o conceito e a regra, sem tela, banco nem relógio
Porta ........... interface no Application              I<Agregado>Store (escrita) e I<Assunto>Queries (leitura, DTO)
Implementação ... SipatOnline.<Módulo>.Infrastructure  Ef<Agregado>Store, Ef<Assunto>Queries
Banco ........... PlatformDbContext, em SipatOnline.Infrastructure
```

### Regras

| # | Regra | Quem garante |
| --- | --- | --- |
| P1 | A rota não usa `PlatformDbContext`, entidade nem `IQueryable` | O projeto `<Módulo>.Endpoints` não referencia a `Infrastructure` (o compilador barra). Antes da mudança de projeto, a trava `endpoint-database` |
| P2 | Um caso de uso por classe, `sealed`, com nome de ação e `HandleAsync(pedido, ct)` → `Result<T>` | `IUseCase<TRequest, TResponse>`, teste de forma dos casos de uso, travas `file-lines` e `constructor-dependencies` |
| P3 | Escrita só por `I<Agregado>Store`, até 8 métodos | Trava `interface-methods` |
| P4 | Leitura por `I<Assunto>Queries`, que devolve DTO; entidade não sai da `Infrastructure` | O Application não referencia a `Infrastructure` |
| P5 | A empresa é filtrada por um filtro global; desligá-lo só numa lista fechada de consultas, cada uma com o motivo | Trava `tenant-filters`, `CompanyFilterExceptionsTests` e a sonda entre empresas |
| P6 | Erro de regra é `Result` com um `DomainError` de um catálogo do módulo (`*Errors`, ver "Nomes"), e o `ErrorKind` decide o status HTTP num tradutor só (`ErrorResults`) | Teste de que os erros moram nos catálogos |
| P7 | Valor ajustável fica em `Options` com `ValidateOnStart`; constante de negócio fica num tipo só (`PlatformRoles`, `PlanCatalog`) | Travas `timespans`, `urls` e `plan-names` |
| P8 | Um módulo não usa o interior de outro; quando precisar, usa `<Outro>.Contracts` | `ModuleDependencyTests` |
| P9 | Até 300 linhas, um tipo por arquivo, namespace igual à pasta, até 45 arquivos numa pasta, até 6 dependências no construtor. Um método tem até 60 linhas, 7 parâmetros, 15 decisões e 3 blocos um dentro do outro | Travas `file-lines`, `file-types`, `folder-files` e `constructor-dependencies`, e `MethodShapeTests` |
| P10 | O endereço da API é escrito pela rota. Quando faz parte do que o caso de uso devolve (a capa de um dia, a foto de um prêmio), fica num arquivo só dele, `*Address.cs` ou `*Addresses.cs`, um por assunto, e nunca no meio da regra | `ApiAddressTests` |
| P11 | Cada módulo grava só as próprias tabelas; a linha de outro módulo é lida sem rastreio | `ModuleWriteTests`, com a lista das exceções |
| P12 | A regra que só precisa do Domain mora nele, com os erros dela. O Application fica com o caso de uso, as portas e o que é só da pergunta e da resposta: o que a tela mostra, os textos, as opções e as recusas do caso de uso | `DomainRuleTests`, com a lista das exceções |

### Peças comuns

- **`BuildingBlocks.Domain`:** `Result<T>`, `DomainError(Code, Message, Kind)` e `ErrorKind`. Os tipos são `Validation` (400), `Unauthorized` (401), `Forbidden` (403), `NotFound` (404), `Conflict` (409), `Gone` (410), `TooLarge` (413), `Unprocessable` (422), `TooManyRequests` (429) e `Unavailable` (503). Sem tipo, um erro é `Validation`. Moram aqui também os conceitos que mais de um módulo usa:
  - o vocabulário dos planos em `Plans/` (`CompanyPlan`, `PlanFeature`, `PlanFeatures`, `CompanyCapabilities`, `PlanCatalog`). Sipats, Learning e o host leem o plano; se ele morasse num módulo, os outros dependeriam do interior dele;
  - o alcance de quem age (`CompanyReach`, `CompanyScope`, `PeopleScope`, `CompanyLevel`, `AccountPower`) e as regras de texto e de imagem comuns (`PlaceText`, `Choice`, `PictureType`).
- **`BuildingBlocks.Application`:**
  - `IUseCase<TRequest, TResponse>`;
  - as portas que todos os módulos usam (`ITenantContext`, `ICurrentActor`, `IAuditTrail`, `IApplicationUnitOfWork`, `IPlatformHost`);
  - `IRetention`, o que um módulo apaga depois de um tempo. Cada módulo registra as suas, e um trabalhador só, na `Infrastructure` compartilhada, roda todas uma vez por dia;
  - as portas de leitura do plano e do prazo de uma empresa, `ICompanyPlans` e `ICompanyAccessReader`.
- **`BuildingBlocks.Endpoints`:**
  - `ErrorResults.Problem(DomainError)`: status pelo tipo, `title` com o código, `detail` com a mensagem e a extensão `code`;
  - `ResultHttp.ToHttp`;
  - o `PlanGate`, cujo `RequirePlan` grava o recurso do plano como metadado da rota, para o contrato de rotas mostrá-lo.
- **Registro:** `AddUseCases(assembly)` registra como `Scoped` cada caso de uso do assembly, por ele mesmo e pela interface.
- **Entrada de cada módulo:** `Add<Módulo>Module()` chama um registro por assunto (`AddChat`, `AddSignup`), que mora em `<Assunto>Services.cs`, na pasta do assunto, ou no próprio arquivo do módulo, e registra as portas e as `Options` dele. O Learning tem uma segunda entrada, `AddLearningVideos(configuration)`, porque é a configuração que diz se os vídeos ficam no R2 ou numa pasta. `Map<Módulo>Endpoints()` mapeia as rotas; a do Identity se chama `MapIdentityModuleEndpoints()`.
- **Host:** o `Program.cs` só compõe, em quatro chamadas (log, observabilidade, HTTP e módulos). A ordem dos passos de um pedido, as rotas e os comandos de linha ficam em `Api/Hosting`.
- **`Infrastructure` compartilhada:** só o que é de todos, como o contexto, as entidades, o filtro da empresa, a auditoria, a retenção e as chaves. Ela referencia os `BuildingBlocks`, o `Domain` dos módulos e o `Identity.Contracts`, este só pelo endereço da foto de perfil (`ProfilePictureAddress`), e mais nada. Consulta ou regra de um módulo só mora no módulo.
- **O que o banco tem no começo:** cada módulo oferece os seus `IDatabaseSeed`, que rodam depois das migrations, na ordem do registro. O que só existe em desenvolvimento (amostra, demonstração, vídeos públicos) fica no projeto `SipatOnline.DevelopmentData`, que o host só registra em desenvolvimento.
- **Opção ou constante (P7):** é `Options` o que alguém pode precisar mudar sem código novo, como tempo, limite de uso e endereço. Tamanho de página, de texto ou de lote é constante com nome, no tipo do assunto.

### Contratos entre módulos (P8)

Cumprida em 23/12/2026. Quem tem o dado ou a regra publica o contrato, num projeto `SipatOnline.<Módulo>.Contracts` que no máximo referencia o `BuildingBlocks.Domain`, e o implementa na própria `Infrastructure`. O `ITrainingWindow`, que é só regra, é implementado no `Sipats.Application`. Quem precisa dele mantém a porta que já tinha no Application e a implementa com um adaptador sobre o contrato do outro. Sem nada a traduzir, usa o contrato direto.

| Contrato | Publicado por | Usado por | Para quê |
| --- | --- | --- | --- |
| `ITrainingReach` | Learning | Sipats e Engagement | os treinamentos que a pessoa alcança |
| `ITrainingGroups`, `ITrainingContents` | Learning | Sipats | para quem o treinamento é e o conteúdo que nasce com ele |
| `ITrainingDelivery`, `IPeopleProgress`, `IVideoFileHost` | Learning | Identity | entregar os treinamentos a quem chega ou muda de lugar, o andamento de cada pessoa e de onde vêm os arquivos de vídeo |
| `IVideoCards` | Learning | Engagement | como um vídeo aparece fora do treinamento e quantas pessoas o viram |
| `ITrainingTraces` | Learning | Engagement, que o implementa | apagar, junto com o treinamento, o que se disse e se curtiu nele |
| `ITrainingDrafts`, `ITrainingRecords` | Sipats | Learning | criar, publicar, datar, renomear e apagar o registro do treinamento ([ADR 0002](0002-fronteira-sipats-learning.md)) |
| `ITrainingWindow` | Sipats | Learning | se o treinamento já terminou, e por isso não muda mais, e se ele terminaria depois do último dia da empresa |
| `IPublishedTrainings` | Sipats | Tenancy | os treinamentos no ar das empresas de um parceiro |
| `ICompanySeats` | Tenancy | Identity | se cabe mais gente na empresa, dentro da transação de quem acrescenta |
| `ICompanyLooks`, `IRenewalCounts` | Tenancy | Identity | o logo e a cor que as pessoas veem da empresa, conforme o plano dela, e quantas vezes ela foi reaberta |
| `IPersonWritings` | Engagement | Identity | o que a pessoa escreveu, para a cópia dos dados dela |
| `ICompanyAccounts`, `ISignedInPassword` | Identity | Tenancy | abrir a conta de quem cuida da empresa ou do parceiro e conferir de novo a senha de quem está na tela |
| `ICompanyPeople`, `IAccountContacts` | Identity | Tenancy | quantas pessoas cada empresa tem, quem são elas e quem está por trás de uma conta |
| `IAccountPasswords` | Identity | Tenancy | se uma senha serve e a chave para escolher uma nova, que vai no e-mail |

O que fica fora dos contratos, de propósito:

- **Leitura pelo contexto único.** Um relatório que junta módulos lê as tabelas dos outros pelo `PlatformDbContext`: é o preço de não ter um contexto por módulo (ver as alternativas). Vale só para ler, e sem rastreio. O `ModuleDependencyTests` vê os tipos que cada lado usa, não a consulta: que um relatório precise mesmo ler a tabela do outro (em vez de pedir pelo contrato) é da revisão.
- **Ajuste guardado na linha da empresa.** O certificado, o ranking e a cota de vídeos (Learning) e as chaves do chat, da ajuda e dos comentários (Engagement) são colunas de `Tenants` e `CompanyUnits`. Cada coluna é do módulo que a usa, só ele a grava, e grava só ela, sem carregar a linha inteira.
- **Para quem o treinamento é, na criação.** O Sipats grava o registro do treinamento e o público dele na mesma transação ([ADR 0002](0002-fronteira-sipats-learning.md)). Dali em diante o público é do Learning.
- **A situação do treinamento.** A linha de `SipatEvents` é uma só para os dois módulos e guarda a situação como o agregado do Sipats a define. Por isso o `Learning.Infrastructure` conhece o `SipatEventStatus`. É a única linha de `ModuleDependencyTests.Crossings`.

### Nomes

| Peça | Nome | Exemplo |
| --- | --- | --- |
| Caso de uso | verbo + objeto | `ChangeCompanyPlan`, `GetCompanyBranding` |
| Pedido | `<Caso>Command` (escrita) ou `<Caso>Query` (leitura) | `ChangeCompanyPlanCommand` |
| Porta de escrita | `I<Agregado>Store` | `ICompanySettingsStore` |
| Porta de leitura | `I<Assunto>Queries` | `ICompanyBrandingQueries` |
| Implementação | `Ef<Porta sem o I>` | `EfCompanySettingsStore` |
| Erros | no Application, `<Assunto>Errors`, e `<Módulo>Errors` para o que é de mais de um assunto; no Domain, `<Agregado>Errors` | `AppearanceErrors`, `TenancyErrors`, `TenantErrors` |
| Configuração | `<Assunto>Options`, com a seção escrita no próprio tipo (`SectionName`), dentro de `SipatOnline:`. `Chat`, `Comments`, `Help` e `Retention` ficam fora dela | `SignupOptions`, seção `SipatOnline:Signup` |

## Alternativas descartadas

- **MediatR.** Virou comercial em 02/07/2025. Uma classe de caso de uso resolvida pelo contêiner faz o mesmo sem custo e sem a indireção do envio por mensagem.
- **Repositório genérico (`IRepository<T>`).** Expõe `IQueryable` ou obriga a recriar o LINQ, e esconde quais consultas cada tela faz. O guia da Microsoft recomenda um repositório por agregado.
- **Manter os serviços de hoje e só organizar pastas.** É barato, mas a rota continua podendo abrir o banco, e um teste esquecido deixa passar.
- **Um `DbContext` por módulo.** É a fronteira mais forte, mas divide 64 tabelas e 74 migrations, quebra os relatórios que juntam módulos e exige migration em produção. Fica para depois, só se o caminho escolhido não bastar.

## Consequências

- Mais arquivos e mais projetos: cada ação vira uma classe, e cada módulo ganha `Infrastructure` e `Endpoints`. Em troca, cada arquivo cabe numa leitura e o compilador barra a rota que tentar ver o banco.
- Os erros passam a ter a mesma forma em todas as rotas, com `code` no corpo. Onde a rota não mandava o `code`, ele aparece; o `detail` não muda, e é o que o front mostra.
- Enquanto um módulo não migra, os dois estilos convivem. As travas do placar não deixam o estilo antigo crescer.
- Um caso de uso que não resolve no contêiner quebraria só na primeira chamada; um teste resolve todos na subida.

## Fontes

- Microsoft, guia de arquitetura .NET:
  - [desenho da persistência](https://learn.microsoft.com/en-us/dotnet/architecture/microservices/microservice-ddd-cqrs-patterns/infrastructure-persistence-layer-design);
  - [persistência com EF Core](https://learn.microsoft.com/en-us/dotnet/architecture/microservices/microservice-ddd-cqrs-patterns/infrastructure-persistence-layer-implementation-entity-framework-core);
  - [leituras](https://learn.microsoft.com/en-us/dotnet/architecture/microservices/microservice-ddd-cqrs-patterns/cqrs-microservice-reads);
  - [CQRS simplificado](https://learn.microsoft.com/en-us/dotnet/architecture/microservices/microservice-ddd-cqrs-patterns/apply-simplified-microservice-cqrs-ddd-patterns).
- Microsoft, outros: [Options](https://learn.microsoft.com/aspnet/core/fundamentals/configuration/options), [exceções](https://learn.microsoft.com/en-us/dotnet/standard/exceptions/best-practices-for-exceptions), [filtros globais do EF Core](https://learn.microsoft.com/en-us/ef/core/querying/filters).
- Projetos reais: [modular-monolith-with-ddd](https://github.com/kgrzybek/modular-monolith-with-ddd), [dotnet/eShop](https://github.com/dotnet/eShop), [Wolfix.Server](https://www.mintlify.com/Dmytro-Butnyk/Wolfix.Server/architecture), [PMart.Modular.Api.Template](https://www.nuget.org/packages/PMart.Modular.Api.Template).
- MediatR comercial: [anúncio de 02/07/2025](https://www.jimmybogard.com/automapper-and-mediatr-commercial-editions-launch-today/).

# Mapa de classes do SIPAT Online

Gerado em 2026-12-09 a partir da `origin/dev` (`01c45636`) pelas regras do fim deste arquivo. É a lista de conferência do [roteiro de refatoração](2026-12-09-refatoracao-solid-design.md): cada linha diz onde o tipo está, para onde vai e o que muda nele. O destino é proposta gerada por regra; cada fase confere a sua parte antes de mover, e corrige este mapa quando a regra errar.

As fases terminaram na `dev` em 24/12/2026 (`2bc39efc`). As tabelas ficam como foram geradas, com o destino proposto. Onde a execução decidiu outra coisa, vale a seção "O que a Fase X decidiu diferente da tabela", no fim de cada fase. Nessas seções:

- as das fases 1 a 3b têm os nomes do dia em que cada uma terminou. O que mudou de nome depois está na tabela "Nomes das fases 1 a 3b que mudaram depois", no roteiro;
- as da Fase 3c em diante têm os nomes de 24/12/2026;
- "Fase F1", nas seções das fases 1 a 3b, é o [PR 454](https://github.com/healthfy-app/sipat-online/pull/454), que pôs cada entidade na pasta do módulo que grava a tabela. A F1 da trilha do front é outra, e está no fim deste arquivo.

## Resumo do back-end

| Medida | Quantidade |
| --- | --- |
| Tipos (classes, records, interfaces, enums) | 821 |
| Já no lugar, sem nada a fazer | 40 |
| Vão para arquivo próprio | 549 |
| Mudam de pasta ou de projeto | 624 |
| Rotas que hoje consultam o banco direto | 11 |
| Serviços com regra e banco misturados | 37 |
| Consultas que viram porta de leitura | 4 |
| Classes acima de 300 linhas | 32 |
| Interfaces acima de 8 métodos | 4 |

### Valores fixos no back-end

| O que está escrito à mão | Ocorrências | Arquivos |
| --- | --- | --- |
| Prazos (`TimeSpan.From…(número)`) fora de Options | 66 | 30 |
| URLs fora de Options | 13 | 7 |
| Nomes de plano | 2 | 2 |
| Mensagens em português fora dos dados de demonstração | 737 | 117 |
| Filtros de empresa escritos à mão (`Where(…TenantId/CompanyId…)`) | 183 | 43 |

### Por módulo

| Fase | Módulo | Tipos | Com alguma ação |
| --- | --- | --- | --- |
| 1 | BuildingBlocks | 16 | 7 |
| 1 | Tenancy | 45 | 37 |
| 3a | Sipats | 20 | 13 |
| 3b | Identity | 175 | 169 |
| 3c | Engagement | 129 | 129 |
| 3d | Learning | 397 | 390 |
| 4 | Shared | 39 | 36 |

Dentro de cada módulo a ordem dos PRs é a do roteiro: mover, rotas sem banco, regras para casos de uso, dividir o que é grande, valores fixos.

## Fase 1 — BuildingBlocks

| Tipo | Espécie | Hoje em | Vai para | O que muda |
| --- | --- | --- | --- | --- |
| `PlanGate` | class | `Api/SipatOnline.Api/Endpoints/PlanGate.cs` | `BuildingBlocks/Endpoints/SipatOnline.BuildingBlocks.Endpoints/PlanGate.cs` | muda de pasta ou projeto; mensagens para o catálogo do módulo (2) |
| `AuditRecord` | record | `BuildingBlocks/Application/SipatOnline.BuildingBlocks.Application/AuditRecord.cs` | `BuildingBlocks/Application/SipatOnline.BuildingBlocks.Application/AuditRecord.cs` | fica como está |
| `AccountPower` | enum | `BuildingBlocks/Application/SipatOnline.BuildingBlocks.Application/CompanyReach.cs` | `BuildingBlocks/Application/SipatOnline.BuildingBlocks.Application/AccountPower.cs` | arquivo próprio |
| `CompanyLevel` | enum | `BuildingBlocks/Application/SipatOnline.BuildingBlocks.Application/CompanyReach.cs` | `BuildingBlocks/Application/SipatOnline.BuildingBlocks.Application/CompanyLevel.cs` | arquivo próprio |
| `CompanyReach` | class | `BuildingBlocks/Application/SipatOnline.BuildingBlocks.Application/CompanyReach.cs` | `BuildingBlocks/Application/SipatOnline.BuildingBlocks.Application/CompanyReach.cs` | arquivo fica só com ele |
| `ICompanyReach` | interface | `BuildingBlocks/Application/SipatOnline.BuildingBlocks.Application/CompanyReach.cs` | `BuildingBlocks/Application/SipatOnline.BuildingBlocks.Application/ICompanyReach.cs` | arquivo próprio |
| `IApplicationTransaction` | interface | `BuildingBlocks/Application/SipatOnline.BuildingBlocks.Application/IApplicationUnitOfWork.cs` | `BuildingBlocks/Application/SipatOnline.BuildingBlocks.Application/IApplicationTransaction.cs` | arquivo próprio |
| `IApplicationUnitOfWork` | interface | `BuildingBlocks/Application/SipatOnline.BuildingBlocks.Application/IApplicationUnitOfWork.cs` | `BuildingBlocks/Application/SipatOnline.BuildingBlocks.Application/IApplicationUnitOfWork.cs` | arquivo fica só com ele |
| `IAuditTrail` | interface | `BuildingBlocks/Application/SipatOnline.BuildingBlocks.Application/IAuditTrail.cs` | `BuildingBlocks/Application/SipatOnline.BuildingBlocks.Application/IAuditTrail.cs` | fica como está |
| `ICurrentActor` | interface | `BuildingBlocks/Application/SipatOnline.BuildingBlocks.Application/ICurrentActor.cs` | `BuildingBlocks/Application/SipatOnline.BuildingBlocks.Application/ICurrentActor.cs` | fica como está |
| `ITenantContext` | interface | `BuildingBlocks/Application/SipatOnline.BuildingBlocks.Application/ITenantContext.cs` | `BuildingBlocks/Application/SipatOnline.BuildingBlocks.Application/ITenantContext.cs` | fica como está |
| `PeopleScope` | class | `BuildingBlocks/Application/SipatOnline.BuildingBlocks.Application/PeopleScope.cs` | `BuildingBlocks/Application/SipatOnline.BuildingBlocks.Application/PeopleScope.cs` | fica como está |
| `PlatformRoles` | class | `BuildingBlocks/Application/SipatOnline.BuildingBlocks.Application/PlatformRoles.cs` | `BuildingBlocks/Application/SipatOnline.BuildingBlocks.Application/PlatformRoles.cs` | fica como está |
| `DomainError` | record | `BuildingBlocks/Domain/SipatOnline.BuildingBlocks.Domain/DomainError.cs` | `BuildingBlocks/Domain/SipatOnline.BuildingBlocks.Domain/DomainError.cs` | fica como está |
| `Result` | class | `BuildingBlocks/Domain/SipatOnline.BuildingBlocks.Domain/Result.cs` | `BuildingBlocks/Domain/SipatOnline.BuildingBlocks.Domain/Result.cs` | fica como está |
| `TenantId` | record struct | `BuildingBlocks/Domain/SipatOnline.BuildingBlocks.Domain/TenantId.cs` | `BuildingBlocks/Domain/SipatOnline.BuildingBlocks.Domain/TenantId.cs` | fica como está |

## Fase 1 — Tenancy (módulo piloto do padrão)

| Tipo | Espécie | Hoje em | Vai para | O que muda |
| --- | --- | --- | --- | --- |
| `ChangeAvatar3dRequest` | record | `Api/SipatOnline.Api/Endpoints/PlatformEndpoints.cs` | `Modules/Tenancy/Endpoints/SipatOnline.Tenancy.Endpoints/Platform/ChangeAvatar3dRequest.cs` | arquivo próprio; muda de pasta ou projeto |
| `ChangeCompanyPlanRequest` | record | `Api/SipatOnline.Api/Endpoints/PlatformEndpoints.cs` | `Modules/Tenancy/Endpoints/SipatOnline.Tenancy.Endpoints/Platform/ChangeCompanyPlanRequest.cs` | arquivo próprio; muda de pasta ou projeto |
| `ChangeCompanyStatusRequest` | record | `Api/SipatOnline.Api/Endpoints/PlatformEndpoints.cs` | `Modules/Tenancy/Endpoints/SipatOnline.Tenancy.Endpoints/Platform/ChangeCompanyStatusRequest.cs` | arquivo próprio; muda de pasta ou projeto |
| `ChangeEmployeesStatusRequest` | record | `Api/SipatOnline.Api/Endpoints/PlatformEndpoints.cs` | `Modules/Tenancy/Endpoints/SipatOnline.Tenancy.Endpoints/Platform/ChangeEmployeesStatusRequest.cs` | arquivo próprio; muda de pasta ou projeto |
| `ChangePeopleLimitRequest` | record | `Api/SipatOnline.Api/Endpoints/PlatformEndpoints.cs` | `Modules/Tenancy/Endpoints/SipatOnline.Tenancy.Endpoints/Platform/ChangePeopleLimitRequest.cs` | arquivo próprio; muda de pasta ou projeto |
| `CreatePlatformUserRequest` | record | `Api/SipatOnline.Api/Endpoints/PlatformEndpoints.cs` | `Modules/Tenancy/Endpoints/SipatOnline.Tenancy.Endpoints/Platform/CreatePlatformUserRequest.cs` | arquivo próprio; muda de pasta ou projeto |
| `PlatformEndpoints` | class | `Api/SipatOnline.Api/Endpoints/PlatformEndpoints.cs` | `Modules/Tenancy/Endpoints/SipatOnline.Tenancy.Endpoints/Platform/PlatformEndpoints.cs` | arquivo fica só com ele; muda de pasta ou projeto; dividir (339 linhas); mensagens para o catálogo do módulo (5) |
| `TenantAppearanceEndpoints` | class | `Api/SipatOnline.Api/Endpoints/TenantAppearanceEndpoints.cs` | `Modules/Tenancy/Endpoints/SipatOnline.Tenancy.Endpoints/TenantAppearance/TenantAppearanceEndpoints.cs` | arquivo fica só com ele; muda de pasta ou projeto; rota sem banco: chama caso de uso; mensagens para o catálogo do módulo (8) |
| `TenantAppearanceRequest` | record | `Api/SipatOnline.Api/Endpoints/TenantAppearanceEndpoints.cs` | `Modules/Tenancy/Endpoints/SipatOnline.Tenancy.Endpoints/TenantAppearance/TenantAppearanceRequest.cs` | arquivo próprio; muda de pasta ou projeto |
| `TenantEndpoints` | class | `Api/SipatOnline.Api/Endpoints/TenantEndpoints.cs` | `Modules/Tenancy/Endpoints/SipatOnline.Tenancy.Endpoints/Tenant/TenantEndpoints.cs` | muda de pasta ou projeto; rota sem banco: chama caso de uso; mensagens para o catálogo do módulo (1) |
| `CompanyCapabilities` | record | `Infrastructure/SipatOnline.Infrastructure/Tenancy/CompanyPlan.cs` | `Modules/Tenancy/Infrastructure/SipatOnline.Tenancy.Infrastructure/CompanyCapabilities.cs` | arquivo próprio; muda de pasta ou projeto |
| `CompanyPlan` | enum | `Infrastructure/SipatOnline.Infrastructure/Tenancy/CompanyPlan.cs` | `Modules/Tenancy/Infrastructure/SipatOnline.Tenancy.Infrastructure/CompanyPlan.cs` | arquivo fica só com ele; muda de pasta ou projeto; mensagens para o catálogo do módulo (4) |
| `CompanyPlans` | class | `Infrastructure/SipatOnline.Infrastructure/Tenancy/CompanyPlan.cs` | `Modules/Tenancy/Infrastructure/SipatOnline.Tenancy.Infrastructure/CompanyPlans.cs` | arquivo próprio; muda de pasta ou projeto |
| `CompanyVideoQuota` | class | `Infrastructure/SipatOnline.Infrastructure/Tenancy/CompanyPlan.cs` | `Modules/Tenancy/Infrastructure/SipatOnline.Tenancy.Infrastructure/CompanyVideoQuota.cs` | arquivo próprio; muda de pasta ou projeto |
| `PlanFeature` | enum | `Infrastructure/SipatOnline.Infrastructure/Tenancy/CompanyPlan.cs` | `Modules/Tenancy/Infrastructure/SipatOnline.Tenancy.Infrastructure/PlanFeature.cs` | arquivo próprio; muda de pasta ou projeto |
| `PlanFeatures` | class | `Infrastructure/SipatOnline.Infrastructure/Tenancy/CompanyPlan.cs` | `Modules/Tenancy/Infrastructure/SipatOnline.Tenancy.Infrastructure/PlanFeatures.cs` | arquivo próprio; muda de pasta ou projeto |
| `CompanySubjectEntity` | class | `Infrastructure/SipatOnline.Infrastructure/Tenancy/CompanySubjectEntity.cs` | `Infrastructure/SipatOnline.Infrastructure/Persistence/Tenancy/CompanySubjectEntity.cs` | arquivo fica só com ele; muda de pasta ou projeto |
| `CompanySubjectEntityConfiguration` | class | `Infrastructure/SipatOnline.Infrastructure/Tenancy/CompanySubjectEntity.cs` | `Infrastructure/SipatOnline.Infrastructure/Persistence/Tenancy/CompanySubjectEntityConfiguration.cs` | arquivo próprio; muda de pasta ou projeto |
| `CompanyVideoEntity` | class | `Infrastructure/SipatOnline.Infrastructure/Tenancy/CompanyVideoEntity.cs` | `Infrastructure/SipatOnline.Infrastructure/Persistence/Tenancy/CompanyVideoEntity.cs` | arquivo fica só com ele; muda de pasta ou projeto |
| `CompanyVideoEntityConfiguration` | class | `Infrastructure/SipatOnline.Infrastructure/Tenancy/CompanyVideoEntity.cs` | `Infrastructure/SipatOnline.Infrastructure/Persistence/Tenancy/CompanyVideoEntityConfiguration.cs` | arquivo próprio; muda de pasta ou projeto |
| `EfTenantStore` | class | `Infrastructure/SipatOnline.Infrastructure/Tenancy/EfTenantStore.cs` | `Modules/Tenancy/Infrastructure/SipatOnline.Tenancy.Infrastructure/Persistence/EfTenantStore.cs` | muda de pasta ou projeto; mensagens para o catálogo do módulo (1) |
| `PeopleLimit` | class | `Infrastructure/SipatOnline.Infrastructure/Tenancy/PeopleLimit.cs` | `Modules/Tenancy/Application/SipatOnline.Tenancy.Application/PeopleLimit.cs` | muda de pasta ou projeto; regra vai para casos de uso; banco atrás de porta Store/Queries; mensagens para o catálogo do módulo (3) |
| `PlanSubjectExclusionEntity` | class | `Infrastructure/SipatOnline.Infrastructure/Tenancy/PlanSubjectExclusionEntity.cs` | `Infrastructure/SipatOnline.Infrastructure/Persistence/Tenancy/PlanSubjectExclusionEntity.cs` | arquivo fica só com ele; muda de pasta ou projeto |
| `PlanSubjectExclusionEntityConfiguration` | class | `Infrastructure/SipatOnline.Infrastructure/Tenancy/PlanSubjectExclusionEntity.cs` | `Infrastructure/SipatOnline.Infrastructure/Persistence/Tenancy/PlanSubjectExclusionEntityConfiguration.cs` | arquivo próprio; muda de pasta ou projeto |
| `PngLogoValidator` | class | `Infrastructure/SipatOnline.Infrastructure/Tenancy/PngLogoValidator.cs` | `Modules/Tenancy/Infrastructure/SipatOnline.Tenancy.Infrastructure/Adapters/PngLogoValidator.cs` | muda de pasta ou projeto |
| `PortalBannerValidator` | class | `Infrastructure/SipatOnline.Infrastructure/Tenancy/PortalBannerValidator.cs` | `Modules/Tenancy/Infrastructure/SipatOnline.Tenancy.Infrastructure/Adapters/PortalBannerValidator.cs` | arquivo fica só com ele; muda de pasta ou projeto |
| `TenantBannerReference` | class | `Infrastructure/SipatOnline.Infrastructure/Tenancy/PortalBannerValidator.cs` | `Modules/Tenancy/Infrastructure/SipatOnline.Tenancy.Infrastructure/Adapters/TenantBannerReference.cs` | arquivo próprio; muda de pasta ou projeto |
| `TenantEntity` | class | `Infrastructure/SipatOnline.Infrastructure/Tenancy/TenantEntity.cs` | `Infrastructure/SipatOnline.Infrastructure/Persistence/Tenancy/TenantEntity.cs` | muda de pasta ou projeto |
| `TenantEntityConfiguration` | class | `Infrastructure/SipatOnline.Infrastructure/Tenancy/TenantEntityConfiguration.cs` | `Infrastructure/SipatOnline.Infrastructure/Persistence/Tenancy/TenantEntityConfiguration.cs` | muda de pasta ou projeto |
| `TenantHostCache` | class | `Infrastructure/SipatOnline.Infrastructure/Tenancy/TenantHostCache.cs` | `Modules/Tenancy/Infrastructure/SipatOnline.Tenancy.Infrastructure/TenantHostCache.cs` | muda de pasta ou projeto; prazos fixos para Options (1) |
| `TenantPlanService` | class | `Infrastructure/SipatOnline.Infrastructure/Tenancy/TenantPlanService.cs` | `Modules/Tenancy/Application/SipatOnline.Tenancy.Application/TenantPlanService.cs` | muda de pasta ou projeto; regra vai para casos de uso; banco atrás de porta Store/Queries; mensagens para o catálogo do módulo (13); filtro de empresa à mão sai com o filtro global (1) |
| `ITenantStore` | interface | `Modules/Tenancy/Application/SipatOnline.Tenancy.Application/Branding/ITenantStore.cs` | `Modules/Tenancy/Application/SipatOnline.Tenancy.Application/Branding/ITenantStore.cs` | fica como está |
| `TenantBrandingResponse` | record | `Modules/Tenancy/Application/SipatOnline.Tenancy.Application/Branding/TenantBrandingResponse.cs` | `Modules/Tenancy/Application/SipatOnline.Tenancy.Application/Branding/TenantBrandingResponse.cs` | fica como está |
| `TenantBrandingService` | class | `Modules/Tenancy/Application/SipatOnline.Tenancy.Application/Branding/TenantBrandingService.cs` | `Modules/Tenancy/Application/SipatOnline.Tenancy.Application/Branding/TenantBrandingService.cs` | mensagens para o catálogo do módulo (5) |
| `UpdateTenantBrandingRequest` | record | `Modules/Tenancy/Application/SipatOnline.Tenancy.Application/Branding/UpdateTenantBrandingRequest.cs` | `Modules/Tenancy/Application/SipatOnline.Tenancy.Application/Branding/UpdateTenantBrandingRequest.cs` | fica como está |
| `UpdateTenantBrandingRequestValidator` | class | `Modules/Tenancy/Application/SipatOnline.Tenancy.Application/Branding/UpdateTenantBrandingRequestValidator.cs` | `Modules/Tenancy/Application/SipatOnline.Tenancy.Application/Branding/UpdateTenantBrandingRequestValidator.cs` | fica como está |
| `CreateTenantRequest` | record | `Modules/Tenancy/Application/SipatOnline.Tenancy.Application/Provisioning/CreateTenantRequest.cs` | `Modules/Tenancy/Application/SipatOnline.Tenancy.Application/Provisioning/CreateTenantRequest.cs` | fica como está |
| `IInitialClientAdminProvisioner` | interface | `Modules/Tenancy/Application/SipatOnline.Tenancy.Application/Provisioning/IInitialClientAdminProvisioner.cs` | `Modules/Tenancy/Application/SipatOnline.Tenancy.Application/Provisioning/IInitialClientAdminProvisioner.cs` | fica como está |
| `TenantProvisioningService` | class | `Modules/Tenancy/Application/SipatOnline.Tenancy.Application/Provisioning/TenantProvisioningService.cs` | `Modules/Tenancy/Application/SipatOnline.Tenancy.Application/Provisioning/TenantProvisioningService.cs` | mensagens para o catálogo do módulo (3) |
| `TenantSummary` | record | `Modules/Tenancy/Application/SipatOnline.Tenancy.Application/Provisioning/TenantSummary.cs` | `Modules/Tenancy/Application/SipatOnline.Tenancy.Application/Provisioning/TenantSummary.cs` | fica como está |
| `BrandColor` | record | `Modules/Tenancy/Domain/SipatOnline.Tenancy.Domain/Tenants/BrandColor.cs` | `Modules/Tenancy/Domain/SipatOnline.Tenancy.Domain/Tenants/BrandColor.cs` | fica como está |
| `Tenant` | class | `Modules/Tenancy/Domain/SipatOnline.Tenancy.Domain/Tenants/Tenant.cs` | `Modules/Tenancy/Domain/SipatOnline.Tenancy.Domain/Tenants/Tenant.cs` | mensagens para o catálogo do módulo (5) |
| `TenantBranding` | record | `Modules/Tenancy/Domain/SipatOnline.Tenancy.Domain/Tenants/TenantBranding.cs` | `Modules/Tenancy/Domain/SipatOnline.Tenancy.Domain/Tenants/TenantBranding.cs` | mensagens para o catálogo do módulo (2) |
| `TenantKey` | record | `Modules/Tenancy/Domain/SipatOnline.Tenancy.Domain/Tenants/TenantKey.cs` | `Modules/Tenancy/Domain/SipatOnline.Tenancy.Domain/Tenants/TenantKey.cs` | mensagens para o catálogo do módulo (3) |
| `TenantName` | record | `Modules/Tenancy/Domain/SipatOnline.Tenancy.Domain/Tenants/TenantName.cs` | `Modules/Tenancy/Domain/SipatOnline.Tenancy.Domain/Tenants/TenantName.cs` | mensagens para o catálogo do módulo (2) |


### O que a Fase 1 decidiu diferente da tabela

A tabela acima é o plano. Onde a execução mudou o destino, vale o que está aqui (motivos no PR da Fase 1).

| Tipo | Ficou em | Por quê |
| --- | --- | --- |
| `CompanyPlan`, `PlanFeature`, `PlanFeatures`, `CompanyCapabilities`, `CompanyVideoQuota` | `BuildingBlocks/Application/SipatOnline.BuildingBlocks.Application/Plans/` | o vocabulário do plano é de todos os módulos; a leitura do plano é a porta `ICompanyPlans` (`EfCompanyPlans` em Tenancy) |
| `PlatformEndpoints` | só as rotas de empresa saíram, para `Tenancy.Endpoints/Platform/PlatformCompanyEndpoints.cs`; login do operador, funcionários, painel e usuários ficam no Api | são do Identity e saem na Fase 3b, com `CreatePlatformUserRequest` e `ChangeEmployeesStatusRequest` |
| `TenantEndpoints` | `Tenancy.Endpoints/Branding/TenantBrandingEndpoints.cs` (GET e PUT da identidade) e `Api/Endpoints/TenantImageEndpoints.cs` (logo e banner) | a imagem sai pelo `LightPicture`, que é do Api |
| `TenantAppearanceEndpoints`, `TenantAppearanceRequest` | `Tenancy.Endpoints/Appearance/` | pasta `Appearance`, a mesma do caso de uso |
| `PortalBannerValidator`, `TenantBannerReference` | `Tenancy.Application/Appearance/` | são puros; não precisam de adaptador |
| `PngLogoValidator` | ficou em `Infrastructure/Tenancy/` até a Fase F1, que o pôs em `Infrastructure/Pictures/`; `Tenancy.Infrastructure/Adapters/PngLogo.cs` implementa `ILogoValidator` com ele | o avatar do Engagement usa o mesmo validador |
| `PeopleLimit` | fica em `Infrastructure/Tenancy/`; a regra pura (limite, código, mensagem) foi para `Tenancy.Application/Companies/CompanyPeopleLimit.cs` | trava a linha da empresa na transação de quem adiciona pessoas (Identity) |
| `TenantPlanService` | os quatro `Set*` viraram `ChangeCompanyPlan`, `ChangeCompanyPeopleLimit`, `ChangeCompanyAvatar3d` e `ChangeCompanyStatus` (porta `ICompanySettingsStore`); assuntos e catálogo por plano ficam no serviço | o resto é do catálogo e sai na Fase 3d |
| `TenantBrandingService` | `Tenancy.Application/Branding/GetCompanyBranding.cs` e `UpdateCompanyBranding.cs` (porta `ICompanyBrandingQueries`) | um caso de uso por ação |
| `TenantProvisioningService` | `Tenancy.Application/Companies/ListCompanies.cs`, `ProvisionCompany.cs` (com `ProvisionCompanyCommand`) e `CreateCompany.cs` | a criação chama o provisionamento, o plano e o limite como casos de uso |
| novos | `Tenancy.Application/TenancyErrors.cs`, `Tenancy.Application/Appearance/AppearanceErrors.cs`, `Tenancy.Domain/Tenants/TenantErrors.cs`, `Tenancy.Infrastructure/TenancyOptions.cs`, `BuildingBlocks.Application/IPlatformHost.cs` com `Tenancy.Infrastructure/Adapters/PlatformHost.cs` | catálogos de erro, prazo do cache em `Options` e o endereço da operação atrás de porta |
| Fase 2 | `Infrastructure/CompanyFilter.cs` (filtro global por empresa e `AcrossCompanies()`) | a regra P5 vale para todo o `PlatformDbContext`; saiu da raiz na Fase F1 e mora em `Infrastructure/Persistence/`, junto do `PlatformDbContext` |


## Fase 3a — Sipats

| Tipo | Espécie | Hoje em | Vai para | O que muda |
| --- | --- | --- | --- | --- |
| `SipatEventEndpoints` | class | `Api/SipatOnline.Api/Endpoints/SipatEventEndpoints.cs` | `Modules/Sipats/Endpoints/SipatOnline.Sipats.Endpoints/SipatEvent/SipatEventEndpoints.cs` | arquivo fica só com ele; muda de pasta ou projeto |
| `SipatEventListResponse` | record | `Api/SipatOnline.Api/Endpoints/SipatEventEndpoints.cs` | `Modules/Sipats/Endpoints/SipatOnline.Sipats.Endpoints/SipatEvent/SipatEventListResponse.cs` | arquivo próprio; muda de pasta ou projeto |
| `SipatEventResponse` | record | `Api/SipatOnline.Api/Endpoints/SipatEventEndpoints.cs` | `Modules/Sipats/Endpoints/SipatOnline.Sipats.Endpoints/SipatEvent/SipatEventResponse.cs` | arquivo próprio; muda de pasta ou projeto |
| `EfSipatEventStore` | class | `Infrastructure/SipatOnline.Infrastructure/Sipats/EfSipatEventStore.cs` | `Modules/Sipats/Infrastructure/SipatOnline.Sipats.Infrastructure/Persistence/EfSipatEventStore.cs` | muda de pasta ou projeto; mensagens para o catálogo do módulo (2); filtro de empresa à mão sai com o filtro global (1) |
| `SipatEventTargetEntity` | class | `Infrastructure/SipatOnline.Infrastructure/Sipats/SipatEventAudienceEntities.cs` | `Infrastructure/SipatOnline.Infrastructure/Persistence/Sipats/SipatEventTargetEntity.cs` | arquivo fica só com ele; arquivo com o nome da classe; muda de pasta ou projeto |
| `SipatEventTargetEntityConfiguration` | class | `Infrastructure/SipatOnline.Infrastructure/Sipats/SipatEventAudienceEntities.cs` | `Infrastructure/SipatOnline.Infrastructure/Persistence/Sipats/SipatEventTargetEntityConfiguration.cs` | arquivo próprio; muda de pasta ou projeto |
| `SipatEventEntity` | class | `Infrastructure/SipatOnline.Infrastructure/Sipats/SipatEventEntity.cs` | `Infrastructure/SipatOnline.Infrastructure/Persistence/Sipats/SipatEventEntity.cs` | muda de pasta ou projeto |
| `SipatEventEntityConfiguration` | class | `Infrastructure/SipatOnline.Infrastructure/Sipats/SipatEventEntityConfiguration.cs` | `Infrastructure/SipatOnline.Infrastructure/Persistence/Sipats/SipatEventEntityConfiguration.cs` | muda de pasta ou projeto |
| `ISipatEventStore` | interface | `Modules/Sipats/Application/SipatOnline.Sipats.Application/Sipats/ISipatEventStore.cs` | `Modules/Sipats/Application/SipatOnline.Sipats.Application/Sipats/ISipatEventStore.cs` | fica como está |
| `ListSipatEventsRequest` | record | `Modules/Sipats/Application/SipatOnline.Sipats.Application/Sipats/ListSipatEventsRequest.cs` | `Modules/Sipats/Application/SipatOnline.Sipats.Application/Sipats/ListSipatEventsRequest.cs` | fica como está |
| `ListSipatEventsRequestValidator` | class | `Modules/Sipats/Application/SipatOnline.Sipats.Application/Sipats/ListSipatEventsRequestValidator.cs` | `Modules/Sipats/Application/SipatOnline.Sipats.Application/Sipats/ListSipatEventsRequestValidator.cs` | fica como está |
| `SipatEventApplicationService` | class | `Modules/Sipats/Application/SipatOnline.Sipats.Application/Sipats/SipatEventApplicationService.cs` | `Modules/Sipats/Application/SipatOnline.Sipats.Application/Sipats/SipatEventApplicationService.cs` | mensagens para o catálogo do módulo (4) |
| `SipatEventAudience` | record | `Modules/Sipats/Application/SipatOnline.Sipats.Application/Sipats/SipatEventAudience.cs` | `Modules/Sipats/Application/SipatOnline.Sipats.Application/Sipats/SipatEventAudience.cs` | arquivo fica só com ele |
| `SipatEventTarget` | record | `Modules/Sipats/Application/SipatOnline.Sipats.Application/Sipats/SipatEventAudience.cs` | `Modules/Sipats/Application/SipatOnline.Sipats.Application/Sipats/SipatEventTarget.cs` | arquivo próprio |
| `SipatEventDataRequest` | record | `Modules/Sipats/Application/SipatOnline.Sipats.Application/Sipats/SipatEventDataRequest.cs` | `Modules/Sipats/Application/SipatOnline.Sipats.Application/Sipats/SipatEventDataRequest.cs` | fica como está |
| `SipatEventDataRequestValidator` | class | `Modules/Sipats/Application/SipatOnline.Sipats.Application/Sipats/SipatEventDataRequestValidator.cs` | `Modules/Sipats/Application/SipatOnline.Sipats.Application/Sipats/SipatEventDataRequestValidator.cs` | fica como está |
| `SipatEventPage` | record | `Modules/Sipats/Application/SipatOnline.Sipats.Application/Sipats/SipatEventPage.cs` | `Modules/Sipats/Application/SipatOnline.Sipats.Application/Sipats/SipatEventPage.cs` | fica como está |
| `SipatEvent` | class | `Modules/Sipats/Domain/SipatOnline.Sipats.Domain/Sipats/SipatEvent.cs` | `Modules/Sipats/Domain/SipatOnline.Sipats.Domain/Sipats/SipatEvent.cs` | mensagens para o catálogo do módulo (12) |
| `SipatEventStatus` | enum | `Modules/Sipats/Domain/SipatOnline.Sipats.Domain/Sipats/SipatEventStatus.cs` | `Modules/Sipats/Domain/SipatOnline.Sipats.Domain/Sipats/SipatEventStatus.cs` | fica como está |
| `SipatEventTitle` | record | `Modules/Sipats/Domain/SipatOnline.Sipats.Domain/Sipats/SipatEventTitle.cs` | `Modules/Sipats/Domain/SipatOnline.Sipats.Domain/Sipats/SipatEventTitle.cs` | mensagens para o catálogo do módulo (2) |

### O que a Fase 3a decidiu diferente da tabela

Onde a execução mudou o destino, vale o que está aqui. A fronteira com o Learning está no [ADR 0002](../../adr/0002-fronteira-sipats-learning.md).

| Tipo | Ficou em | Por quê |
| --- | --- | --- |
| `SipatEventApplicationService` | virou sete casos de uso em `Sipats.Application/Sipats/`: `ListSipatEvents`, `GetSipatEvent`, `CreateSipatEvent`, `UpdateSipatEvent`, `PublishSipatEvent` (saiu em 24/12/2026 com a rota, que nenhuma tela usava: quem publica é o Learning, por `ITrainingRecords`), `CancelSipatEvent` e `ReactivateSipatEvent`. O que todos fazem igual ficou em `SipatEventAccess` (quem pode, em que empresa), `SipatEventJournal` (salvar com a auditoria) e `ManagedSipatEvents` (achar um e mudá-lo) | a tabela dizia "fica", mas P2 (um caso de uso por classe) e P9 (eram 9 dependências) pedem a divisão |
| `SipatEventEndpoints`, `SipatEventResponse`, `SipatEventListResponse` | `Sipats.Endpoints/SipatEvents/` | a pasta `SipatEvent` daria um namespace com o nome do tipo de domínio `SipatEvent` |
| `SipatEventEntity`, `SipatEventEntityConfiguration`, `SipatEventTargetEntity`, `SipatEventTargetEntityConfiguration` | um tipo por arquivo; na Fase F1, `SipatEventEntity` foi para `Infrastructure/Persistence/Sipats/` e `SipatEventTargetEntity` para `Infrastructure/Persistence/Learning/Audiences/` | o público é do Learning (ADR 0002); o snapshot das migrações nomeia as entidades pelo namespace e mudou junto |
| `EfSipatEventStore` | `Sipats.Infrastructure/Persistence/`, como na tabela; usa `TrainingReach` e `TrainingAudienceService` do Learning até a Fase 3d | ADR 0002 |
| `ISipatEventStore` | `FindAsync` e `ListAsync` sem o parâmetro da empresa: o filtro global (P5) usa a empresa da requisição | os casos de uso conferem a empresa antes de ler (`SipatEventAccess.Company`) |
| novos | `Sipats.Domain/Sipats/SipatEventErrors.cs`, `Sipats.Application/SipatsErrors.cs`, `Sipats.Infrastructure/SipatsModule.cs`, `Sipats.Endpoints/SipatsEndpoints.cs` | catálogos de erro (P6) e o módulo entra no host com uma chamada |

## Fase 3b — Identity (com Cadastro e Perfil)

| Tipo | Espécie | Hoje em | Vai para | O que muda |
| --- | --- | --- | --- | --- |
| `AddRegistryItemsRequest` | record | `Api/SipatOnline.Api/Endpoints/CompanyRegistryEndpoints.cs` | `Modules/Identity/Endpoints/SipatOnline.Identity.Endpoints/CompanyRegistry/AddRegistryItemsRequest.cs` | arquivo próprio; muda de pasta ou projeto |
| `CompanyRegistryEndpoints` | class | `Api/SipatOnline.Api/Endpoints/CompanyRegistryEndpoints.cs` | `Modules/Identity/Endpoints/SipatOnline.Identity.Endpoints/CompanyRegistry/CompanyRegistryEndpoints.cs` | arquivo fica só com ele; muda de pasta ou projeto |
| `UpdateRegistryItemRequest` | record | `Api/SipatOnline.Api/Endpoints/CompanyRegistryEndpoints.cs` | `Modules/Identity/Endpoints/SipatOnline.Identity.Endpoints/CompanyRegistry/UpdateRegistryItemRequest.cs` | arquivo próprio; muda de pasta ou projeto |
| `AntiforgeryTokenResponse` | record | `Api/SipatOnline.Api/Endpoints/IdentityEndpoints.cs` | `Modules/Identity/Endpoints/SipatOnline.Identity.Endpoints/Identity/AntiforgeryTokenResponse.cs` | arquivo próprio; muda de pasta ou projeto |
| `ChangeUserStatusRequest` | record | `Api/SipatOnline.Api/Endpoints/IdentityEndpoints.cs` | `Modules/Identity/Endpoints/SipatOnline.Identity.Endpoints/Identity/ChangeUserStatusRequest.cs` | arquivo próprio; muda de pasta ou projeto |
| `IdentityEndpoints` | class | `Api/SipatOnline.Api/Endpoints/IdentityEndpoints.cs` | `Modules/Identity/Endpoints/SipatOnline.Identity.Endpoints/Identity/IdentityEndpoints.cs` | arquivo fica só com ele; muda de pasta ou projeto; mensagens para o catálogo do módulo (4) |
| `IdentitySessionResponse` | record | `Api/SipatOnline.Api/Endpoints/IdentityEndpoints.cs` | `Modules/Identity/Endpoints/SipatOnline.Identity.Endpoints/Identity/IdentitySessionResponse.cs` | arquivo próprio; muda de pasta ou projeto |
| `LoginRequest` | record | `Api/SipatOnline.Api/Endpoints/IdentityEndpoints.cs` | `Modules/Identity/Endpoints/SipatOnline.Identity.Endpoints/Identity/LoginRequest.cs` | arquivo próprio; muda de pasta ou projeto |
| `SessionCan` | record | `Api/SipatOnline.Api/Endpoints/IdentityEndpoints.cs` | `Modules/Identity/Endpoints/SipatOnline.Identity.Endpoints/Identity/SessionCan.cs` | arquivo próprio; muda de pasta ou projeto |
| `UserResponse` | record | `Api/SipatOnline.Api/Endpoints/IdentityEndpoints.cs` | `Modules/Identity/Endpoints/SipatOnline.Identity.Endpoints/Identity/UserResponse.cs` | arquivo próprio; muda de pasta ou projeto |
| `ProfileAvatarRequest` | record | `Api/SipatOnline.Api/Endpoints/ProfileEndpoints.cs` | `Modules/Identity/Endpoints/SipatOnline.Identity.Endpoints/Profile/ProfileAvatarRequest.cs` | arquivo próprio; muda de pasta ou projeto |
| `ProfileEndpoints` | class | `Api/SipatOnline.Api/Endpoints/ProfileEndpoints.cs` | `Modules/Identity/Endpoints/SipatOnline.Identity.Endpoints/Profile/ProfileEndpoints.cs` | arquivo fica só com ele; muda de pasta ou projeto |
| `ProfilePictureRequest` | record | `Api/SipatOnline.Api/Endpoints/ProfileEndpoints.cs` | `Modules/Identity/Endpoints/SipatOnline.Identity.Endpoints/Profile/ProfilePictureRequest.cs` | arquivo próprio; muda de pasta ou projeto |
| `SignupEndpoints` | class | `Api/SipatOnline.Api/Endpoints/SignupEndpoints.cs` | `Modules/Identity/Endpoints/SipatOnline.Identity.Endpoints/Signup/SignupEndpoints.cs` | arquivo fica só com ele; muda de pasta ou projeto; prazos fixos para Options (1); mensagens para o catálogo do módulo (1) |
| `SignupOpenRequest` | record | `Api/SipatOnline.Api/Endpoints/SignupEndpoints.cs` | `Modules/Identity/Endpoints/SipatOnline.Identity.Endpoints/Signup/SignupOpenRequest.cs` | arquivo próprio; muda de pasta ou projeto |
| `SignupStatusRequest` | record | `Api/SipatOnline.Api/Endpoints/SignupEndpoints.cs` | `Modules/Identity/Endpoints/SipatOnline.Identity.Endpoints/Signup/SignupStatusRequest.cs` | arquivo próprio; muda de pasta ou projeto |
| `ChangeDisplayNameRequest` | record | `Api/SipatOnline.Api/Endpoints/UserManagementEndpoints.cs` | `Modules/Identity/Endpoints/SipatOnline.Identity.Endpoints/UserManagement/ChangeDisplayNameRequest.cs` | arquivo próprio; muda de pasta ou projeto |
| `ChangeLoginRequest` | record | `Api/SipatOnline.Api/Endpoints/UserManagementEndpoints.cs` | `Modules/Identity/Endpoints/SipatOnline.Identity.Endpoints/UserManagement/ChangeLoginRequest.cs` | arquivo próprio; muda de pasta ou projeto |
| `DeleteUsersRequest` | record | `Api/SipatOnline.Api/Endpoints/UserManagementEndpoints.cs` | `Modules/Identity/Endpoints/SipatOnline.Identity.Endpoints/UserManagement/DeleteUsersRequest.cs` | arquivo próprio; muda de pasta ou projeto |
| `ResetPasswordRequest` | record | `Api/SipatOnline.Api/Endpoints/UserManagementEndpoints.cs` | `Modules/Identity/Endpoints/SipatOnline.Identity.Endpoints/UserManagement/ResetPasswordRequest.cs` | arquivo próprio; muda de pasta ou projeto |
| `SetCoordinationRequest` | record | `Api/SipatOnline.Api/Endpoints/UserManagementEndpoints.cs` | `Modules/Identity/Endpoints/SipatOnline.Identity.Endpoints/UserManagement/SetCoordinationRequest.cs` | arquivo próprio; muda de pasta ou projeto |
| `UserListResponse` | record | `Api/SipatOnline.Api/Endpoints/UserManagementEndpoints.cs` | `Modules/Identity/Endpoints/SipatOnline.Identity.Endpoints/UserManagement/UserListResponse.cs` | arquivo próprio; muda de pasta ou projeto |
| `UserManagementEndpoints` | class | `Api/SipatOnline.Api/Endpoints/UserManagementEndpoints.cs` | `Modules/Identity/Endpoints/SipatOnline.Identity.Endpoints/UserManagement/UserManagementEndpoints.cs` | arquivo fica só com ele; muda de pasta ou projeto; dividir (325 linhas) |
| `AspNetUserSignInService` | class | `Infrastructure/SipatOnline.Infrastructure/Identity/AspNetUserSignInService.cs` | `Modules/Identity/Infrastructure/SipatOnline.Identity.Infrastructure/Adapters/AspNetUserSignInService.cs` | muda de pasta ou projeto |
| `BootstrapAdminOptions` | class | `Infrastructure/SipatOnline.Infrastructure/Identity/BootstrapAdminOptions.cs` | `Modules/Identity/Infrastructure/SipatOnline.Identity.Infrastructure/Options/BootstrapAdminOptions.cs` | muda de pasta ou projeto |
| `CompanyAccountService` | class | `Infrastructure/SipatOnline.Infrastructure/Identity/CompanyAccountService.cs` | `Modules/Identity/Application/SipatOnline.Identity.Application/CompanyAccountService.cs` | arquivo fica só com ele; muda de pasta ou projeto; regra vai para casos de uso; banco atrás de porta Store/Queries; mensagens para o catálogo do módulo (10); filtro de empresa à mão sai com o filtro global (2) |
| `DeletedAccounts` | record | `Infrastructure/SipatOnline.Infrastructure/Identity/CompanyAccountService.cs` | `Modules/Identity/Infrastructure/SipatOnline.Identity.Infrastructure/DeletedAccounts.cs` | arquivo próprio; muda de pasta ou projeto |
| `KeptAccount` | record | `Infrastructure/SipatOnline.Infrastructure/Identity/CompanyAccountService.cs` | `Modules/Identity/Infrastructure/SipatOnline.Identity.Infrastructure/KeptAccount.cs` | arquivo próprio; muda de pasta ou projeto |
| `CompanyLevels` | class | `Infrastructure/SipatOnline.Infrastructure/Identity/CompanyLevels.cs` | `Modules/Identity/Infrastructure/SipatOnline.Identity.Infrastructure/Queries/CompanyLevels.cs` | muda de pasta ou projeto; vira porta de leitura (Queries) com implementação EF; filtro de empresa à mão sai com o filtro global (5) |
| `CompanyManager` | record | `Infrastructure/SipatOnline.Infrastructure/Identity/CompanyPeople.cs` | `Modules/Identity/Infrastructure/SipatOnline.Identity.Infrastructure/CompanyManager.cs` | arquivo próprio; muda de pasta ou projeto |
| `CompanyPeople` | class | `Infrastructure/SipatOnline.Infrastructure/Identity/CompanyPeople.cs` | `Modules/Identity/Infrastructure/SipatOnline.Identity.Infrastructure/Queries/CompanyPeople.cs` | arquivo fica só com ele; muda de pasta ou projeto; vira porta de leitura (Queries) com implementação EF; mensagens para o catálogo do módulo (9) |
| `CompanyProfileRulesEntity` | class | `Infrastructure/SipatOnline.Infrastructure/Identity/CompanyRegistryEntities.cs` | `Infrastructure/SipatOnline.Infrastructure/Persistence/Identity/CompanyProfileRulesEntity.cs` | arquivo próprio; muda de pasta ou projeto |
| `CompanyProfileRulesEntityConfiguration` | class | `Infrastructure/SipatOnline.Infrastructure/Identity/CompanyRegistryEntities.cs` | `Infrastructure/SipatOnline.Infrastructure/Persistence/Identity/CompanyProfileRulesEntityConfiguration.cs` | arquivo próprio; muda de pasta ou projeto |
| `CompanySectorEntity` | class | `Infrastructure/SipatOnline.Infrastructure/Identity/CompanyRegistryEntities.cs` | `Infrastructure/SipatOnline.Infrastructure/Persistence/Identity/CompanySectorEntity.cs` | arquivo próprio; muda de pasta ou projeto |
| `CompanySectorEntityConfiguration` | class | `Infrastructure/SipatOnline.Infrastructure/Identity/CompanyRegistryEntities.cs` | `Infrastructure/SipatOnline.Infrastructure/Persistence/Identity/CompanySectorEntityConfiguration.cs` | arquivo próprio; muda de pasta ou projeto |
| `CompanyUnitEntity` | class | `Infrastructure/SipatOnline.Infrastructure/Identity/CompanyRegistryEntities.cs` | `Infrastructure/SipatOnline.Infrastructure/Persistence/Identity/CompanyUnitEntity.cs` | arquivo fica só com ele; arquivo com o nome da classe; muda de pasta ou projeto |
| `CompanyUnitEntityConfiguration` | class | `Infrastructure/SipatOnline.Infrastructure/Identity/CompanyRegistryEntities.cs` | `Infrastructure/SipatOnline.Infrastructure/Persistence/Identity/CompanyUnitEntityConfiguration.cs` | arquivo próprio; muda de pasta ou projeto |
| `CompanyUnitSectorEntity` | class | `Infrastructure/SipatOnline.Infrastructure/Identity/CompanyRegistryEntities.cs` | `Infrastructure/SipatOnline.Infrastructure/Persistence/Identity/CompanyUnitSectorEntity.cs` | arquivo próprio; muda de pasta ou projeto |
| `CompanyUnitSectorEntityConfiguration` | class | `Infrastructure/SipatOnline.Infrastructure/Identity/CompanyRegistryEntities.cs` | `Infrastructure/SipatOnline.Infrastructure/Persistence/Identity/CompanyUnitSectorEntityConfiguration.cs` | arquivo próprio; muda de pasta ou projeto |
| `UnitCoordinatorEntity` | class | `Infrastructure/SipatOnline.Infrastructure/Identity/CompanyRegistryEntities.cs` | `Infrastructure/SipatOnline.Infrastructure/Persistence/Identity/UnitCoordinatorEntity.cs` | arquivo próprio; muda de pasta ou projeto |
| `UnitCoordinatorEntityConfiguration` | class | `Infrastructure/SipatOnline.Infrastructure/Identity/CompanyRegistryEntities.cs` | `Infrastructure/SipatOnline.Infrastructure/Persistence/Identity/UnitCoordinatorEntityConfiguration.cs` | arquivo próprio; muda de pasta ou projeto |
| `CompanyRegistry` | record | `Infrastructure/SipatOnline.Infrastructure/Identity/CompanyRegistryService.cs` | `Modules/Identity/Infrastructure/SipatOnline.Identity.Infrastructure/CompanyRegistry.cs` | arquivo próprio; muda de pasta ou projeto |
| `CompanyRegistryService` | class | `Infrastructure/SipatOnline.Infrastructure/Identity/CompanyRegistryService.cs` | `Modules/Identity/Application/SipatOnline.Identity.Application/CompanyRegistryService.cs` | arquivo fica só com ele; muda de pasta ou projeto; regra vai para casos de uso; banco atrás de porta Store/Queries; dividir (429 linhas); mensagens para o catálogo do módulo (19); filtro de empresa à mão sai com o filtro global (9) |
| `ProfileRules` | record | `Infrastructure/SipatOnline.Infrastructure/Identity/CompanyRegistryService.cs` | `Modules/Identity/Infrastructure/SipatOnline.Identity.Infrastructure/ProfileRules.cs` | arquivo próprio; muda de pasta ou projeto |
| `RegistryItem` | record | `Infrastructure/SipatOnline.Infrastructure/Identity/CompanyRegistryService.cs` | `Modules/Identity/Infrastructure/SipatOnline.Identity.Infrastructure/RegistryItem.cs` | arquivo próprio; muda de pasta ou projeto |
| `RegistryKind` | enum | `Infrastructure/SipatOnline.Infrastructure/Identity/CompanyRegistryService.cs` | `Modules/Identity/Infrastructure/SipatOnline.Identity.Infrastructure/RegistryKind.cs` | arquivo próprio; muda de pasta ou projeto |
| `RegistryRemoval` | record | `Infrastructure/SipatOnline.Infrastructure/Identity/CompanyRegistryService.cs` | `Modules/Identity/Infrastructure/SipatOnline.Identity.Infrastructure/RegistryRemoval.cs` | arquivo próprio; muda de pasta ou projeto |
| `UnitCoordinatorName` | record | `Infrastructure/SipatOnline.Infrastructure/Identity/CompanyRegistryService.cs` | `Modules/Identity/Infrastructure/SipatOnline.Identity.Infrastructure/UnitCoordinatorName.cs` | arquivo próprio; muda de pasta ou projeto |
| `UnitSector` | record | `Infrastructure/SipatOnline.Infrastructure/Identity/CompanyRegistryService.cs` | `Modules/Identity/Infrastructure/SipatOnline.Identity.Infrastructure/UnitSector.cs` | arquivo próprio; muda de pasta ou projeto |
| `EfCompanyReach` | class | `Infrastructure/SipatOnline.Infrastructure/Identity/EfCompanyReach.cs` | `Modules/Identity/Infrastructure/SipatOnline.Identity.Infrastructure/Persistence/EfCompanyReach.cs` | muda de pasta ou projeto; filtro de empresa à mão sai com o filtro global (1) |
| `EfInitialClientAdminProvisioner` | class | `Infrastructure/SipatOnline.Infrastructure/Identity/EfInitialClientAdminProvisioner.cs` | `Modules/Identity/Infrastructure/SipatOnline.Identity.Infrastructure/Persistence/EfInitialClientAdminProvisioner.cs` | muda de pasta ou projeto; mensagens para o catálogo do módulo (6) |
| `EfLoginAttemptCounter` | class | `Infrastructure/SipatOnline.Infrastructure/Identity/EfLoginAttemptCounter.cs` | `Modules/Identity/Infrastructure/SipatOnline.Identity.Infrastructure/Persistence/EfLoginAttemptCounter.cs` | arquivo fica só com ele; muda de pasta ou projeto |
| `ILoginAttemptCounter` | interface | `Infrastructure/SipatOnline.Infrastructure/Identity/EfLoginAttemptCounter.cs` | `Modules/Identity/Infrastructure/SipatOnline.Identity.Infrastructure/ILoginAttemptCounter.cs` | arquivo próprio; muda de pasta ou projeto |
| `EfPlatformUserDirectoryStore` | class | `Infrastructure/SipatOnline.Infrastructure/Identity/EfPlatformUserDirectoryStore.cs` | `Modules/Identity/Infrastructure/SipatOnline.Identity.Infrastructure/Persistence/EfPlatformUserDirectoryStore.cs` | muda de pasta ou projeto; dividir (408 linhas); plano escrito à mão para o catálogo (1); filtro de empresa à mão sai com o filtro global (3) |
| `EfPlatformUserManagementStore` | class | `Infrastructure/SipatOnline.Infrastructure/Identity/EfPlatformUserManagementStore.cs` | `Modules/Identity/Infrastructure/SipatOnline.Identity.Infrastructure/Persistence/EfPlatformUserManagementStore.cs` | muda de pasta ou projeto |
| `EfUserAccountStore` | class | `Infrastructure/SipatOnline.Infrastructure/Identity/EfUserAccountStore.cs` | `Modules/Identity/Infrastructure/SipatOnline.Identity.Infrastructure/Persistence/EfUserAccountStore.cs` | muda de pasta ou projeto; mensagens para o catálogo do módulo (7); filtro de empresa à mão sai com o filtro global (1) |
| `EmployeeCredentialService` | class | `Infrastructure/SipatOnline.Infrastructure/Identity/EmployeeCredentialService.cs` | `Modules/Identity/Application/SipatOnline.Identity.Application/EmployeeCredentialService.cs` | muda de pasta ou projeto; regra vai para casos de uso; banco atrás de porta Store/Queries; mensagens para o catálogo do módulo (3) |
| `LoginAttemptWindowEntity` | class | `Infrastructure/SipatOnline.Infrastructure/Identity/LoginAttemptWindowEntity.cs` | `Infrastructure/SipatOnline.Infrastructure/Persistence/Identity/LoginAttemptWindowEntity.cs` | arquivo fica só com ele; muda de pasta ou projeto |
| `LoginAttemptWindowEntityConfiguration` | class | `Infrastructure/SipatOnline.Infrastructure/Identity/LoginAttemptWindowEntity.cs` | `Infrastructure/SipatOnline.Infrastructure/Persistence/Identity/LoginAttemptWindowEntityConfiguration.cs` | arquivo próprio; muda de pasta ou projeto |
| `ImportCredential` | record | `Infrastructure/SipatOnline.Infrastructure/Identity/ParticipantImportService.cs` | `Modules/Identity/Infrastructure/SipatOnline.Identity.Infrastructure/ImportCredential.cs` | arquivo próprio; muda de pasta ou projeto |
| `ImportRejection` | record | `Infrastructure/SipatOnline.Infrastructure/Identity/ParticipantImportService.cs` | `Modules/Identity/Infrastructure/SipatOnline.Identity.Infrastructure/ImportRejection.cs` | arquivo próprio; muda de pasta ou projeto |
| `ImportRequest` | record | `Infrastructure/SipatOnline.Infrastructure/Identity/ParticipantImportService.cs` | `Modules/Identity/Infrastructure/SipatOnline.Identity.Infrastructure/ImportRequest.cs` | arquivo próprio; muda de pasta ou projeto |
| `ImportResult` | record | `Infrastructure/SipatOnline.Infrastructure/Identity/ParticipantImportService.cs` | `Modules/Identity/Infrastructure/SipatOnline.Identity.Infrastructure/ImportResult.cs` | arquivo próprio; muda de pasta ou projeto |
| `ImportRow` | record | `Infrastructure/SipatOnline.Infrastructure/Identity/ParticipantImportService.cs` | `Modules/Identity/Infrastructure/SipatOnline.Identity.Infrastructure/ImportRow.cs` | arquivo próprio; muda de pasta ou projeto |
| `ParticipantImportService` | class | `Infrastructure/SipatOnline.Infrastructure/Identity/ParticipantImportService.cs` | `Modules/Identity/Application/SipatOnline.Identity.Application/ParticipantImportService.cs` | arquivo fica só com ele; muda de pasta ou projeto; regra vai para casos de uso; banco atrás de porta Store/Queries; dividir (604 linhas); mensagens para o catálogo do módulo (26); filtro de empresa à mão sai com o filtro global (3) |
| `ChangePlacementRequest` | record | `Infrastructure/SipatOnline.Infrastructure/Identity/ParticipantProfileService.cs` | `Modules/Identity/Infrastructure/SipatOnline.Identity.Infrastructure/ChangePlacementRequest.cs` | arquivo próprio; muda de pasta ou projeto |
| `ChangeProfileRequest` | record | `Infrastructure/SipatOnline.Infrastructure/Identity/ParticipantProfileService.cs` | `Modules/Identity/Infrastructure/SipatOnline.Identity.Infrastructure/ChangeProfileRequest.cs` | arquivo próprio; muda de pasta ou projeto |
| `MovedCoordinator` | record | `Infrastructure/SipatOnline.Infrastructure/Identity/ParticipantProfileService.cs` | `Modules/Identity/Infrastructure/SipatOnline.Identity.Infrastructure/MovedCoordinator.cs` | arquivo próprio; muda de pasta ou projeto |
| `ParticipantProfile` | record | `Infrastructure/SipatOnline.Infrastructure/Identity/ParticipantProfileService.cs` | `Modules/Identity/Infrastructure/SipatOnline.Identity.Infrastructure/ParticipantProfile.cs` | arquivo próprio; muda de pasta ou projeto |
| `ParticipantProfileService` | class | `Infrastructure/SipatOnline.Infrastructure/Identity/ParticipantProfileService.cs` | `Modules/Identity/Application/SipatOnline.Identity.Application/ParticipantProfileService.cs` | arquivo fica só com ele; muda de pasta ou projeto; regra vai para casos de uso; banco atrás de porta Store/Queries; mensagens para o catálogo do módulo (10); filtro de empresa à mão sai com o filtro global (2) |
| `PlacementResult` | record | `Infrastructure/SipatOnline.Infrastructure/Identity/ParticipantProfileService.cs` | `Modules/Identity/Infrastructure/SipatOnline.Identity.Infrastructure/PlacementResult.cs` | arquivo próprio; muda de pasta ou projeto |
| `PeopleScopeQueries` | class | `Infrastructure/SipatOnline.Infrastructure/Identity/PeopleScopeQueries.cs` | `Modules/Identity/Infrastructure/SipatOnline.Identity.Infrastructure/PeopleScopeQueries.cs` | muda de pasta ou projeto |
| `PlatformIdentityUser` | class | `Infrastructure/SipatOnline.Infrastructure/Identity/PlatformIdentityUser.cs` | `Modules/Identity/Infrastructure/SipatOnline.Identity.Infrastructure/PlatformIdentityUser.cs` | muda de pasta ou projeto |
| `PlatformIdentityUserConfiguration` | class | `Infrastructure/SipatOnline.Infrastructure/Identity/PlatformIdentityUserConfiguration.cs` | `Infrastructure/SipatOnline.Infrastructure/Persistence/Identity/PlatformIdentityUserConfiguration.cs` | muda de pasta ou projeto |
| `PlatformOperatorAuthenticationService` | class | `Infrastructure/SipatOnline.Infrastructure/Identity/PlatformOperatorAuthenticationService.cs` | `Modules/Identity/Application/SipatOnline.Identity.Application/PlatformOperatorAuthenticationService.cs` | arquivo fica só com ele; muda de pasta ou projeto; regra vai para casos de uso; banco atrás de porta Store/Queries |
| `PlatformOperatorSession` | record | `Infrastructure/SipatOnline.Infrastructure/Identity/PlatformOperatorAuthenticationService.cs` | `Modules/Identity/Infrastructure/SipatOnline.Identity.Infrastructure/PlatformOperatorSession.cs` | arquivo próprio; muda de pasta ou projeto |
| `TenantClaimsPrincipalFactory` | class | `Infrastructure/SipatOnline.Infrastructure/Identity/TenantClaimsPrincipalFactory.cs` | `Modules/Identity/Infrastructure/SipatOnline.Identity.Infrastructure/Adapters/TenantClaimsPrincipalFactory.cs` | muda de pasta ou projeto |
| `CompanyTeam` | record | `Infrastructure/SipatOnline.Infrastructure/Identity/UnitCoordination.cs` | `Modules/Identity/Infrastructure/SipatOnline.Identity.Infrastructure/CompanyTeam.cs` | arquivo próprio; muda de pasta ou projeto |
| `CoordinatedUnit` | record | `Infrastructure/SipatOnline.Infrastructure/Identity/UnitCoordination.cs` | `Modules/Identity/Infrastructure/SipatOnline.Identity.Infrastructure/CoordinatedUnit.cs` | arquivo próprio; muda de pasta ou projeto |
| `Coordination` | record | `Infrastructure/SipatOnline.Infrastructure/Identity/UnitCoordination.cs` | `Modules/Identity/Infrastructure/SipatOnline.Identity.Infrastructure/Coordination.cs` | arquivo próprio; muda de pasta ou projeto |
| `Delegation` | record | `Infrastructure/SipatOnline.Infrastructure/Identity/UnitCoordination.cs` | `Modules/Identity/Infrastructure/SipatOnline.Identity.Infrastructure/Delegation.cs` | arquivo próprio; muda de pasta ou projeto |
| `DelegationRequest` | record | `Infrastructure/SipatOnline.Infrastructure/Identity/UnitCoordination.cs` | `Modules/Identity/Infrastructure/SipatOnline.Identity.Infrastructure/DelegationRequest.cs` | arquivo próprio; muda de pasta ou projeto |
| `TeamEvent` | record | `Infrastructure/SipatOnline.Infrastructure/Identity/UnitCoordination.cs` | `Modules/Identity/Infrastructure/SipatOnline.Identity.Infrastructure/TeamEvent.cs` | arquivo próprio; muda de pasta ou projeto |
| `TeamMember` | record | `Infrastructure/SipatOnline.Infrastructure/Identity/UnitCoordination.cs` | `Modules/Identity/Infrastructure/SipatOnline.Identity.Infrastructure/TeamMember.cs` | arquivo próprio; muda de pasta ou projeto |
| `TeamUnit` | record | `Infrastructure/SipatOnline.Infrastructure/Identity/UnitCoordination.cs` | `Modules/Identity/Infrastructure/SipatOnline.Identity.Infrastructure/TeamUnit.cs` | arquivo próprio; muda de pasta ou projeto |
| `UnitCoordination` | class | `Infrastructure/SipatOnline.Infrastructure/Identity/UnitCoordination.cs` | `Modules/Identity/Application/SipatOnline.Identity.Application/UnitCoordination.cs` | arquivo fica só com ele; muda de pasta ou projeto; regra vai para casos de uso; banco atrás de porta Store/Queries; mensagens para o catálogo do módulo (9); filtro de empresa à mão sai com o filtro global (9) |
| `JpegPicture` | class | `Infrastructure/SipatOnline.Infrastructure/Profile/JpegPicture.cs` | `Modules/Identity/Infrastructure/SipatOnline.Identity.Infrastructure/Profile/JpegPicture.cs` | muda de pasta ou projeto |
| `PersonalDataPdf` | class | `Infrastructure/SipatOnline.Infrastructure/Profile/PersonalDataPdf.cs` | `Modules/Identity/Infrastructure/SipatOnline.Identity.Infrastructure/Profile/PersonalDataPdf.cs` | muda de pasta ou projeto; mensagens para o catálogo do módulo (9) |
| `MyProfile` | record | `Infrastructure/SipatOnline.Infrastructure/Profile/ProfileServices.cs` | `Modules/Identity/Application/SipatOnline.Identity.Application/Profile/MyProfile.cs` | arquivo fica só com ele; arquivo com o nome da classe; muda de pasta ou projeto; regra vai para casos de uso; banco atrás de porta Store/Queries; mensagens para o catálogo do módulo (3); filtro de empresa à mão sai com o filtro global (3) |
| `PersonalComment` | record | `Infrastructure/SipatOnline.Infrastructure/Profile/ProfileServices.cs` | `Modules/Identity/Infrastructure/SipatOnline.Identity.Infrastructure/Profile/PersonalComment.cs` | arquivo próprio; muda de pasta ou projeto |
| `PersonalData` | record | `Infrastructure/SipatOnline.Infrastructure/Profile/ProfileServices.cs` | `Modules/Identity/Infrastructure/SipatOnline.Identity.Infrastructure/Profile/PersonalData.cs` | arquivo próprio; muda de pasta ou projeto |
| `PersonalDataService` | class | `Infrastructure/SipatOnline.Infrastructure/Profile/ProfileServices.cs` | `Modules/Identity/Infrastructure/SipatOnline.Identity.Infrastructure/Profile/PersonalDataService.cs` | arquivo próprio; muda de pasta ou projeto |
| `PersonalHelp` | record | `Infrastructure/SipatOnline.Infrastructure/Profile/ProfileServices.cs` | `Modules/Identity/Infrastructure/SipatOnline.Identity.Infrastructure/Profile/PersonalHelp.cs` | arquivo próprio; muda de pasta ou projeto |
| `PersonalLikeComment` | record | `Infrastructure/SipatOnline.Infrastructure/Profile/ProfileServices.cs` | `Modules/Identity/Infrastructure/SipatOnline.Identity.Infrastructure/Profile/PersonalLikeComment.cs` | arquivo próprio; muda de pasta ou projeto |
| `PersonalLikes` | record | `Infrastructure/SipatOnline.Infrastructure/Profile/ProfileServices.cs` | `Modules/Identity/Infrastructure/SipatOnline.Identity.Infrastructure/Profile/PersonalLikes.cs` | arquivo próprio; muda de pasta ou projeto |
| `PersonalMessage` | record | `Infrastructure/SipatOnline.Infrastructure/Profile/ProfileServices.cs` | `Modules/Identity/Infrastructure/SipatOnline.Identity.Infrastructure/Profile/PersonalMessage.cs` | arquivo próprio; muda de pasta ou projeto |
| `PersonalRegistration` | record | `Infrastructure/SipatOnline.Infrastructure/Profile/ProfileServices.cs` | `Modules/Identity/Infrastructure/SipatOnline.Identity.Infrastructure/Profile/PersonalRegistration.cs` | arquivo próprio; muda de pasta ou projeto |
| `PersonalTrainings` | record | `Infrastructure/SipatOnline.Infrastructure/Profile/ProfileServices.cs` | `Modules/Identity/Infrastructure/SipatOnline.Identity.Infrastructure/Profile/PersonalTrainings.cs` | arquivo próprio; muda de pasta ou projeto |
| `ProfileAvatarService` | class | `Infrastructure/SipatOnline.Infrastructure/Profile/ProfileServices.cs` | `Modules/Identity/Infrastructure/SipatOnline.Identity.Infrastructure/Profile/ProfileAvatarService.cs` | arquivo próprio; muda de pasta ou projeto |
| `ProfilePictureService` | class | `Infrastructure/SipatOnline.Infrastructure/Profile/ProfileServices.cs` | `Modules/Identity/Infrastructure/SipatOnline.Identity.Infrastructure/Profile/ProfilePictureService.cs` | arquivo próprio; muda de pasta ou projeto |
| `ProfileService` | class | `Infrastructure/SipatOnline.Infrastructure/Profile/ProfileServices.cs` | `Modules/Identity/Infrastructure/SipatOnline.Identity.Infrastructure/Profile/ProfileService.cs` | arquivo próprio; muda de pasta ou projeto |
| `UserAvatarEntity` | partial class | `Infrastructure/SipatOnline.Infrastructure/Profile/UserAvatarEntity.cs` | `Infrastructure/SipatOnline.Infrastructure/Persistence/Identity/Profile/UserAvatarEntity.cs` | arquivo fica só com ele; muda de pasta ou projeto |
| `UserAvatarEntityConfiguration` | class | `Infrastructure/SipatOnline.Infrastructure/Profile/UserAvatarEntity.cs` | `Infrastructure/SipatOnline.Infrastructure/Persistence/Identity/Profile/UserAvatarEntityConfiguration.cs` | arquivo próprio; muda de pasta ou projeto |
| `UserPictureEntity` | class | `Infrastructure/SipatOnline.Infrastructure/Profile/UserPictureEntity.cs` | `Infrastructure/SipatOnline.Infrastructure/Persistence/Identity/Profile/UserPictureEntity.cs` | arquivo fica só com ele; muda de pasta ou projeto |
| `UserPictureEntityConfiguration` | class | `Infrastructure/SipatOnline.Infrastructure/Profile/UserPictureEntity.cs` | `Infrastructure/SipatOnline.Infrastructure/Persistence/Identity/Profile/UserPictureEntityConfiguration.cs` | arquivo próprio; muda de pasta ou projeto |
| `SignupAccounts` | class | `Infrastructure/SipatOnline.Infrastructure/Signup/SignupAccounts.cs` | `Modules/Identity/Application/SipatOnline.Identity.Application/Signup/SignupAccounts.cs` | muda de pasta ou projeto; regra vai para casos de uso; banco atrás de porta Store/Queries; filtro de empresa à mão sai com o filtro global (2) |
| `SignupCorrection` | record | `Infrastructure/SipatOnline.Infrastructure/Signup/SignupDeskService.cs` | `Modules/Identity/Infrastructure/SipatOnline.Identity.Infrastructure/Signup/SignupCorrection.cs` | arquivo próprio; muda de pasta ou projeto |
| `SignupDecision` | record | `Infrastructure/SipatOnline.Infrastructure/Signup/SignupDeskService.cs` | `Modules/Identity/Infrastructure/SipatOnline.Identity.Infrastructure/Signup/SignupDecision.cs` | arquivo próprio; muda de pasta ou projeto |
| `SignupDeskService` | class | `Infrastructure/SipatOnline.Infrastructure/Signup/SignupDeskService.cs` | `Modules/Identity/Application/SipatOnline.Identity.Application/Signup/SignupDeskService.cs` | arquivo fica só com ele; muda de pasta ou projeto; regra vai para casos de uso; banco atrás de porta Store/Queries; dividir (413 linhas); mensagens para o catálogo do módulo (11); filtro de empresa à mão sai com o filtro global (10) |
| `SignupLeftOut` | record | `Infrastructure/SipatOnline.Infrastructure/Signup/SignupDeskService.cs` | `Modules/Identity/Infrastructure/SipatOnline.Identity.Infrastructure/Signup/SignupLeftOut.cs` | arquivo próprio; muda de pasta ou projeto |
| `SignupOutcome` | record | `Infrastructure/SipatOnline.Infrastructure/Signup/SignupDeskService.cs` | `Modules/Identity/Infrastructure/SipatOnline.Identity.Infrastructure/Signup/SignupOutcome.cs` | arquivo próprio; muda de pasta ou projeto |
| `SignupPulse` | record | `Infrastructure/SipatOnline.Infrastructure/Signup/SignupDeskService.cs` | `Modules/Identity/Infrastructure/SipatOnline.Identity.Infrastructure/Signup/SignupPulse.cs` | arquivo próprio; muda de pasta ou projeto |
| `SignupQueue` | record | `Infrastructure/SipatOnline.Infrastructure/Signup/SignupDeskService.cs` | `Modules/Identity/Infrastructure/SipatOnline.Identity.Infrastructure/Signup/SignupQueue.cs` | arquivo próprio; muda de pasta ou projeto |
| `SignupWaiting` | record | `Infrastructure/SipatOnline.Infrastructure/Signup/SignupDeskService.cs` | `Modules/Identity/Infrastructure/SipatOnline.Identity.Infrastructure/Signup/SignupWaiting.cs` | arquivo próprio; muda de pasta ou projeto |
| `SignupDoor` | class | `Infrastructure/SipatOnline.Infrastructure/Signup/SignupDoor.cs` | `Modules/Identity/Application/SipatOnline.Identity.Application/Signup/SignupDoor.cs` | muda de pasta ou projeto; regra vai para casos de uso; banco atrás de porta Store/Queries |
| `SignupField` | enum | `Infrastructure/SipatOnline.Infrastructure/Signup/SignupEntities.cs` | `Modules/Identity/Infrastructure/SipatOnline.Identity.Infrastructure/Signup/SignupField.cs` | arquivo fica só com ele; arquivo com o nome da classe; muda de pasta ou projeto |
| `SignupGate` | enum | `Infrastructure/SipatOnline.Infrastructure/Signup/SignupEntities.cs` | `Modules/Identity/Infrastructure/SipatOnline.Identity.Infrastructure/Signup/SignupGate.cs` | arquivo próprio; muda de pasta ou projeto |
| `SignupLinkEntity` | class | `Infrastructure/SipatOnline.Infrastructure/Signup/SignupEntities.cs` | `Infrastructure/SipatOnline.Infrastructure/Persistence/Identity/Signup/SignupLinkEntity.cs` | arquivo próprio; muda de pasta ou projeto |
| `SignupLinkEntityConfiguration` | class | `Infrastructure/SipatOnline.Infrastructure/Signup/SignupEntities.cs` | `Infrastructure/SipatOnline.Infrastructure/Persistence/Identity/Signup/SignupLinkEntityConfiguration.cs` | arquivo próprio; muda de pasta ou projeto |
| `SignupRequestEntity` | class | `Infrastructure/SipatOnline.Infrastructure/Signup/SignupEntities.cs` | `Infrastructure/SipatOnline.Infrastructure/Persistence/Identity/Signup/SignupRequestEntity.cs` | arquivo próprio; muda de pasta ou projeto |
| `SignupRequestEntityConfiguration` | class | `Infrastructure/SipatOnline.Infrastructure/Signup/SignupEntities.cs` | `Infrastructure/SipatOnline.Infrastructure/Persistence/Identity/Signup/SignupRequestEntityConfiguration.cs` | arquivo próprio; muda de pasta ou projeto |
| `SignupRosterEntity` | class | `Infrastructure/SipatOnline.Infrastructure/Signup/SignupEntities.cs` | `Infrastructure/SipatOnline.Infrastructure/Persistence/Identity/Signup/SignupRosterEntity.cs` | arquivo próprio; muda de pasta ou projeto |
| `SignupRosterEntityConfiguration` | class | `Infrastructure/SipatOnline.Infrastructure/Signup/SignupEntities.cs` | `Infrastructure/SipatOnline.Infrastructure/Persistence/Identity/Signup/SignupRosterEntityConfiguration.cs` | arquivo próprio; muda de pasta ou projeto |
| `SignupStatus` | enum | `Infrastructure/SipatOnline.Infrastructure/Signup/SignupEntities.cs` | `Modules/Identity/Infrastructure/SipatOnline.Identity.Infrastructure/Signup/SignupStatus.cs` | arquivo próprio; muda de pasta ou projeto |
| `SignupDesk` | record | `Infrastructure/SipatOnline.Infrastructure/Signup/SignupLinkService.cs` | `Modules/Identity/Infrastructure/SipatOnline.Identity.Infrastructure/Signup/SignupDesk.cs` | arquivo próprio; muda de pasta ou projeto |
| `SignupDoorChange` | record | `Infrastructure/SipatOnline.Infrastructure/Signup/SignupLinkService.cs` | `Modules/Identity/Infrastructure/SipatOnline.Identity.Infrastructure/Signup/SignupDoorChange.cs` | arquivo próprio; muda de pasta ou projeto |
| `SignupDoorView` | record | `Infrastructure/SipatOnline.Infrastructure/Signup/SignupLinkService.cs` | `Modules/Identity/Infrastructure/SipatOnline.Identity.Infrastructure/Signup/SignupDoorView.cs` | arquivo próprio; muda de pasta ou projeto |
| `SignupKeyChange` | record | `Infrastructure/SipatOnline.Infrastructure/Signup/SignupLinkService.cs` | `Modules/Identity/Infrastructure/SipatOnline.Identity.Infrastructure/Signup/SignupKeyChange.cs` | arquivo próprio; muda de pasta ou projeto |
| `SignupLinkChange` | record | `Infrastructure/SipatOnline.Infrastructure/Signup/SignupLinkService.cs` | `Modules/Identity/Infrastructure/SipatOnline.Identity.Infrastructure/Signup/SignupLinkChange.cs` | arquivo próprio; muda de pasta ou projeto |
| `SignupLinkService` | class | `Infrastructure/SipatOnline.Infrastructure/Signup/SignupLinkService.cs` | `Modules/Identity/Application/SipatOnline.Identity.Application/Signup/SignupLinkService.cs` | arquivo fica só com ele; muda de pasta ou projeto; regra vai para casos de uso; banco atrás de porta Store/Queries; dividir (308 linhas); prazos fixos para Options (1); mensagens para o catálogo do módulo (12); filtro de empresa à mão sai com o filtro global (3) |
| `SignupLinkView` | record | `Infrastructure/SipatOnline.Infrastructure/Signup/SignupLinkService.cs` | `Modules/Identity/Infrastructure/SipatOnline.Identity.Infrastructure/Signup/SignupLinkView.cs` | arquivo próprio; muda de pasta ou projeto |
| `SignupRetention` | class | `Infrastructure/SipatOnline.Infrastructure/Signup/SignupRosterService.cs` | `Modules/Identity/Infrastructure/SipatOnline.Identity.Infrastructure/Signup/SignupRetention.cs` | arquivo próprio; muda de pasta ou projeto |
| `SignupRosterLine` | record | `Infrastructure/SipatOnline.Infrastructure/Signup/SignupRosterService.cs` | `Modules/Identity/Infrastructure/SipatOnline.Identity.Infrastructure/Signup/SignupRosterLine.cs` | arquivo próprio; muda de pasta ou projeto |
| `SignupRosterPage` | record | `Infrastructure/SipatOnline.Infrastructure/Signup/SignupRosterService.cs` | `Modules/Identity/Infrastructure/SipatOnline.Identity.Infrastructure/Signup/SignupRosterPage.cs` | arquivo próprio; muda de pasta ou projeto |
| `SignupRosterRefusal` | record | `Infrastructure/SipatOnline.Infrastructure/Signup/SignupRosterService.cs` | `Modules/Identity/Infrastructure/SipatOnline.Identity.Infrastructure/Signup/SignupRosterRefusal.cs` | arquivo próprio; muda de pasta ou projeto |
| `SignupRosterRequest` | record | `Infrastructure/SipatOnline.Infrastructure/Signup/SignupRosterService.cs` | `Modules/Identity/Infrastructure/SipatOnline.Identity.Infrastructure/Signup/SignupRosterRequest.cs` | arquivo próprio; muda de pasta ou projeto |
| `SignupRosterResult` | record | `Infrastructure/SipatOnline.Infrastructure/Signup/SignupRosterService.cs` | `Modules/Identity/Infrastructure/SipatOnline.Identity.Infrastructure/Signup/SignupRosterResult.cs` | arquivo próprio; muda de pasta ou projeto |
| `SignupRosterRow` | record | `Infrastructure/SipatOnline.Infrastructure/Signup/SignupRosterService.cs` | `Modules/Identity/Infrastructure/SipatOnline.Identity.Infrastructure/Signup/SignupRosterRow.cs` | arquivo próprio; muda de pasta ou projeto |
| `SignupRosterService` | class | `Infrastructure/SipatOnline.Infrastructure/Signup/SignupRosterService.cs` | `Modules/Identity/Application/SipatOnline.Identity.Application/Signup/SignupRosterService.cs` | arquivo fica só com ele; muda de pasta ou projeto; regra vai para casos de uso; banco atrás de porta Store/Queries; prazos fixos para Options (2); mensagens para o catálogo do módulo (9); filtro de empresa à mão sai com o filtro global (6) |
| `SignupKey` | class | `Infrastructure/SipatOnline.Infrastructure/Signup/SignupRules.cs` | `Modules/Identity/Infrastructure/SipatOnline.Identity.Infrastructure/Signup/SignupKey.cs` | arquivo fica só com ele; arquivo com o nome da classe; muda de pasta ou projeto; mensagens para o catálogo do módulo (3) |
| `SignupName` | class | `Infrastructure/SipatOnline.Infrastructure/Signup/SignupRules.cs` | `Modules/Identity/Infrastructure/SipatOnline.Identity.Infrastructure/Signup/SignupName.cs` | arquivo próprio; muda de pasta ou projeto |
| `SignupPassword` | class | `Infrastructure/SipatOnline.Infrastructure/Signup/SignupRules.cs` | `Modules/Identity/Infrastructure/SipatOnline.Identity.Infrastructure/Signup/SignupPassword.cs` | arquivo próprio; muda de pasta ou projeto |
| `SignupAvailability` | record | `Infrastructure/SipatOnline.Infrastructure/Signup/SignupService.cs` | `Modules/Identity/Infrastructure/SipatOnline.Identity.Infrastructure/Signup/SignupAvailability.cs` | arquivo próprio; muda de pasta ou projeto |
| `SignupForm` | record | `Infrastructure/SipatOnline.Infrastructure/Signup/SignupService.cs` | `Modules/Identity/Infrastructure/SipatOnline.Identity.Infrastructure/Signup/SignupForm.cs` | arquivo próprio; muda de pasta ou projeto |
| `SignupOpening` | record | `Infrastructure/SipatOnline.Infrastructure/Signup/SignupService.cs` | `Modules/Identity/Infrastructure/SipatOnline.Identity.Infrastructure/Signup/SignupOpening.cs` | arquivo próprio; muda de pasta ou projeto |
| `SignupPlace` | record | `Infrastructure/SipatOnline.Infrastructure/Signup/SignupService.cs` | `Modules/Identity/Infrastructure/SipatOnline.Identity.Infrastructure/Signup/SignupPlace.cs` | arquivo próprio; muda de pasta ou projeto |
| `SignupReceipt` | record | `Infrastructure/SipatOnline.Infrastructure/Signup/SignupService.cs` | `Modules/Identity/Infrastructure/SipatOnline.Identity.Infrastructure/Signup/SignupReceipt.cs` | arquivo próprio; muda de pasta ou projeto |
| `SignupService` | class | `Infrastructure/SipatOnline.Infrastructure/Signup/SignupService.cs` | `Modules/Identity/Application/SipatOnline.Identity.Application/Signup/SignupService.cs` | arquivo fica só com ele; muda de pasta ou projeto; regra vai para casos de uso; banco atrás de porta Store/Queries; dividir (472 linhas); prazos fixos para Options (1); mensagens para o catálogo do módulo (16); filtro de empresa à mão sai com o filtro global (5) |
| `SignupUnit` | record | `Infrastructure/SipatOnline.Infrastructure/Signup/SignupService.cs` | `Modules/Identity/Infrastructure/SipatOnline.Identity.Infrastructure/Signup/SignupUnit.cs` | arquivo próprio; muda de pasta ou projeto |
| `IPlatformUserDirectoryStore` | interface | `Modules/Identity/Application/SipatOnline.Identity.Application/Users/IPlatformUserDirectoryStore.cs` | `Modules/Identity/Application/SipatOnline.Identity.Application/Users/IPlatformUserDirectoryStore.cs` | arquivo fica só com ele; plano escrito à mão para o catálogo (1) |
| `PlatformCompanyEmployeePage` | record | `Modules/Identity/Application/SipatOnline.Identity.Application/Users/IPlatformUserDirectoryStore.cs` | `Modules/Identity/Application/SipatOnline.Identity.Application/Users/PlatformCompanyEmployeePage.cs` | arquivo próprio |
| `PlatformCompanyEmployeeSummary` | record | `Modules/Identity/Application/SipatOnline.Identity.Application/Users/IPlatformUserDirectoryStore.cs` | `Modules/Identity/Application/SipatOnline.Identity.Application/Users/PlatformCompanyEmployeeSummary.cs` | arquivo próprio |
| `PlatformCompanyOverview` | record | `Modules/Identity/Application/SipatOnline.Identity.Application/Users/IPlatformUserDirectoryStore.cs` | `Modules/Identity/Application/SipatOnline.Identity.Application/Users/PlatformCompanyOverview.cs` | arquivo próprio |
| `PlatformEmployeeStatusChange` | record | `Modules/Identity/Application/SipatOnline.Identity.Application/Users/IPlatformUserDirectoryStore.cs` | `Modules/Identity/Application/SipatOnline.Identity.Application/Users/PlatformEmployeeStatusChange.cs` | arquivo próprio |
| `IPlatformUserManagementStore` | interface | `Modules/Identity/Application/SipatOnline.Identity.Application/Users/IPlatformUserManagementStore.cs` | `Modules/Identity/Application/SipatOnline.Identity.Application/Users/IPlatformUserManagementStore.cs` | arquivo fica só com ele |
| `PlatformTenantReference` | record | `Modules/Identity/Application/SipatOnline.Identity.Application/Users/IPlatformUserManagementStore.cs` | `Modules/Identity/Application/SipatOnline.Identity.Application/Users/PlatformTenantReference.cs` | arquivo próprio |
| `IUserAccountStore` | interface | `Modules/Identity/Application/SipatOnline.Identity.Application/Users/IUserAccountStore.cs` | `Modules/Identity/Application/SipatOnline.Identity.Application/Users/IUserAccountStore.cs` | fica como está |
| `IUserSignInService` | interface | `Modules/Identity/Application/SipatOnline.Identity.Application/Users/IUserSignInService.cs` | `Modules/Identity/Application/SipatOnline.Identity.Application/Users/IUserSignInService.cs` | fica como está |
| `ListUsersRequest` | record | `Modules/Identity/Application/SipatOnline.Identity.Application/Users/ListUsersRequest.cs` | `Modules/Identity/Application/SipatOnline.Identity.Application/Users/ListUsersRequest.cs` | fica como está |
| `ListUsersRequestValidator` | class | `Modules/Identity/Application/SipatOnline.Identity.Application/Users/ListUsersRequestValidator.cs` | `Modules/Identity/Application/SipatOnline.Identity.Application/Users/ListUsersRequestValidator.cs` | fica como está |
| `PlatformUserDirectoryPage` | record | `Modules/Identity/Application/SipatOnline.Identity.Application/Users/PlatformUserDirectory.cs` | `Modules/Identity/Application/SipatOnline.Identity.Application/Users/PlatformUserDirectoryPage.cs` | arquivo fica só com ele; arquivo com o nome da classe |
| `PlatformUserSummary` | record | `Modules/Identity/Application/SipatOnline.Identity.Application/Users/PlatformUserDirectory.cs` | `Modules/Identity/Application/SipatOnline.Identity.Application/Users/PlatformUserSummary.cs` | arquivo próprio |
| `PlatformUserDirectoryService` | class | `Modules/Identity/Application/SipatOnline.Identity.Application/Users/PlatformUserDirectoryService.cs` | `Modules/Identity/Application/SipatOnline.Identity.Application/Users/PlatformUserDirectoryService.cs` | mensagens para o catálogo do módulo (10) |
| `PlatformUserManagementService` | class | `Modules/Identity/Application/SipatOnline.Identity.Application/Users/PlatformUserManagementService.cs` | `Modules/Identity/Application/SipatOnline.Identity.Application/Users/PlatformUserManagementService.cs` | mensagens para o catálogo do módulo (5) |
| `ProvisionUserRequest` | record | `Modules/Identity/Application/SipatOnline.Identity.Application/Users/ProvisionUserRequest.cs` | `Modules/Identity/Application/SipatOnline.Identity.Application/Users/ProvisionUserRequest.cs` | fica como está |
| `ProvisionUserRequestValidator` | class | `Modules/Identity/Application/SipatOnline.Identity.Application/Users/ProvisionUserRequestValidator.cs` | `Modules/Identity/Application/SipatOnline.Identity.Application/Users/ProvisionUserRequestValidator.cs` | mensagens para o catálogo do módulo (1) |
| `AccountStanding` | record | `Modules/Identity/Application/SipatOnline.Identity.Application/Users/UserAccountPage.cs` | `Modules/Identity/Application/SipatOnline.Identity.Application/Users/AccountStanding.cs` | arquivo próprio |
| `UserAccountPage` | record | `Modules/Identity/Application/SipatOnline.Identity.Application/Users/UserAccountPage.cs` | `Modules/Identity/Application/SipatOnline.Identity.Application/Users/UserAccountPage.cs` | arquivo fica só com ele |
| `UserApplicationService` | class | `Modules/Identity/Application/SipatOnline.Identity.Application/Users/UserApplicationService.cs` | `Modules/Identity/Application/SipatOnline.Identity.Application/Users/UserApplicationService.cs` | dividir (348 linhas); mensagens para o catálogo do módulo (14) |
| `DisplayName` | record | `Modules/Identity/Domain/SipatOnline.Identity.Domain/Users/DisplayName.cs` | `Modules/Identity/Domain/SipatOnline.Identity.Domain/Users/DisplayName.cs` | mensagens para o catálogo do módulo (2) |
| `LoginIdentifier` | record | `Modules/Identity/Domain/SipatOnline.Identity.Domain/Users/LoginIdentifier.cs` | `Modules/Identity/Domain/SipatOnline.Identity.Domain/Users/LoginIdentifier.cs` | mensagens para o catálogo do módulo (3) |
| `OptionalText` | record | `Modules/Identity/Domain/SipatOnline.Identity.Domain/Users/ProfileText.cs` | `Modules/Identity/Domain/SipatOnline.Identity.Domain/Users/OptionalText.cs` | arquivo próprio |
| `ProfileText` | class | `Modules/Identity/Domain/SipatOnline.Identity.Domain/Users/ProfileText.cs` | `Modules/Identity/Domain/SipatOnline.Identity.Domain/Users/ProfileText.cs` | arquivo fica só com ele; mensagens para o catálogo do módulo (5) |
| `User` | class | `Modules/Identity/Domain/SipatOnline.Identity.Domain/Users/User.cs` | `Modules/Identity/Domain/SipatOnline.Identity.Domain/Users/User.cs` | mensagens para o catálogo do módulo (6) |
| `UserId` | record struct | `Modules/Identity/Domain/SipatOnline.Identity.Domain/Users/UserId.cs` | `Modules/Identity/Domain/SipatOnline.Identity.Domain/Users/UserId.cs` | fica como está |

### O que a Fase 3b-1 decidiu diferente da tabela

A Fase 3b sai em PRs menores. A 3b-1 cuida das contas de usuário: listas, conta nova, nome, acesso, login, senha, administradores, exclusão, entrar e sair. Onde a execução mudou o destino, vale o que está aqui.

| Tipo | Ficou em | Por quê |
| --- | --- | --- |
| `UserApplicationService` | virou sete casos de uso em `Identity.Application/Users/`: `ListUsers`, `ListParticipants`, `ProvisionUser`, `RenameUser`, `ChangeUserStatus`, `SignIn` e `SignOut`. O que eles têm em comum ficou em `UserAccess` (empresa, quem pede e alcance), `ManagedUsers` (achar a conta que quem pede pode mudar e salvá-la) e `UserJournal` (transação e auditoria) | P2: uma classe por ação |
| `EmployeeCredentialService` | `ChangeEmployeeLogin` e `ResetEmployeePassword` em `Identity.Application/Credentials/`, sobre a porta `ICredentialStore` (`EfCredentialStore`) | a regra sai da Infrastructure; o banco fica atrás de uma porta |
| `CompanyAccountService` | `PromoteToAdministrator`, `RemoveAdministrator` e `DeleteUsers` em `Identity.Application/Accounts/`, sobre `ICompanyAccountStore` (`EfCompanyAccountStore`) e `ICompanyPeopleStore` (`EfCompanyPeopleStore`) | idem |
| `DeletedAccounts`, `KeptAccount` | `Identity.Application/Accounts/`, não na Infrastructure | são a resposta de um caso de uso; `UnitCoordination` usa `KeptAccount` de lá |
| `CompanyPeople`, `CompanyManager` | continuam em `Infrastructure/Identity/` até a 3b-2, com as mensagens do catálogo `IdentityErrors`. `CompanyPeopleAccess` faz o mesmo papel no Application | coordenação, perfil e importação ainda mudam a conta rastreada |
| `CompanyLevels` | continua em `Infrastructure/Identity/`, agora `public` | as lojas do módulo usam `People`, `OnlyAdministrators` e `LockCompanyAsync`; vira porta de leitura na 3b-2 |
| `UserManagementEndpoints` | dividido por área. As rotas das contas foram para `Identity.Endpoints/UserManagement/UserAccountEndpoints.cs`; as de equipe, perfis e importação ficam no Api até os próximos PRs | um arquivo de rotas por área, cada um abaixo de 300 linhas |
| `UserResponse`, `ChangeUserStatusRequest`, `UserListResponse`, `ChangeDisplayNameRequest`, `ChangeLoginRequest`, `ResetPasswordRequest`, `DeleteUsersRequest` | `Identity.Endpoints/UserManagement/`, um por arquivo | as rotas que os usam estão lá. `UserResponse` e `ChangeUserStatusRequest` estavam no arquivo do login |
| `IdentityEndpoints` | fica no Api até a 3b-3; entrar e sair chamam os casos de uso `SignIn` e `SignOut` | o login ainda usa `LoginAttemptLimiter` e `SignupService` |
| `EfUserAccountStore`, `AspNetUserSignInService` | `Identity.Infrastructure/Persistence/` e `Identity.Infrastructure/Adapters/`, como na tabela | erros do catálogo |
| `ListUsersRequest` | perdeu `UnitId` e `Unplaced`; a lista de participantes tem o próprio pedido, `ListParticipantsRequest`, com o validador e a mesma mensagem de página inválida | cada caso de uso tem um tipo de pedido |
| `User.Rename` | o erro de conta inativa é `ErrorKind.Conflict` | o status vem do tipo do erro; a rota sempre respondeu 409 |
| novos | `Identity.Application/IdentityErrors.cs`, `Users/UserAuditActions.cs`, `Users/IParticipantArrival.cs` (com `LearningParticipantArrival` no Infrastructure do módulo até a 3d), `Identity.Infrastructure/IdentityModule.cs` e `Identity.Endpoints/IdentityModuleEndpoints.cs` | catálogo de erros (P6), nomes das ações de auditoria, e o módulo entra no host com uma chamada |

### O que a Fase 3b-2 decidiu diferente da tabela

A 3b-2 cuida da equipe e da coordenação das unidades.

| Tipo | Ficou em | Por quê |
| --- | --- | --- |
| `UnitCoordination` | `SetAsync`, `DelegateAsync` e `TeamAsync` viraram os casos de uso `SetCoordination`, `DelegateCoordination` e `GetCompanyTeam` em `Identity.Application/Team/`. A classe continua em `Infrastructure/Identity/` só com `RevokeAsync` e `UnitsOfAsync` | o registro de unidades, a lista de operadores, o login e as lojas de contas ainda tiram a coordenação ou leem as unidades de alguém de fora do módulo |
| `CoordinatedUnit`, `TeamMember`, `TeamUnit`, `TeamEvent`, `CompanyTeam`, `Coordination`, `DelegationRequest`, `Delegation` | `Identity.Application/Team/`, um por arquivo | são o pedido e a resposta dos casos de uso. A pasta é `Team` porque `Coordination` daria um namespace com o nome de um tipo |
| `SetCoordinationRequest` | `Identity.Endpoints/UserManagement/` | a rota está lá |
| as rotas da equipe | `Identity.Endpoints/UserManagement/TeamEndpoints.cs` | um arquivo de rotas por área |
| novos | `ICoordinationStore` (`EfCoordinationStore`), `ICompanyTeamQueries` (`EfCompanyTeamQueries`, em `Identity.Infrastructure/Queries/`), `CompanyPeopleAccess.AdministratorAsync` e `UserJournal.WriteCoordinationAsync` | banco atrás de uma porta e leitura da tela por uma consulta |
| `identity.coordination.given` e `identity.coordination.removed` | constantes em `UserAuditActions` | o registro de unidades também escreve a retirada |

### O que a Fase 3b-3 decidiu diferente da tabela

A 3b-3 cuida de entrar, da sessão e de sair, nas duas portas: a da empresa e a da operação.

| Tipo | Ficou em | Por quê |
| --- | --- | --- |
| `IdentityEndpoints` | as rotas foram para `Identity.Endpoints/Sessions/SessionEndpoints.cs`. A pasta é `Sessions`, não `Identity` | `Identity.Endpoints.Identity` repetiria o nome do módulo. A pasta tem o mesmo nome no Application |
| `LoginRequest`, `AntiforgeryTokenResponse`, `IdentitySessionResponse`, `SessionCan` | `Identity.Endpoints/Sessions/`, um por arquivo | as rotas estão lá |
| as rotas `/api/platform/identity/*` | saíram do `PlatformEndpoints` para `Identity.Endpoints/Sessions/OperatorSessionEndpoints.cs` | usam o mesmo limite, o mesmo pedido e a mesma resposta da porta da empresa |
| `PlatformOperatorAuthenticationService` e `PlatformOperatorSession` | deixaram de existir: entrar virou `AspNetUserSignInService.SignInOperatorAsync` e o caso de uso `SignInOperator`; a sessão virou `GetOperatorSession`; sair é o mesmo `SignOut` da empresa | a regra foi para casos de uso, como a tabela pedia |
| `SignIn`, `SignOut`, `IUserSignInService` e os comandos | de `Identity.Application/Users/` para `Identity.Application/Sessions/` | são da sessão, não das contas |
| `LoginAttemptLimiter` | `Identity.Infrastructure/Security/`, atrás da porta `ILoginThrottle`. Os números estão em `LoginRateLimitOptions` | a tabela o deixava no Api, mas as rotas de login foram para o módulo, que não pode depender do Api |
| `ILoginAttemptCounter` e `EfLoginAttemptCounter` | continuam em `Infrastructure/Identity/` | o `SignupService` também conta tentativas e só entra no módulo na 3b-6 |
| `VideoRelay.StorageOrigin` | virou o adaptador `LearningVideoStorageOrigin`, atrás da porta `IVideoStorageOrigin` | a sessão diz de onde vêm os vídeos, e o Identity não depende do Learning |
| novos | `GetSession`, `GetOperatorSession`, `SignInOperator`, `ISessionQueries` (`EfSessionQueries`), `IPendingSignups` (`SignupWaitingList`), `SignInProblems` e `ErrorKind.Unauthorized` | a sessão lida por uma consulta, a fila de cadastros por uma porta e as recusas do login com as respostas de sempre |

### O que a Fase 3b-4 decidiu diferente da tabela

A 3b-4 cuida da ficha das pessoas e do perfil de cada um. A importação de pessoas fica para a 3b-5, e o cadastro para a 3b-6.

| Tipo | Ficou em | Por quê |
| --- | --- | --- |
| a divisão da 3b | a 3b-4 era "perfil e importação" e a 3b-5 era o cadastro. Agora são três PRs: perfil (3b-4), importação (3b-5) e cadastro (3b-6) | a importação tem 604 linhas, 6 tipos e regras próprias, e o PR do perfil já tem 93 arquivos |
| `ParticipantProfileService` | deixou de existir: virou `ListParticipantProfiles`, `ChangeParticipantProfile` e `ChangeParticipantsPlacement`, em `Identity.Application/Participants/` | a regra foi para casos de uso, como a tabela pedia |
| `ParticipantProfile`, `MovedCoordinator` e `PlacementResult` | `Identity.Application/Participants/`, não o `Identity.Infrastructure` | são a resposta dos casos de uso |
| `ChangeProfileRequest` e `ChangePlacementRequest` | `Identity.Endpoints/Participants/`, não o `Identity.Infrastructure` | são o corpo das rotas. Os casos de uso recebem comandos próprios |
| `ProfileService`, `ProfilePictureService`, `ProfileAvatarService` e `PersonalDataService` | deixaram de existir: viraram `GetMyProfile`, `ReadProfilePicture`, `SaveProfilePicture`, `RemoveProfilePicture`, `SaveProfileAvatar`, `GetPersonalData` e `GetPersonalDataDocument`, em `Identity.Application/Profile/` | a tabela só os mudava de projeto, mas eles misturavam regra e banco |
| `PersonalData` e as partes dos meus dados (`PersonalRegistration`, `PersonalTrainings`, `PersonalMessage`, `PersonalComment`, `PersonalHelp`, `PersonalLikes` e `PersonalLikeComment`) | `Identity.Application/Profile/`, não o `Identity.Infrastructure` | são a resposta do caso de uso. Os campos continuam com os nomes em português, porque são o JSON do arquivo que a pessoa baixa |
| `JpegPicture` | `Identity.Application/Profile/`, não o `Identity.Infrastructure` | é regra pura: lê os bytes da foto sem banco e sem biblioteca de fora |
| `PersonalDataPdf` | `Identity.Infrastructure/Profile/`, como a tabela dizia, mas como classe atrás da porta `IPersonalDataDocument`. Os textos do PDF ficam nele até a limpeza do fim da 3b | o caso de uso pede o documento sem saber como o PDF é feito |
| `PdfAccentGlyphs` | continua em `Infrastructure/Learning/CertificateFontResolver.cs`, agora público | o PDF dos meus dados, que saiu desse projeto, também o usa |
| `UserAvatarEntity` e `UserPictureEntity` | ficaram em `Infrastructure/Profile/` até a Fase F1 e moram em `Infrastructure/Persistence/Identity/Profile/`. A lista de personagens saiu do avatar para `AvatarLooks`, e o endereço da foto para `PictureAddress` | as entidades mudaram de pasta junto com as outras, na Fase F1 |
| `VersionedPicture` | continua no Api. O cabeçalho de cache das imagens com versão foi para `VersionedFile`, no `BuildingBlocks.Endpoints` | a rota da foto foi para o módulo, que não pode depender do Api |
| `UserJournal` | ganhou duas formas de escrever: com o instante da mudança e com um assunto em texto | a foto é auditada no instante gravado com ela, como antes, e a mudança de muitas pessoas é auditada como `unit:3` ou `sector:3` |
| `VideoLikeService.OfPersonAsync` | continua em `Infrastructure/Comments/` e devolve o `PersonalLikes` do Identity | as curtidas entram no padrão na 3c |
| novos | `IParticipantRecordStore` (`EfParticipantRecordStore`), `IParticipantProfileQueries` (`EfParticipantProfileQueries`), `IPlacementSync` (`LearningPlacementSync`), `IProfileStore` (`EfProfileStore`), `IProfileQueries` (`EfProfileQueries`), `IPersonalDataQueries` (`EfPersonalDataQueries`), `IChangePace` (`ChatPulseChangePace`), `PersonalDataExport`, `SectorChoice`, `ParticipantErrors`, `ProfileErrors` e `ProfileAuditActions` | o banco e os outros módulos atrás de portas, e os erros e as ações de auditoria em catálogos |

### O que a Fase 3b-5 decidiu diferente da tabela

A 3b-5 cuida da importação da planilha do RH. O cadastro fica para a 3b-6.

| Tipo | Ficou em | Por quê |
| --- | --- | --- |
| `ParticipantImportService` | deixou de existir: virou o caso de uso `ImportParticipants` e as classes que fazem cada parte (`SheetLine`, `LinePlace`, `ImportCatalog`, `ImportLineJudge`, `ImportLineUpdate`, `ImportLineCreation`, `ImportPlanner`, `ImportPlan`, `ImportReport` e `ImportWriter`), em `Identity.Application/Import/` | a tabela mandava dividir as 604 linhas. A maior classe tem 77 linhas, e cada regra da planilha mora num lugar só |
| `ImportRow`, `ImportRejection`, `ImportCredential` e `ImportResult` | `Identity.Application/Import/`, não o `Identity.Infrastructure` | são a entrada e a resposta do caso de uso. O JSON não muda |
| `ImportRequest` | `Identity.Endpoints/Import/`, não o `Identity.Infrastructure` | é o corpo da rota. O caso de uso recebe o comando `ImportParticipantsCommand` |
| os tipos internos do serviço (`Person`, `Company`, `Catalog`, `Plan` e os resultados de cada linha) | viraram tipos públicos do Application, um por arquivo: `ImportPerson`, `ImportCompany`, `ImportCatalog`, `ImportPlan`, `LineOutcome`, `LineRefused`, `LineUpdated` e `LineCreated` | o planejamento é regra, sem banco: a pessoa que a planilha muda é uma cópia, e o armazenamento grava o que mudou |
| as 26 mensagens | `ImportErrors` (a planilha inteira) e `ImportLineErrors` (uma linha) | as recusas de uma linha não têm status: aparecem na lista da resposta, e o código delas não é mostrado |
| filtro de empresa à mão (3) | continua, agora no `EfParticipantImportStore` | a tabela de pessoas fica fora do filtro global (correção da 3b-4). Esses filtros são o único, e saem na limpeza do fim da 3b |
| `UserManagementEndpoints` | deixou de existir. A rota da importação está em `Identity.Endpoints/Import/ImportEndpoints.cs` | era a última rota que ficava no arquivo |
| `IParticipantArrival` | ganhou a forma para muitas pessoas de uma vez | a planilha entrega os treinamentos de todos os que chegaram numa chamada só, como antes |
| novos | `IParticipantImportStore` (`EfParticipantImportStore`), `IPasswordRules` com `PasswordCheck` (`IdentityPasswordRules`, em `Identity.Infrastructure/Security/`), `ImportErrors`, `ImportLineErrors` e a ação `UserAuditActions.Imported` | o banco e as senhas do ASP.NET Identity atrás de portas, e os erros e a ação de auditoria em catálogos. A porta das senhas serve também ao cadastro da 3b-6 |

### O que a Fase 3b-6 decidiu diferente da tabela

A 3b-6 cuida do lado público do cadastro: o que a tela de login oferece, abrir e mandar o formulário, e a situação do pedido. A administração (links, mesa e lista do RH) fica para a 3b-7.

| Tipo | Ficou em | Por quê |
| --- | --- | --- |
| a divisão da 3b | o cadastro virou dois PRs: o lado público (3b-6) e a administração (3b-7) | são 4 serviços com 1.417 linhas. O lado público tem as regras de concorrência, e a administração usa as mesmas entidades por outro caminho |
| `SignupService` | deixou de existir: virou os casos de uso `GetSignupAvailability`, `OpenSignup`, `RegisterSignup`, `GetSignupStatus` e `PendingSignups`, e as classes que fazem cada parte (`SignupLinkFinder`, `SignupRefusalCounter`, `SignupFormReader`, `SignupPersonCheck`, `SignupScreening`, `SignupEntryWriter`, `SignupEnrollment` e `SignupReceipts`), em `Identity.Application/Signup/` | a tabela mandava mover a classe inteira (472 linhas, 9 dependências). A maior classe nova tem 77 linhas, e nenhuma passa de 6 dependências |
| `SignupAvailability`, `SignupOpening`, `SignupPlace`, `SignupReceipt` e `SignupUnit` | `Identity.Application/Signup/`, não o `Identity.Infrastructure` | são a resposta dos casos de uso. O JSON não muda |
| `SignupForm`, `SignupOpenRequest` e `SignupStatusRequest` | `Identity.Endpoints/Signup/`, não o `Identity.Infrastructure` | são o corpo das rotas. Os casos de uso recebem `RegisterSignupCommand`, `OpenSignupQuery` e `GetSignupStatusQuery` |
| `SignupKey`, `SignupName` e `SignupPassword` | `Identity.Application/Signup/`, não o `Identity.Infrastructure` | são regras sem banco, e os casos de uso dependem delas |
| `SignupField`, `SignupGate` e `SignupStatus` | `Identity.Application/Signup/`, não o `Identity.Infrastructure` | as regras decidem por eles, e as entidades continuam usando. O banco guarda os mesmos números, então não há migração |
| `SignupDoor` | dividido: as regras ficam no `SignupDoor` (Application), e ler e guardar a linha da tela de login fica no `SignupDoorRows` (Infrastructure) até a 3b-7 | o link e a mesa ainda leem a linha da tela de login pelo banco |
| `SignupEndpoints` (Api) | as 4 rotas públicas foram para `Identity.Endpoints/Signup/PublicSignupEndpoints.cs`. A rota da foto e as de administração ficam no Api até a 3b-7 | o resto ainda chama os serviços antigos. As políticas de limite continuam registradas no Api, com os nomes do módulo, até a Fase 4 |
| `ILoginAttemptCounter` e `EfLoginAttemptCounter` | `Identity.Application/Sessions/` e `Identity.Infrastructure/Persistence/` | o login e o cadastro, que contam tentativas, já estão no módulo |
| `SignupAccounts` | continua no `Infrastructure` até a 3b-7. O hash das senhas saiu dele, e ele ganhou `LoginsTakenAsync` | a mesa ainda cria contas por ele. O hash passou para `IPasswordRules.HashAsync` e `MatchesAsync`, com o mesmo limite de processadores |
| `SignupDecision` e `SignupCorrection` | arquivos próprios em `Infrastructure/Signup/` já agora | o arquivo da mesa passava das 413 linhas da trava ao ganhar um `using` |
| `SignupWaitingList` (adaptador da 3b-3) | deixou de existir | o `PendingSignups` é o caso de uso que ele esperava |
| as mensagens | `SignupErrors`, com os tipos `Gone`, `TooManyRequests` e `Forbidden` | os mesmos códigos, textos e status de antes. O recibo de ninguém é um erro novo que não aparece: a rota da situação responde 404 sem corpo |
| o cache de 30 s da tela de login | continua no armazenamento (`EfSignupLinks`), com a chave em `SignupCache` e o prazo em `SignupOptions.AvailabilityKept` | o link e a mesa limpam o cache quando mudam. A chave fica num lugar só até a 3b-7 |
| filtro de empresa à mão (5) | 4, agora no `EfSignupDirectory` e no `EfSignupRequestQueries` | o nome da empresa é lido pelo id, sem filtro. Os outros saem na limpeza do fim da 3b |
| novos | as portas `ISignupLinks`, `ISignupDirectory`, `ISignupRequestQueries`, `ISignupEntryStore` e `ISignupArrival` (`EfSignupLinks`, `EfSignupDirectory`, `EfSignupRequestQueries`, `EfSignupEntryStore` e `LearningSignupArrival`), `SignupAuditActions`, `SignupGuard`, `SignupPicture`, `SignupFieldText`, `GeneratedLogin.Stem` e o registro `SignupWaitingData` | o banco e a entrega dos treinamentos atrás de portas, e as ações de auditoria num catálogo. `SignupWaitingData` não se chama `SignupWaiting` porque a mesa já tem um tipo com esse nome, que entra no módulo na 3b-7 |

### O que a Fase 3b-7 decidiu diferente da tabela

A administração do cadastro também foi dividida: a 3b-7 leva os links e a tela de login, e a 3b-8 leva a mesa de pedidos e a lista do RH (`SignupDeskService` e `SignupRosterService`, 626 linhas).

| Tipo | Ficou em | Por quê |
| --- | --- | --- |
| `SignupLinkService` | deixou de existir. Virou sete casos de uso em `Identity.Application/Signup/Links/` e seis classes de apoio (`SignupLinkEditor`, `SignupLinkKeys`, `SignupLinkViews`, `SignupLinkHistory`, `SignupLinkAccess` e `SignupLinkSaver`) | tinha 307 linhas e 8 dependências. Nenhuma classe nova passa de 6 |
| `SignupLinkChange`, `SignupDoorChange` e `SignupKeyChange` | `SignupLinkSettings` e `SignupDoorSettings` no Application; `SignupKeyRequest` no Endpoints | os dois primeiros são o próprio pedido do caso de uso, com os mesmos nomes de campo. O JSON não muda |
| `SignupLinkEntity` para a regra | `SignupLinkRecord`, um record imutável, alterado com `with` | assim o Application não toca na entidade do EF. A store devolve a mesma linha rastreada na hora de gravar |
| `SignupDeskService.Within` | `SignupRequestScope` (Infrastructure) | a mesa e as consultas novas filtram os pedidos pela mesma regra |

### O que a Fase 3b-8 decidiu diferente da tabela

| Tipo | Ficou em | Por quê |
| --- | --- | --- |
| `SignupDeskService` | deixou de existir. Virou oito casos de uso em `Identity.Application/Signup/Desk/`, mais o `SignupApproval` (o laço de aprovação), o `SignupAlerts` e o `SignupDeskHistory` | tinha 402 linhas e 9 dependências. Nenhuma classe nova passa de 6 |
| `SignupRosterService` | deixou de existir. Virou quatro casos de uso em `Signup/Roster/` e a regra pura `SignupRosterMerge` | tinha 224 linhas e misturava a regra da planilha com o banco |
| `SignupRetention` | arquivo próprio no Infrastructure comum | é chamado pelo `ChatRetentionWorker`, que ainda não está em módulo (Fase 3c) |
| `SignupDecision`, `SignupCorrection` e `SignupRosterRequest` | `SignupDecisionRequest`, `SignupCorrectionRequest` e `SignupRosterRequest` no Endpoints | são o corpo das rotas. O JSON não muda |
| a entrega dos treinamentos depois da aprovação | `ISignupAdmissions` (lote, sem engolir erro), separada do `ISignupArrival` (um por vez, só registra no log) | os dois caminhos já se comportavam diferente, e a refatoração não muda o comportamento |

### O que a Fase 3b-9 decidiu diferente da tabela

| Tipo | Ficou em | Por quê |
| --- | --- | --- |
| `CompanyRegistryService` | deixou de existir: sete casos de uso em `Identity.Application/Registry/`, mais `RegistryAccess` e `RegistryHistory` | tinha 429 linhas e oito tipos num arquivo. Cada tipo agora tem o seu arquivo |
| `GetRulesAsync` | `ProfileRules.None` | sempre devolvia "nenhum campo obrigatório". Um método assíncrono com serviço só para isso era peso morto |
| `CompanyRegistryService.LinkPlacedAsync` | `PlacedSectorLinks` (Identity.Infrastructure) | os quatro usos estão no módulo |

### O que a Fase 3b-10 decidiu diferente da tabela

| Tipo | Ficou em | Por quê |
| --- | --- | --- |
| `IPlatformUserDirectoryStore` | quatro portas em `Identity.Application/Platform/` | cada tela pergunta uma coisa. Uma porta só obrigava a implementar as quatro juntas |
| `EfPlatformUserDirectoryStore` | quatro adaptadores mais `EmployeeLessonProgress` e as linhas de consulta, cada um no seu arquivo | tinha 408 linhas e 8 tipos privados |
| os registros do diretório | continuam no namespace `Identity.Application.Users`, um por arquivo | o JSON e os testes de integração já usam esses nomes |

## Fase 3c — Engagement (módulo novo: Chat, Comentários, Ajuda)

| Tipo | Espécie | Hoje em | Vai para | O que muda |
| --- | --- | --- | --- | --- |
| `ChatEndpoints` | class | `Api/SipatOnline.Api/Endpoints/ChatEndpoints.cs` | `Modules/Engagement/Endpoints/SipatOnline.Engagement.Endpoints/Chat/ChatEndpoints.cs` | arquivo fica só com ele; muda de pasta ou projeto |
| `ChatMuteRequest` | record | `Api/SipatOnline.Api/Endpoints/ChatEndpoints.cs` | `Modules/Engagement/Endpoints/SipatOnline.Engagement.Endpoints/Chat/ChatMuteRequest.cs` | arquivo próprio; muda de pasta ou projeto |
| `ChatReadRequest` | record | `Api/SipatOnline.Api/Endpoints/ChatEndpoints.cs` | `Modules/Engagement/Endpoints/SipatOnline.Engagement.Endpoints/Chat/ChatReadRequest.cs` | arquivo próprio; muda de pasta ou projeto |
| `ChatReasonRequest` | record | `Api/SipatOnline.Api/Endpoints/ChatEndpoints.cs` | `Modules/Engagement/Endpoints/SipatOnline.Engagement.Endpoints/Chat/ChatReasonRequest.cs` | arquivo próprio; muda de pasta ou projeto |
| `ChatReleaseRequest` | record | `Api/SipatOnline.Api/Endpoints/ChatEndpoints.cs` | `Modules/Engagement/Endpoints/SipatOnline.Engagement.Endpoints/Chat/ChatReleaseRequest.cs` | arquivo próprio; muda de pasta ou projeto |
| `ChatSendRequest` | record | `Api/SipatOnline.Api/Endpoints/ChatEndpoints.cs` | `Modules/Engagement/Endpoints/SipatOnline.Engagement.Endpoints/Chat/ChatSendRequest.cs` | arquivo próprio; muda de pasta ou projeto |
| `ChatSwitchRequest` | record | `Api/SipatOnline.Api/Endpoints/ChatEndpoints.cs` | `Modules/Engagement/Endpoints/SipatOnline.Engagement.Endpoints/Chat/ChatSwitchRequest.cs` | arquivo próprio; muda de pasta ou projeto |
| `ChatWordsRequest` | record | `Api/SipatOnline.Api/Endpoints/ChatEndpoints.cs` | `Modules/Engagement/Endpoints/SipatOnline.Engagement.Endpoints/Chat/ChatWordsRequest.cs` | arquivo próprio; muda de pasta ou projeto |
| `CommentEndpoints` | class | `Api/SipatOnline.Api/Endpoints/CommentEndpoints.cs` | `Modules/Engagement/Endpoints/SipatOnline.Engagement.Endpoints/Comment/CommentEndpoints.cs` | arquivo fica só com ele; muda de pasta ou projeto |
| `CommentMuteRequest` | record | `Api/SipatOnline.Api/Endpoints/CommentEndpoints.cs` | `Modules/Engagement/Endpoints/SipatOnline.Engagement.Endpoints/Comment/CommentMuteRequest.cs` | arquivo próprio; muda de pasta ou projeto |
| `CommentReportRequest` | record | `Api/SipatOnline.Api/Endpoints/CommentEndpoints.cs` | `Modules/Engagement/Endpoints/SipatOnline.Engagement.Endpoints/Comment/CommentReportRequest.cs` | arquivo próprio; muda de pasta ou projeto |
| `CommentSendRequest` | record | `Api/SipatOnline.Api/Endpoints/CommentEndpoints.cs` | `Modules/Engagement/Endpoints/SipatOnline.Engagement.Endpoints/Comment/CommentSendRequest.cs` | arquivo próprio; muda de pasta ou projeto |
| `VideoLikeRequest` | record | `Api/SipatOnline.Api/Endpoints/CommentEndpoints.cs` | `Modules/Engagement/Endpoints/SipatOnline.Engagement.Endpoints/Comment/VideoLikeRequest.cs` | arquivo próprio; muda de pasta ou projeto |
| `HelpEndpoints` | class | `Api/SipatOnline.Api/Endpoints/HelpEndpoints.cs` | `Modules/Engagement/Endpoints/SipatOnline.Engagement.Endpoints/Help/HelpEndpoints.cs` | arquivo fica só com ele; muda de pasta ou projeto |
| `HelpOrder` | record | `Api/SipatOnline.Api/Endpoints/HelpEndpoints.cs` | `Modules/Engagement/Endpoints/SipatOnline.Engagement.Endpoints/Help/HelpOrder.cs` | arquivo próprio; muda de pasta ou projeto |
| `HelpRead` | record | `Api/SipatOnline.Api/Endpoints/HelpEndpoints.cs` | `Modules/Engagement/Endpoints/SipatOnline.Engagement.Endpoints/Help/HelpRead.cs` | arquivo próprio; muda de pasta ou projeto |
| `HelpText` | record | `Api/SipatOnline.Api/Endpoints/HelpEndpoints.cs` | `Modules/Engagement/Endpoints/SipatOnline.Engagement.Endpoints/Help/HelpText.cs` | arquivo próprio; muda de pasta ou projeto |
| `ChatAdministrationService` | class | `Infrastructure/SipatOnline.Infrastructure/Chat/ChatAdministrationService.cs` | `Modules/Engagement/Application/SipatOnline.Engagement.Application/Chat/ChatAdministrationService.cs` | arquivo fica só com ele; muda de pasta ou projeto; regra vai para casos de uso; banco atrás de porta Store/Queries; prazos fixos para Options (3); mensagens para o catálogo do módulo (5) |
| `ChatBlockedWord` | record | `Infrastructure/SipatOnline.Infrastructure/Chat/ChatAdministrationService.cs` | `Modules/Engagement/Infrastructure/SipatOnline.Engagement.Infrastructure/Chat/ChatBlockedWord.cs` | arquivo próprio; muda de pasta ou projeto |
| `ChatCompanySwitch` | record | `Infrastructure/SipatOnline.Infrastructure/Chat/ChatAdministrationService.cs` | `Modules/Engagement/Infrastructure/SipatOnline.Engagement.Infrastructure/Chat/ChatCompanySwitch.cs` | arquivo próprio; muda de pasta ou projeto |
| `ChatRetentionWorker` | class | `Infrastructure/SipatOnline.Infrastructure/Chat/ChatAdministrationService.cs` | `Modules/Engagement/Infrastructure/SipatOnline.Engagement.Infrastructure/Chat/ChatRetentionWorker.cs` | arquivo próprio; muda de pasta ou projeto |
| `ChatUnitSwitch` | record | `Infrastructure/SipatOnline.Infrastructure/Chat/ChatAdministrationService.cs` | `Modules/Engagement/Infrastructure/SipatOnline.Engagement.Infrastructure/Chat/ChatUnitSwitch.cs` | arquivo próprio; muda de pasta ou projeto |
| `ChatAcceptanceEntity` | class | `Infrastructure/SipatOnline.Infrastructure/Chat/ChatEntities.cs` | `Infrastructure/SipatOnline.Infrastructure/Persistence/Engagement/Chat/ChatAcceptanceEntity.cs` | arquivo próprio; muda de pasta ou projeto |
| `ChatAcceptanceEntityConfiguration` | class | `Infrastructure/SipatOnline.Infrastructure/Chat/ChatEntities.cs` | `Infrastructure/SipatOnline.Infrastructure/Persistence/Engagement/Chat/ChatAcceptanceEntityConfiguration.cs` | arquivo próprio; muda de pasta ou projeto |
| `ChatBlockedWordEntity` | class | `Infrastructure/SipatOnline.Infrastructure/Chat/ChatEntities.cs` | `Infrastructure/SipatOnline.Infrastructure/Persistence/Engagement/Chat/ChatBlockedWordEntity.cs` | arquivo próprio; muda de pasta ou projeto |
| `ChatBlockedWordEntityConfiguration` | class | `Infrastructure/SipatOnline.Infrastructure/Chat/ChatEntities.cs` | `Infrastructure/SipatOnline.Infrastructure/Persistence/Engagement/Chat/ChatBlockedWordEntityConfiguration.cs` | arquivo próprio; muda de pasta ou projeto |
| `ChatMessageEntity` | class | `Infrastructure/SipatOnline.Infrastructure/Chat/ChatEntities.cs` | `Infrastructure/SipatOnline.Infrastructure/Persistence/Engagement/Chat/ChatMessageEntity.cs` | arquivo fica só com ele; arquivo com o nome da classe; muda de pasta ou projeto |
| `ChatMessageEntityConfiguration` | class | `Infrastructure/SipatOnline.Infrastructure/Chat/ChatEntities.cs` | `Infrastructure/SipatOnline.Infrastructure/Persistence/Engagement/Chat/ChatMessageEntityConfiguration.cs` | arquivo próprio; muda de pasta ou projeto |
| `ChatMuteEntity` | class | `Infrastructure/SipatOnline.Infrastructure/Chat/ChatEntities.cs` | `Infrastructure/SipatOnline.Infrastructure/Persistence/Engagement/Chat/ChatMuteEntity.cs` | arquivo próprio; muda de pasta ou projeto |
| `ChatMuteEntityConfiguration` | class | `Infrastructure/SipatOnline.Infrastructure/Chat/ChatEntities.cs` | `Infrastructure/SipatOnline.Infrastructure/Persistence/Engagement/Chat/ChatMuteEntityConfiguration.cs` | arquivo próprio; muda de pasta ou projeto |
| `ChatReadEntity` | class | `Infrastructure/SipatOnline.Infrastructure/Chat/ChatEntities.cs` | `Infrastructure/SipatOnline.Infrastructure/Persistence/Engagement/Chat/ChatReadEntity.cs` | arquivo próprio; muda de pasta ou projeto |
| `ChatReadEntityConfiguration` | class | `Infrastructure/SipatOnline.Infrastructure/Chat/ChatEntities.cs` | `Infrastructure/SipatOnline.Infrastructure/Persistence/Engagement/Chat/ChatReadEntityConfiguration.cs` | arquivo próprio; muda de pasta ou projeto |
| `ChatReportCategory` | class | `Infrastructure/SipatOnline.Infrastructure/Chat/ChatEntities.cs` | `Modules/Engagement/Infrastructure/SipatOnline.Engagement.Infrastructure/Chat/ChatReportCategory.cs` | arquivo próprio; muda de pasta ou projeto |
| `ChatReportEntity` | class | `Infrastructure/SipatOnline.Infrastructure/Chat/ChatEntities.cs` | `Infrastructure/SipatOnline.Infrastructure/Persistence/Engagement/Chat/ChatReportEntity.cs` | arquivo próprio; muda de pasta ou projeto |
| `ChatReportEntityConfiguration` | class | `Infrastructure/SipatOnline.Infrastructure/Chat/ChatEntities.cs` | `Infrastructure/SipatOnline.Infrastructure/Persistence/Engagement/Chat/ChatReportEntityConfiguration.cs` | arquivo próprio; muda de pasta ou projeto |
| `ChatExportEntity` | class | `Infrastructure/SipatOnline.Infrastructure/Chat/ChatExport.cs` | `Infrastructure/SipatOnline.Infrastructure/Persistence/Engagement/Chat/ChatExportEntity.cs` | arquivo fica só com ele; arquivo com o nome da classe; muda de pasta ou projeto; URL para configuração (3); mensagens para o catálogo do módulo (23); filtro de empresa à mão sai com o filtro global (4) |
| `ChatExportEntityConfiguration` | class | `Infrastructure/SipatOnline.Infrastructure/Chat/ChatExport.cs` | `Infrastructure/SipatOnline.Infrastructure/Persistence/Engagement/Chat/ChatExportEntityConfiguration.cs` | arquivo próprio; muda de pasta ou projeto |
| `ChatExportFile` | record | `Infrastructure/SipatOnline.Infrastructure/Chat/ChatExport.cs` | `Modules/Engagement/Infrastructure/SipatOnline.Engagement.Infrastructure/Chat/ChatExportFile.cs` | arquivo próprio; muda de pasta ou projeto |
| `ChatExportLine` | record | `Infrastructure/SipatOnline.Infrastructure/Chat/ChatExport.cs` | `Modules/Engagement/Infrastructure/SipatOnline.Engagement.Infrastructure/Chat/ChatExportLine.cs` | arquivo próprio; muda de pasta ou projeto |
| `ChatExportRequest` | record | `Infrastructure/SipatOnline.Infrastructure/Chat/ChatExport.cs` | `Modules/Engagement/Infrastructure/SipatOnline.Engagement.Infrastructure/Chat/ChatExportRequest.cs` | arquivo próprio; muda de pasta ou projeto |
| `ChatExportService` | class | `Infrastructure/SipatOnline.Infrastructure/Chat/ChatExport.cs` | `Modules/Engagement/Infrastructure/SipatOnline.Engagement.Infrastructure/Chat/ChatExportService.cs` | arquivo próprio; muda de pasta ou projeto |
| `ChatPulse` | class | `Infrastructure/SipatOnline.Infrastructure/Chat/ChatPulse.cs` | `Modules/Engagement/Application/SipatOnline.Engagement.Application/Chat/ChatPulse.cs` | muda de pasta ou projeto; regra vai para casos de uso; banco atrás de porta Store/Queries; prazos fixos para Options (3) |
| `ChatAuditLine` | record | `Infrastructure/SipatOnline.Infrastructure/Chat/ChatService.cs` | `Modules/Engagement/Infrastructure/SipatOnline.Engagement.Infrastructure/Chat/ChatAuditLine.cs` | arquivo próprio; muda de pasta ou projeto |
| `ChatGroup` | record | `Infrastructure/SipatOnline.Infrastructure/Chat/ChatService.cs` | `Modules/Engagement/Infrastructure/SipatOnline.Engagement.Infrastructure/Chat/ChatGroup.cs` | arquivo próprio; muda de pasta ou projeto |
| `ChatMessage` | record | `Infrastructure/SipatOnline.Infrastructure/Chat/ChatService.cs` | `Modules/Engagement/Infrastructure/SipatOnline.Engagement.Infrastructure/Chat/ChatMessage.cs` | arquivo próprio; muda de pasta ou projeto |
| `ChatMuted` | record | `Infrastructure/SipatOnline.Infrastructure/Chat/ChatService.cs` | `Modules/Engagement/Infrastructure/SipatOnline.Engagement.Infrastructure/Chat/ChatMuted.cs` | arquivo próprio; muda de pasta ou projeto |
| `ChatPage` | record | `Infrastructure/SipatOnline.Infrastructure/Chat/ChatService.cs` | `Modules/Engagement/Infrastructure/SipatOnline.Engagement.Infrastructure/Chat/ChatPage.cs` | arquivo próprio; muda de pasta ou projeto |
| `ChatReport` | record | `Infrastructure/SipatOnline.Infrastructure/Chat/ChatService.cs` | `Modules/Engagement/Infrastructure/SipatOnline.Engagement.Infrastructure/Chat/ChatReport.cs` | arquivo próprio; muda de pasta ou projeto |
| `ChatService` | class | `Infrastructure/SipatOnline.Infrastructure/Chat/ChatService.cs` | `Modules/Engagement/Application/SipatOnline.Engagement.Application/Chat/ChatService.cs` | arquivo fica só com ele; muda de pasta ou projeto; regra vai para casos de uso; banco atrás de porta Store/Queries; dividir (506 linhas); prazos fixos para Options (2); mensagens para o catálogo do módulo (17); filtro de empresa à mão sai com o filtro global (8) |
| `ChatState` | record | `Infrastructure/SipatOnline.Infrastructure/Chat/ChatService.cs` | `Modules/Engagement/Infrastructure/SipatOnline.Engagement.Infrastructure/Chat/ChatState.cs` | arquivo próprio; muda de pasta ou projeto |
| `ChatTextGuard` | partial class | `Infrastructure/SipatOnline.Infrastructure/Chat/ChatTextGuard.cs` | `Modules/Engagement/Infrastructure/SipatOnline.Engagement.Infrastructure/Chat/ChatTextGuard.cs` | muda de pasta ou projeto; mensagens para o catálogo do módulo (4) |
| `ChatWordFilter` | class | `Infrastructure/SipatOnline.Infrastructure/Chat/ChatWordFilter.cs` | `Modules/Engagement/Infrastructure/SipatOnline.Engagement.Infrastructure/Chat/ChatWordFilter.cs` | muda de pasta ou projeto |
| `CommentAttention` | record | `Infrastructure/SipatOnline.Infrastructure/Comments/CommentModerationService.cs` | `Modules/Engagement/Infrastructure/SipatOnline.Engagement.Infrastructure/Comments/CommentAttention.cs` | arquivo próprio; muda de pasta ou projeto |
| `CommentContext` | record | `Infrastructure/SipatOnline.Infrastructure/Comments/CommentModerationService.cs` | `Modules/Engagement/Infrastructure/SipatOnline.Engagement.Infrastructure/Comments/CommentContext.cs` | arquivo próprio; muda de pasta ou projeto |
| `CommentCounts` | record | `Infrastructure/SipatOnline.Infrastructure/Comments/CommentModerationService.cs` | `Modules/Engagement/Infrastructure/SipatOnline.Engagement.Infrastructure/Comments/CommentCounts.cs` | arquivo próprio; muda de pasta ou projeto |
| `CommentDesk` | record | `Infrastructure/SipatOnline.Infrastructure/Comments/CommentModerationService.cs` | `Modules/Engagement/Infrastructure/SipatOnline.Engagement.Infrastructure/Comments/CommentDesk.cs` | arquivo próprio; muda de pasta ou projeto |
| `CommentModerationService` | class | `Infrastructure/SipatOnline.Infrastructure/Comments/CommentModerationService.cs` | `Modules/Engagement/Application/SipatOnline.Engagement.Application/Comments/CommentModerationService.cs` | arquivo fica só com ele; muda de pasta ou projeto; regra vai para casos de uso; banco atrás de porta Store/Queries; mensagens para o catálogo do módulo (12); filtro de empresa à mão sai com o filtro global (6) |
| `CommentMuted` | record | `Infrastructure/SipatOnline.Infrastructure/Comments/CommentModerationService.cs` | `Modules/Engagement/Infrastructure/SipatOnline.Engagement.Infrastructure/Comments/CommentMuted.cs` | arquivo próprio; muda de pasta ou projeto |
| `CommentSettings` | record | `Infrastructure/SipatOnline.Infrastructure/Comments/CommentModerationService.cs` | `Modules/Engagement/Infrastructure/SipatOnline.Engagement.Infrastructure/Comments/CommentSettings.cs` | arquivo próprio; muda de pasta ou projeto |
| `CommentTraining` | record | `Infrastructure/SipatOnline.Infrastructure/Comments/CommentModerationService.cs` | `Modules/Engagement/Infrastructure/SipatOnline.Engagement.Infrastructure/Comments/CommentTraining.cs` | arquivo próprio; muda de pasta ou projeto |
| `ModeratedComment` | record | `Infrastructure/SipatOnline.Infrastructure/Comments/CommentModerationService.cs` | `Modules/Engagement/Infrastructure/SipatOnline.Engagement.Infrastructure/Comments/ModeratedComment.cs` | arquivo próprio; muda de pasta ou projeto |
| `CommentAuthor` | record | `Infrastructure/SipatOnline.Infrastructure/Comments/CommentRules.cs` | `Modules/Engagement/Infrastructure/SipatOnline.Engagement.Infrastructure/Comments/CommentAuthor.cs` | arquivo próprio; muda de pasta ou projeto |
| `CommentPlace` | record | `Infrastructure/SipatOnline.Infrastructure/Comments/CommentRules.cs` | `Modules/Engagement/Infrastructure/SipatOnline.Engagement.Infrastructure/Comments/CommentPlace.cs` | arquivo próprio; muda de pasta ou projeto |
| `CommentRetention` | class | `Infrastructure/SipatOnline.Infrastructure/Comments/CommentRules.cs` | `Modules/Engagement/Infrastructure/SipatOnline.Engagement.Infrastructure/Comments/CommentRetention.cs` | arquivo próprio; muda de pasta ou projeto |
| `CommentRules` | class | `Infrastructure/SipatOnline.Infrastructure/Comments/CommentRules.cs` | `Modules/Engagement/Application/SipatOnline.Engagement.Application/Comments/CommentRules.cs` | arquivo fica só com ele; muda de pasta ou projeto; regra vai para casos de uso; banco atrás de porta Store/Queries; prazos fixos para Options (2); mensagens para o catálogo do módulo (10); filtro de empresa à mão sai com o filtro global (2) |
| `CommentViewer` | record | `Infrastructure/SipatOnline.Infrastructure/Comments/CommentRules.cs` | `Modules/Engagement/Infrastructure/SipatOnline.Engagement.Infrastructure/Comments/CommentViewer.cs` | arquivo próprio; muda de pasta ou projeto |
| `CommentLike` | record | `Infrastructure/SipatOnline.Infrastructure/Comments/CommentService.cs` | `Modules/Engagement/Infrastructure/SipatOnline.Engagement.Infrastructure/Comments/CommentLike.cs` | arquivo próprio; muda de pasta ou projeto |
| `CommentService` | class | `Infrastructure/SipatOnline.Infrastructure/Comments/CommentService.cs` | `Modules/Engagement/Application/SipatOnline.Engagement.Application/Comments/CommentService.cs` | arquivo fica só com ele; muda de pasta ou projeto; regra vai para casos de uso; banco atrás de porta Store/Queries; mensagens para o catálogo do módulo (5); filtro de empresa à mão sai com o filtro global (1) |
| `VideoComment` | record | `Infrastructure/SipatOnline.Infrastructure/Comments/CommentService.cs` | `Modules/Engagement/Infrastructure/SipatOnline.Engagement.Infrastructure/Comments/VideoComment.cs` | arquivo próprio; muda de pasta ou projeto |
| `VideoCommentPage` | record | `Infrastructure/SipatOnline.Infrastructure/Comments/CommentService.cs` | `Modules/Engagement/Infrastructure/SipatOnline.Engagement.Infrastructure/Comments/VideoCommentPage.cs` | arquivo próprio; muda de pasta ou projeto |
| `CommentLikeEntity` | class | `Infrastructure/SipatOnline.Infrastructure/Comments/VideoCommentEntities.cs` | `Infrastructure/SipatOnline.Infrastructure/Persistence/Engagement/Comments/CommentLikeEntity.cs` | arquivo próprio; muda de pasta ou projeto |
| `CommentLikeEntityConfiguration` | class | `Infrastructure/SipatOnline.Infrastructure/Comments/VideoCommentEntities.cs` | `Infrastructure/SipatOnline.Infrastructure/Persistence/Engagement/Comments/CommentLikeEntityConfiguration.cs` | arquivo próprio; muda de pasta ou projeto |
| `VideoCommentEntity` | class | `Infrastructure/SipatOnline.Infrastructure/Comments/VideoCommentEntities.cs` | `Infrastructure/SipatOnline.Infrastructure/Persistence/Engagement/Comments/VideoCommentEntity.cs` | arquivo fica só com ele; arquivo com o nome da classe; muda de pasta ou projeto |
| `VideoCommentEntityConfiguration` | class | `Infrastructure/SipatOnline.Infrastructure/Comments/VideoCommentEntities.cs` | `Infrastructure/SipatOnline.Infrastructure/Persistence/Engagement/Comments/VideoCommentEntityConfiguration.cs` | arquivo próprio; muda de pasta ou projeto |
| `VideoCommentReportEntity` | class | `Infrastructure/SipatOnline.Infrastructure/Comments/VideoCommentEntities.cs` | `Infrastructure/SipatOnline.Infrastructure/Persistence/Engagement/Comments/VideoCommentReportEntity.cs` | arquivo próprio; muda de pasta ou projeto |
| `VideoCommentReportEntityConfiguration` | class | `Infrastructure/SipatOnline.Infrastructure/Comments/VideoCommentEntities.cs` | `Infrastructure/SipatOnline.Infrastructure/Persistence/Engagement/Comments/VideoCommentReportEntityConfiguration.cs` | arquivo próprio; muda de pasta ou projeto |
| `VideoLikeAttention` | record | `Infrastructure/SipatOnline.Infrastructure/Comments/VideoLikeReport.cs` | `Modules/Engagement/Infrastructure/SipatOnline.Engagement.Infrastructure/Comments/VideoLikeAttention.cs` | arquivo próprio; muda de pasta ou projeto |
| `VideoLikeCompany` | record | `Infrastructure/SipatOnline.Infrastructure/Comments/VideoLikeReport.cs` | `Modules/Engagement/Infrastructure/SipatOnline.Engagement.Infrastructure/Comments/VideoLikeCompany.cs` | arquivo próprio; muda de pasta ou projeto |
| `VideoLikeConversation` | record | `Infrastructure/SipatOnline.Infrastructure/Comments/VideoLikeReport.cs` | `Modules/Engagement/Infrastructure/SipatOnline.Engagement.Infrastructure/Comments/VideoLikeConversation.cs` | arquivo próprio; muda de pasta ou projeto |
| `VideoLikeDay` | record | `Infrastructure/SipatOnline.Infrastructure/Comments/VideoLikeReport.cs` | `Modules/Engagement/Infrastructure/SipatOnline.Engagement.Infrastructure/Comments/VideoLikeDay.cs` | arquivo próprio; muda de pasta ou projeto |
| `VideoLikeReport` | record | `Infrastructure/SipatOnline.Infrastructure/Comments/VideoLikeReport.cs` | `Modules/Engagement/Infrastructure/SipatOnline.Engagement.Infrastructure/Queries/Comments/VideoLikeReport.cs` | arquivo fica só com ele; muda de pasta ou projeto; vira porta de leitura (Queries) com implementação EF; prazos fixos para Options (1); URL para configuração (1); mensagens para o catálogo do módulo (1); filtro de empresa à mão sai com o filtro global (5) |
| `VideoLikeReportService` | class | `Infrastructure/SipatOnline.Infrastructure/Comments/VideoLikeReport.cs` | `Modules/Engagement/Infrastructure/SipatOnline.Engagement.Infrastructure/Comments/VideoLikeReportService.cs` | arquivo próprio; muda de pasta ou projeto |
| `VideoLikeRow` | record | `Infrastructure/SipatOnline.Infrastructure/Comments/VideoLikeReport.cs` | `Modules/Engagement/Infrastructure/SipatOnline.Engagement.Infrastructure/Comments/VideoLikeRow.cs` | arquivo próprio; muda de pasta ou projeto |
| `VideoLikeThread` | record | `Infrastructure/SipatOnline.Infrastructure/Comments/VideoLikeReport.cs` | `Modules/Engagement/Infrastructure/SipatOnline.Engagement.Infrastructure/Comments/VideoLikeThread.cs` | arquivo próprio; muda de pasta ou projeto |
| `VideoLikeTopComment` | record | `Infrastructure/SipatOnline.Infrastructure/Comments/VideoLikeReport.cs` | `Modules/Engagement/Infrastructure/SipatOnline.Engagement.Infrastructure/Comments/VideoLikeTopComment.cs` | arquivo próprio; muda de pasta ou projeto |
| `VideoLikeWords` | record | `Infrastructure/SipatOnline.Infrastructure/Comments/VideoLikeReport.cs` | `Modules/Engagement/Infrastructure/SipatOnline.Engagement.Infrastructure/Comments/VideoLikeWords.cs` | arquivo próprio; muda de pasta ou projeto |
| `MyVideoReaction` | record | `Infrastructure/SipatOnline.Infrastructure/Comments/VideoLikes.cs` | `Modules/Engagement/Infrastructure/SipatOnline.Engagement.Infrastructure/Comments/MyVideoReaction.cs` | arquivo próprio; muda de pasta ou projeto |
| `VideoLike` | record | `Infrastructure/SipatOnline.Infrastructure/Comments/VideoLikes.cs` | `Modules/Engagement/Infrastructure/SipatOnline.Engagement.Infrastructure/Comments/VideoLike.cs` | arquivo próprio; muda de pasta ou projeto |
| `VideoLikeEntity` | class | `Infrastructure/SipatOnline.Infrastructure/Comments/VideoLikes.cs` | `Infrastructure/SipatOnline.Infrastructure/Persistence/Engagement/Comments/VideoLikeEntity.cs` | arquivo fica só com ele; arquivo com o nome da classe; muda de pasta ou projeto; mensagens para o catálogo do módulo (5); filtro de empresa à mão sai com o filtro global (3) |
| `VideoLikeEntityConfiguration` | class | `Infrastructure/SipatOnline.Infrastructure/Comments/VideoLikes.cs` | `Infrastructure/SipatOnline.Infrastructure/Persistence/Engagement/Comments/VideoLikeEntityConfiguration.cs` | arquivo próprio; muda de pasta ou projeto |
| `VideoLikeService` | class | `Infrastructure/SipatOnline.Infrastructure/Comments/VideoLikes.cs` | `Modules/Engagement/Infrastructure/SipatOnline.Engagement.Infrastructure/Comments/VideoLikeService.cs` | arquivo próprio; muda de pasta ou projeto |
| `HelpCounts` | record | `Infrastructure/SipatOnline.Infrastructure/Help/HelpDeskService.cs` | `Modules/Engagement/Infrastructure/SipatOnline.Engagement.Infrastructure/Help/HelpCounts.cs` | arquivo próprio; muda de pasta ou projeto |
| `HelpDesk` | record | `Infrastructure/SipatOnline.Infrastructure/Help/HelpDeskService.cs` | `Modules/Engagement/Infrastructure/SipatOnline.Engagement.Infrastructure/Help/HelpDesk.cs` | arquivo próprio; muda de pasta ou projeto |
| `HelpDeskService` | class | `Infrastructure/SipatOnline.Infrastructure/Help/HelpDeskService.cs` | `Modules/Engagement/Application/SipatOnline.Engagement.Application/Help/HelpDeskService.cs` | arquivo fica só com ele; muda de pasta ou projeto; regra vai para casos de uso; banco atrás de porta Store/Queries; mensagens para o catálogo do módulo (3); filtro de empresa à mão sai com o filtro global (1) |
| `HelpSupport` | record | `Infrastructure/SipatOnline.Infrastructure/Help/HelpDeskService.cs` | `Modules/Engagement/Infrastructure/SipatOnline.Engagement.Infrastructure/Help/HelpSupport.cs` | arquivo próprio; muda de pasta ou projeto |
| `HelpArticleEntity` | class | `Infrastructure/SipatOnline.Infrastructure/Help/HelpEntities.cs` | `Infrastructure/SipatOnline.Infrastructure/Persistence/Engagement/Help/HelpArticleEntity.cs` | arquivo próprio; muda de pasta ou projeto |
| `HelpArticleEntityConfiguration` | class | `Infrastructure/SipatOnline.Infrastructure/Help/HelpEntities.cs` | `Infrastructure/SipatOnline.Infrastructure/Persistence/Engagement/Help/HelpArticleEntityConfiguration.cs` | arquivo próprio; muda de pasta ou projeto |
| `HelpAudience` | enum | `Infrastructure/SipatOnline.Infrastructure/Help/HelpEntities.cs` | `Modules/Engagement/Infrastructure/SipatOnline.Engagement.Infrastructure/Help/HelpAudience.cs` | arquivo próprio; muda de pasta ou projeto |
| `HelpMessageEntity` | class | `Infrastructure/SipatOnline.Infrastructure/Help/HelpEntities.cs` | `Infrastructure/SipatOnline.Infrastructure/Persistence/Engagement/Help/HelpMessageEntity.cs` | arquivo próprio; muda de pasta ou projeto |
| `HelpMessageEntityConfiguration` | class | `Infrastructure/SipatOnline.Infrastructure/Help/HelpEntities.cs` | `Infrastructure/SipatOnline.Infrastructure/Persistence/Engagement/Help/HelpMessageEntityConfiguration.cs` | arquivo próprio; muda de pasta ou projeto |
| `HelpRequestEntity` | class | `Infrastructure/SipatOnline.Infrastructure/Help/HelpEntities.cs` | `Infrastructure/SipatOnline.Infrastructure/Persistence/Engagement/Help/HelpRequestEntity.cs` | arquivo próprio; muda de pasta ou projeto |
| `HelpRequestEntityConfiguration` | class | `Infrastructure/SipatOnline.Infrastructure/Help/HelpEntities.cs` | `Infrastructure/SipatOnline.Infrastructure/Persistence/Engagement/Help/HelpRequestEntityConfiguration.cs` | arquivo próprio; muda de pasta ou projeto |
| `HelpSide` | enum | `Infrastructure/SipatOnline.Infrastructure/Help/HelpEntities.cs` | `Modules/Engagement/Infrastructure/SipatOnline.Engagement.Infrastructure/Help/HelpSide.cs` | arquivo próprio; muda de pasta ou projeto |
| `HelpStatus` | enum | `Infrastructure/SipatOnline.Infrastructure/Help/HelpEntities.cs` | `Modules/Engagement/Infrastructure/SipatOnline.Engagement.Infrastructure/Help/HelpStatus.cs` | arquivo fica só com ele; arquivo com o nome da classe; muda de pasta ou projeto; mensagens para o catálogo do módulo (3) |
| `HelpSubjects` | class | `Infrastructure/SipatOnline.Infrastructure/Help/HelpEntities.cs` | `Modules/Engagement/Infrastructure/SipatOnline.Engagement.Infrastructure/Help/HelpSubjects.cs` | arquivo próprio; muda de pasta ou projeto |
| `HelpArticle` | record | `Infrastructure/SipatOnline.Infrastructure/Help/HelpFaqService.cs` | `Modules/Engagement/Infrastructure/SipatOnline.Engagement.Infrastructure/Help/HelpArticle.cs` | arquivo próprio; muda de pasta ou projeto |
| `HelpArticleDraft` | record | `Infrastructure/SipatOnline.Infrastructure/Help/HelpFaqService.cs` | `Modules/Engagement/Infrastructure/SipatOnline.Engagement.Infrastructure/Help/HelpArticleDraft.cs` | arquivo próprio; muda de pasta ou projeto |
| `HelpArticleRow` | record | `Infrastructure/SipatOnline.Infrastructure/Help/HelpFaqService.cs` | `Modules/Engagement/Infrastructure/SipatOnline.Engagement.Infrastructure/Help/HelpArticleRow.cs` | arquivo próprio; muda de pasta ou projeto |
| `HelpDemand` | record | `Infrastructure/SipatOnline.Infrastructure/Help/HelpFaqService.cs` | `Modules/Engagement/Infrastructure/SipatOnline.Engagement.Infrastructure/Help/HelpDemand.cs` | arquivo próprio; muda de pasta ou projeto |
| `HelpFaqDesk` | record | `Infrastructure/SipatOnline.Infrastructure/Help/HelpFaqService.cs` | `Modules/Engagement/Infrastructure/SipatOnline.Engagement.Infrastructure/Help/HelpFaqDesk.cs` | arquivo próprio; muda de pasta ou projeto |
| `HelpFaqService` | class | `Infrastructure/SipatOnline.Infrastructure/Help/HelpFaqService.cs` | `Modules/Engagement/Application/SipatOnline.Engagement.Application/Help/HelpFaqService.cs` | arquivo fica só com ele; muda de pasta ou projeto; regra vai para casos de uso; banco atrás de porta Store/Queries; prazos fixos para Options (1); mensagens para o catálogo do módulo (4) |
| `HelpCompany` | record | `Infrastructure/SipatOnline.Infrastructure/Help/HelpOperationService.cs` | `Modules/Engagement/Infrastructure/SipatOnline.Engagement.Infrastructure/Help/HelpCompany.cs` | arquivo próprio; muda de pasta ou projeto |
| `HelpOperationAttention` | record | `Infrastructure/SipatOnline.Infrastructure/Help/HelpOperationService.cs` | `Modules/Engagement/Infrastructure/SipatOnline.Engagement.Infrastructure/Help/HelpOperationAttention.cs` | arquivo próprio; muda de pasta ou projeto |
| `HelpOperationCounts` | record | `Infrastructure/SipatOnline.Infrastructure/Help/HelpOperationService.cs` | `Modules/Engagement/Infrastructure/SipatOnline.Engagement.Infrastructure/Help/HelpOperationCounts.cs` | arquivo próprio; muda de pasta ou projeto |
| `HelpOperationDesk` | record | `Infrastructure/SipatOnline.Infrastructure/Help/HelpOperationService.cs` | `Modules/Engagement/Infrastructure/SipatOnline.Engagement.Infrastructure/Help/HelpOperationDesk.cs` | arquivo próprio; muda de pasta ou projeto |
| `HelpOperationService` | class | `Infrastructure/SipatOnline.Infrastructure/Help/HelpOperationService.cs` | `Modules/Engagement/Application/SipatOnline.Engagement.Application/Help/HelpOperationService.cs` | arquivo fica só com ele; muda de pasta ou projeto; regra vai para casos de uso; banco atrás de porta Store/Queries; mensagens para o catálogo do módulo (1); filtro de empresa à mão sai com o filtro global (2) |
| `ChatHelp` | record | `Infrastructure/SipatOnline.Infrastructure/Help/HelpRules.cs` | `Modules/Engagement/Infrastructure/SipatOnline.Engagement.Infrastructure/Help/ChatHelp.cs` | arquivo próprio; muda de pasta ou projeto |
| `HelpAsk` | record | `Infrastructure/SipatOnline.Infrastructure/Help/HelpRules.cs` | `Modules/Engagement/Infrastructure/SipatOnline.Engagement.Infrastructure/Help/HelpAsk.cs` | arquivo próprio; muda de pasta ou projeto |
| `HelpMessage` | record | `Infrastructure/SipatOnline.Infrastructure/Help/HelpRules.cs` | `Modules/Engagement/Infrastructure/SipatOnline.Engagement.Infrastructure/Help/HelpMessage.cs` | arquivo próprio; muda de pasta ou projeto |
| `HelpReader` | record | `Infrastructure/SipatOnline.Infrastructure/Help/HelpRules.cs` | `Modules/Engagement/Infrastructure/SipatOnline.Engagement.Infrastructure/Help/HelpReader.cs` | arquivo próprio; muda de pasta ou projeto |
| `HelpReference` | record | `Infrastructure/SipatOnline.Infrastructure/Help/HelpRules.cs` | `Modules/Engagement/Infrastructure/SipatOnline.Engagement.Infrastructure/Help/HelpReference.cs` | arquivo próprio; muda de pasta ou projeto |
| `HelpRetention` | class | `Infrastructure/SipatOnline.Infrastructure/Help/HelpRules.cs` | `Modules/Engagement/Infrastructure/SipatOnline.Engagement.Infrastructure/Help/HelpRetention.cs` | arquivo próprio; muda de pasta ou projeto |
| `HelpRow` | record | `Infrastructure/SipatOnline.Infrastructure/Help/HelpRules.cs` | `Modules/Engagement/Infrastructure/SipatOnline.Engagement.Infrastructure/Help/HelpRow.cs` | arquivo próprio; muda de pasta ou projeto |
| `HelpRows` | record | `Infrastructure/SipatOnline.Infrastructure/Help/HelpRules.cs` | `Modules/Engagement/Infrastructure/SipatOnline.Engagement.Infrastructure/Help/HelpRows.cs` | arquivo próprio; muda de pasta ou projeto |
| `HelpRules` | class | `Infrastructure/SipatOnline.Infrastructure/Help/HelpRules.cs` | `Modules/Engagement/Application/SipatOnline.Engagement.Application/Help/HelpRules.cs` | arquivo fica só com ele; muda de pasta ou projeto; regra vai para casos de uso; banco atrás de porta Store/Queries; dividir (448 linhas); prazos fixos para Options (3); mensagens para o catálogo do módulo (13); filtro de empresa à mão sai com o filtro global (5) |
| `HelpThread` | record | `Infrastructure/SipatOnline.Infrastructure/Help/HelpRules.cs` | `Modules/Engagement/Infrastructure/SipatOnline.Engagement.Infrastructure/Help/HelpThread.cs` | arquivo próprio; muda de pasta ou projeto |
| `HelpViewer` | record | `Infrastructure/SipatOnline.Infrastructure/Help/HelpRules.cs` | `Modules/Engagement/Infrastructure/SipatOnline.Engagement.Infrastructure/Help/HelpViewer.cs` | arquivo próprio; muda de pasta ou projeto |
| `HelpHome` | record | `Infrastructure/SipatOnline.Infrastructure/Help/HelpService.cs` | `Modules/Engagement/Infrastructure/SipatOnline.Engagement.Infrastructure/Help/HelpHome.cs` | arquivo próprio; muda de pasta ou projeto |
| `HelpService` | class | `Infrastructure/SipatOnline.Infrastructure/Help/HelpService.cs` | `Modules/Engagement/Application/SipatOnline.Engagement.Application/Help/HelpService.cs` | arquivo fica só com ele; muda de pasta ou projeto; regra vai para casos de uso; banco atrás de porta Store/Queries; mensagens para o catálogo do módulo (2); filtro de empresa à mão sai com o filtro global (1) |

### O que a Fase 3c decidiu diferente da tabela

Dos 129 tipos da tabela, 42 estão no destino previsto, 69 estão em outra pasta e 18 nomes deixaram de existir.

| Tipo | Ficou em | Por quê |
| --- | --- | --- |
| os 11 serviços (`ChatService`, `ChatAdministrationService`, `ChatExportService`, `CommentService`, `CommentModerationService`, `VideoLikeService`, `VideoLikeReportService`, `HelpService`, `HelpDeskService`, `HelpFaqService` e `HelpOperationService`) | deixaram de existir: viraram 61 casos de uso em `Engagement.Application`, nas pastas `Chat`, `Comments` e `Help` | a regra foi para casos de uso, como a tabela pedia |
| `CommentRules` e `HelpRules` | deixaram de existir. Quem pede está em `CommentAccess` e `HelpAccess`, o que pode ser escrito em `CommentWriting` e `HelpWriting`, e os tamanhos em `CommentLimits` e `HelpLimits`, no Domain | cada uma juntava tudo o que os lados tinham em comum, com 8 e 7 dependências |
| os 60 pedidos e respostas (`ChatPage`, `VideoCommentPage`, `HelpThread` e outros) | `Engagement.Application/Chat`, `Comments` e `Help`, não o `Engagement.Infrastructure` | são a entrada e a resposta dos casos de uso |
| `HelpAudience`, `HelpSide`, `HelpStatus` e `HelpSubjects` | `Engagement.Domain/Help/`, não o `Engagement.Infrastructure` | as regras decidem por eles, e as entidades continuam usando |
| `ChatTextGuard`, `ChatWordFilter` e `ChatReportCategory` | `TextGuard`, `WordFilter` e `ReportCategory`, em `Engagement.Domain/Text/` | são regras sem banco, e não são só do chat: os comentários usam as três, e a Ajuda usa a `TextGuard` |
| `ChatPulse` | dividido: o ritmo de quem escreve está em `IWritingPace` (`SharedWritingPace`), sobre o `WritingPace` da Infrastructure comum, e as palavras bloqueadas em `IBlockedWords` (`BlockedWords`) | o ritmo é um só para o chat, os comentários, a Ajuda e a troca de foto e de personagem, que é do Identity (`SharedChangePace`) |
| `ChatRetentionWorker` | deixou de existir: `ChatRetention`, `CommentRetention` e `HelpRetention` dizem o que sai e quando, e o `RetentionWorker`, na Infrastructure comum, roda todas uma vez por dia | o trabalhador antigo conhecia as tabelas de todos os módulos. Agora cada módulo apaga o que é seu ([PR 444](https://github.com/healthfy-app/sipat-online/pull/444)) |
| as rotas dos comentários | `Engagement.Endpoints/Comments/`, não `Comment/` | a pasta tem o nome do assunto, o mesmo do Application e da Infrastructure |
| novos | os quatro lados da Ajuda em `Help/Counters/` (`PersonCounter`, `DeskCounter`, `SupportCounter` e `OperationCounter`, atrás de `IHelpCounter`), a lista de quem foi silenciado em `Mutes/` (`IMuteList`, `EfMuteList` e `MuteRule`), a visita da operação a um grupo (`IVisits`), os catálogos `ChatErrors`, `CommentErrors` e `HelpErrors`, os prazos `ChatOptions`, `CommentOptions`, `HelpOptions` e `BlockedWordOptions`, o registro `EngagementModule` e os contratos `IPersonWritings` (publicado) e `TrainingTraces` (que implementa o do Learning) | os lados da Ajuda leem e respondem o mesmo pedido com regras próprias, e os casos de uso são os mesmos para todos. A lista de silenciados é uma só para o chat e os comentários |

## Fase 3d — Learning

| Tipo | Espécie | Hoje em | Vai para | O que muda |
| --- | --- | --- | --- | --- |
| `CertificateTemplateEndpoints` | class | `Api/SipatOnline.Api/Endpoints/CertificateTemplateEndpoints.cs` | `Modules/Learning/Endpoints/SipatOnline.Learning.Endpoints/CertificateTemplate/CertificateTemplateEndpoints.cs` | arquivo fica só com ele; muda de pasta ou projeto; rota sem banco: chama caso de uso; mensagens para o catálogo do módulo (7) |
| `CertificateTemplateRequest` | record | `Api/SipatOnline.Api/Endpoints/CertificateTemplateEndpoints.cs` | `Modules/Learning/Endpoints/SipatOnline.Learning.Endpoints/CertificateTemplate/CertificateTemplateRequest.cs` | arquivo próprio; muda de pasta ou projeto |
| `CertificateTemplateResponse` | record | `Api/SipatOnline.Api/Endpoints/CertificateTemplateEndpoints.cs` | `Modules/Learning/Endpoints/SipatOnline.Learning.Endpoints/CertificateTemplate/CertificateTemplateResponse.cs` | arquivo próprio; muda de pasta ou projeto |
| `CompanyVideoEndpoints` | partial class | `Api/SipatOnline.Api/Endpoints/CompanyVideoEndpoints.cs` | `Modules/Learning/Endpoints/SipatOnline.Learning.Endpoints/CompanyVideo/CompanyVideoEndpoints.cs` | parte de `PlatformCourseCatalogEndpoints` vira classe própria `CompanyVideoEndpoints`; muda de pasta ou projeto; rota sem banco: chama caso de uso; mensagens para o catálogo do módulo (9); filtro de empresa à mão sai com o filtro global (1) |
| `CompanyVideoResponse` | record | `Api/SipatOnline.Api/Endpoints/CompanyVideoEndpoints.cs` | `Modules/Learning/Endpoints/SipatOnline.Learning.Endpoints/CompanyVideo/CompanyVideoResponse.cs` | arquivo próprio; muda de pasta ou projeto |
| `CompanyVideosResponse` | record | `Api/SipatOnline.Api/Endpoints/CompanyVideoEndpoints.cs` | `Modules/Learning/Endpoints/SipatOnline.Learning.Endpoints/CompanyVideo/CompanyVideosResponse.cs` | arquivo próprio; muda de pasta ou projeto |
| `RenameCompanyVideoRequest` | record | `Api/SipatOnline.Api/Endpoints/CompanyVideoEndpoints.cs` | `Modules/Learning/Endpoints/SipatOnline.Learning.Endpoints/CompanyVideo/RenameCompanyVideoRequest.cs` | arquivo próprio; muda de pasta ou projeto |
| `SetVideoQuotaRequest` | record | `Api/SipatOnline.Api/Endpoints/CompanyVideoEndpoints.cs` | `Modules/Learning/Endpoints/SipatOnline.Learning.Endpoints/CompanyVideo/SetVideoQuotaRequest.cs` | arquivo próprio; muda de pasta ou projeto |
| `CategoryRequest` | record | `Api/SipatOnline.Api/Endpoints/CourseCategoryEndpoints.cs` | `Modules/Learning/Endpoints/SipatOnline.Learning.Endpoints/CourseCategory/CategoryRequest.cs` | arquivo próprio; muda de pasta ou projeto |
| `CourseCategoryEndpoints` | class | `Api/SipatOnline.Api/Endpoints/CourseCategoryEndpoints.cs` | `Modules/Learning/Endpoints/SipatOnline.Learning.Endpoints/CourseCategory/CourseCategoryEndpoints.cs` | arquivo fica só com ele; muda de pasta ou projeto; rota sem banco: chama caso de uso; mensagens para o catálogo do módulo (2) |
| `SetCategoryRequest` | record | `Api/SipatOnline.Api/Endpoints/CourseCategoryEndpoints.cs` | `Modules/Learning/Endpoints/SipatOnline.Learning.Endpoints/CourseCategory/SetCategoryRequest.cs` | arquivo próprio; muda de pasta ou projeto |
| `GameExtrasEndpoints` | partial class | `Api/SipatOnline.Api/Endpoints/GameExtrasEndpoints.cs` | `Modules/Learning/Endpoints/SipatOnline.Learning.Endpoints/GameExtras/GameExtrasEndpoints.cs` | parte de `PlatformCourseCatalogEndpoints` vira classe própria `GameExtrasEndpoints`; muda de pasta ou projeto; rota sem banco: chama caso de uso; mensagens para o catálogo do módulo (2) |
| `GameImageResponse` | record | `Api/SipatOnline.Api/Endpoints/GameExtrasEndpoints.cs` | `Modules/Learning/Endpoints/SipatOnline.Learning.Endpoints/GameExtras/GameImageResponse.cs` | arquivo próprio; muda de pasta ou projeto |
| `GameSubjectsResponse` | record | `Api/SipatOnline.Api/Endpoints/GameExtrasEndpoints.cs` | `Modules/Learning/Endpoints/SipatOnline.Learning.Endpoints/GameExtras/GameSubjectsResponse.cs` | arquivo próprio; muda de pasta ou projeto |
| `SetGameSubjectsRequest` | record | `Api/SipatOnline.Api/Endpoints/GameExtrasEndpoints.cs` | `Modules/Learning/Endpoints/SipatOnline.Learning.Endpoints/GameExtras/SetGameSubjectsRequest.cs` | arquivo próprio; muda de pasta ou projeto |
| `GameRankingEndpoints` | class | `Api/SipatOnline.Api/Endpoints/GameRankingEndpoints.cs` | `Modules/Learning/Endpoints/SipatOnline.Learning.Endpoints/GameRanking/GameRankingEndpoints.cs` | muda de pasta ou projeto |
| `AssignLearningTrackRequest` | record | `Api/SipatOnline.Api/Endpoints/LearningEndpoints.cs` | `Modules/Learning/Endpoints/SipatOnline.Learning.Endpoints/Learning/AssignLearningTrackRequest.cs` | arquivo próprio; muda de pasta ou projeto |
| `CreateLearningLessonRequest` | record | `Api/SipatOnline.Api/Endpoints/LearningEndpoints.cs` | `Modules/Learning/Endpoints/SipatOnline.Learning.Endpoints/Learning/CreateLearningLessonRequest.cs` | arquivo próprio; muda de pasta ou projeto |
| `CreateLearningTrackRequest` | record | `Api/SipatOnline.Api/Endpoints/LearningEndpoints.cs` | `Modules/Learning/Endpoints/SipatOnline.Learning.Endpoints/Learning/CreateLearningTrackRequest.cs` | arquivo próprio; muda de pasta ou projeto |
| `LearningAssignmentResponse` | record | `Api/SipatOnline.Api/Endpoints/LearningEndpoints.cs` | `Modules/Learning/Endpoints/SipatOnline.Learning.Endpoints/Learning/LearningAssignmentResponse.cs` | arquivo próprio; muda de pasta ou projeto |
| `LearningDraftLessonResponse` | record | `Api/SipatOnline.Api/Endpoints/LearningEndpoints.cs` | `Modules/Learning/Endpoints/SipatOnline.Learning.Endpoints/Learning/LearningDraftLessonResponse.cs` | arquivo próprio; muda de pasta ou projeto |
| `LearningEndpoints` | class | `Api/SipatOnline.Api/Endpoints/LearningEndpoints.cs` | `Modules/Learning/Endpoints/SipatOnline.Learning.Endpoints/Learning/LearningEndpoints.cs` | arquivo fica só com ele; muda de pasta ou projeto; dividir (445 linhas) |
| `LearningHomeResponse` | record | `Api/SipatOnline.Api/Endpoints/LearningEndpoints.cs` | `Modules/Learning/Endpoints/SipatOnline.Learning.Endpoints/Learning/LearningHomeResponse.cs` | arquivo próprio; muda de pasta ou projeto |
| `LearningLessonResponse` | record | `Api/SipatOnline.Api/Endpoints/LearningEndpoints.cs` | `Modules/Learning/Endpoints/SipatOnline.Learning.Endpoints/Learning/LearningLessonResponse.cs` | arquivo próprio; muda de pasta ou projeto |
| `LearningProgressResponse` | record | `Api/SipatOnline.Api/Endpoints/LearningEndpoints.cs` | `Modules/Learning/Endpoints/SipatOnline.Learning.Endpoints/Learning/LearningProgressResponse.cs` | arquivo próprio; muda de pasta ou projeto |
| `LearningTrackDraftResponse` | record | `Api/SipatOnline.Api/Endpoints/LearningEndpoints.cs` | `Modules/Learning/Endpoints/SipatOnline.Learning.Endpoints/Learning/LearningTrackDraftResponse.cs` | arquivo próprio; muda de pasta ou projeto |
| `LearningTrackResponse` | record | `Api/SipatOnline.Api/Endpoints/LearningEndpoints.cs` | `Modules/Learning/Endpoints/SipatOnline.Learning.Endpoints/Learning/LearningTrackResponse.cs` | arquivo próprio; muda de pasta ou projeto |
| `LearningTrackRevisionResponse` | record | `Api/SipatOnline.Api/Endpoints/LearningEndpoints.cs` | `Modules/Learning/Endpoints/SipatOnline.Learning.Endpoints/Learning/LearningTrackRevisionResponse.cs` | arquivo próprio; muda de pasta ou projeto |
| `RecordPlaybackRangeRequest` | record | `Api/SipatOnline.Api/Endpoints/LearningEndpoints.cs` | `Modules/Learning/Endpoints/SipatOnline.Learning.Endpoints/Learning/RecordPlaybackRangeRequest.cs` | arquivo próprio; muda de pasta ou projeto |
| `SavePlaybackPositionRequest` | record | `Api/SipatOnline.Api/Endpoints/LearningEndpoints.cs` | `Modules/Learning/Endpoints/SipatOnline.Learning.Endpoints/Learning/SavePlaybackPositionRequest.cs` | arquivo próprio; muda de pasta ou projeto |
| `ActivityOutcomeRequest` | record | `Api/SipatOnline.Api/Endpoints/LearningEngagementEndpoints.cs` | `Modules/Learning/Endpoints/SipatOnline.Learning.Endpoints/LearningEngagement/ActivityOutcomeRequest.cs` | arquivo próprio; muda de pasta ou projeto |
| `ActivityReactionRequest` | record | `Api/SipatOnline.Api/Endpoints/LearningEngagementEndpoints.cs` | `Modules/Learning/Endpoints/SipatOnline.Learning.Endpoints/LearningEngagement/ActivityReactionRequest.cs` | arquivo próprio; muda de pasta ou projeto |
| `LearningEngagementEndpoints` | class | `Api/SipatOnline.Api/Endpoints/LearningEngagementEndpoints.cs` | `Modules/Learning/Endpoints/SipatOnline.Learning.Endpoints/LearningEngagement/LearningEngagementEndpoints.cs` | arquivo fica só com ele; muda de pasta ou projeto; rota sem banco: chama caso de uso; dividir (474 linhas); mensagens para o catálogo do módulo (6); filtro de empresa à mão sai com o filtro global (11) |
| `LessonMediaEndpoints` | class | `Api/SipatOnline.Api/Endpoints/LessonMediaEndpoints.cs` | `Modules/Learning/Endpoints/SipatOnline.Learning.Endpoints/LessonMedia/LessonMediaEndpoints.cs` | muda de pasta ou projeto; prazos fixos para Options (2) |
| `BulkVideoChangeRequest` | record | `Api/SipatOnline.Api/Endpoints/PlatformCourseCatalogEndpoints.cs` | `Modules/Learning/Endpoints/SipatOnline.Learning.Endpoints/PlatformCourseCatalog/BulkVideoChangeRequest.cs` | arquivo próprio; muda de pasta ou projeto |
| `ChunkedUploadRequest` | record | `Api/SipatOnline.Api/Endpoints/PlatformCourseCatalogEndpoints.cs` | `Modules/Learning/Endpoints/SipatOnline.Learning.Endpoints/PlatformCourseCatalog/ChunkedUploadRequest.cs` | arquivo próprio; muda de pasta ou projeto |
| `ChunkedVideoUploadResponse` | record | `Api/SipatOnline.Api/Endpoints/PlatformCourseCatalogEndpoints.cs` | `Modules/Learning/Endpoints/SipatOnline.Learning.Endpoints/PlatformCourseCatalog/ChunkedVideoUploadResponse.cs` | arquivo próprio; muda de pasta ou projeto |
| `CompletePlatformVideoUploadRequest` | record | `Api/SipatOnline.Api/Endpoints/PlatformCourseCatalogEndpoints.cs` | `Modules/Learning/Endpoints/SipatOnline.Learning.Endpoints/PlatformCourseCatalog/CompletePlatformVideoUploadRequest.cs` | arquivo próprio; muda de pasta ou projeto |
| `CourseCategoryResponse` | record | `Api/SipatOnline.Api/Endpoints/PlatformCourseCatalogEndpoints.cs` | `Modules/Learning/Endpoints/SipatOnline.Learning.Endpoints/PlatformCourseCatalog/CourseCategoryResponse.cs` | arquivo próprio; muda de pasta ou projeto |
| `CourseLessonRequest` | record | `Api/SipatOnline.Api/Endpoints/PlatformCourseCatalogEndpoints.cs` | `Modules/Learning/Endpoints/SipatOnline.Learning.Endpoints/PlatformCourseCatalog/CourseLessonRequest.cs` | arquivo próprio; muda de pasta ou projeto |
| `CourseLessonVideoRequest` | record | `Api/SipatOnline.Api/Endpoints/PlatformCourseCatalogEndpoints.cs` | `Modules/Learning/Endpoints/SipatOnline.Learning.Endpoints/PlatformCourseCatalog/CourseLessonVideoRequest.cs` | arquivo próprio; muda de pasta ou projeto |
| `CourseModulePlacementDto` | record | `Api/SipatOnline.Api/Endpoints/PlatformCourseCatalogEndpoints.cs` | `Modules/Learning/Endpoints/SipatOnline.Learning.Endpoints/PlatformCourseCatalog/CourseModulePlacementDto.cs` | arquivo próprio; muda de pasta ou projeto |
| `CreateExternalVideoRequest` | record | `Api/SipatOnline.Api/Endpoints/PlatformCourseCatalogEndpoints.cs` | `Modules/Learning/Endpoints/SipatOnline.Learning.Endpoints/PlatformCourseCatalog/CreateExternalVideoRequest.cs` | arquivo próprio; muda de pasta ou projeto |
| `CreatePlatformCourseRequest` | record | `Api/SipatOnline.Api/Endpoints/PlatformCourseCatalogEndpoints.cs` | `Modules/Learning/Endpoints/SipatOnline.Learning.Endpoints/PlatformCourseCatalog/CreatePlatformCourseRequest.cs` | arquivo próprio; muda de pasta ou projeto |
| `CreateSubjectRequest` | record | `Api/SipatOnline.Api/Endpoints/PlatformCourseCatalogEndpoints.cs` | `Modules/Learning/Endpoints/SipatOnline.Learning.Endpoints/PlatformCourseCatalog/CreateSubjectRequest.cs` | arquivo próprio; muda de pasta ou projeto |
| `DirectVideoUploadResponse` | record | `Api/SipatOnline.Api/Endpoints/PlatformCourseCatalogEndpoints.cs` | `Modules/Learning/Endpoints/SipatOnline.Learning.Endpoints/PlatformCourseCatalog/DirectVideoUploadResponse.cs` | arquivo próprio; muda de pasta ou projeto |
| `GameModuleResponse` | record | `Api/SipatOnline.Api/Endpoints/PlatformCourseCatalogEndpoints.cs` | `Modules/Learning/Endpoints/SipatOnline.Learning.Endpoints/PlatformCourseCatalog/GameModuleResponse.cs` | arquivo próprio; muda de pasta ou projeto |
| `GameQuestionDto` | record | `Api/SipatOnline.Api/Endpoints/PlatformCourseCatalogEndpoints.cs` | `Modules/Learning/Endpoints/SipatOnline.Learning.Endpoints/PlatformCourseCatalog/GameQuestionDto.cs` | arquivo próprio; muda de pasta ou projeto |
| `MultipartVideoUploadResponse` | record | `Api/SipatOnline.Api/Endpoints/PlatformCourseCatalogEndpoints.cs` | `Modules/Learning/Endpoints/SipatOnline.Learning.Endpoints/PlatformCourseCatalog/MultipartVideoUploadResponse.cs` | arquivo próprio; muda de pasta ou projeto |
| `PlanSubjectCourse` | record | `Api/SipatOnline.Api/Endpoints/PlatformCourseCatalogEndpoints.cs` | `Modules/Learning/Endpoints/SipatOnline.Learning.Endpoints/PlatformCourseCatalog/PlanSubjectCourse.cs` | arquivo próprio; muda de pasta ou projeto |
| `PlanSubjectsResponse` | record | `Api/SipatOnline.Api/Endpoints/PlatformCourseCatalogEndpoints.cs` | `Modules/Learning/Endpoints/SipatOnline.Learning.Endpoints/PlatformCourseCatalog/PlanSubjectsResponse.cs` | arquivo próprio; muda de pasta ou projeto |
| `PlatformCourseCatalogEndpoints` | partial class | `Api/SipatOnline.Api/Endpoints/PlatformCourseCatalogEndpoints.cs` | `Modules/Learning/Endpoints/SipatOnline.Learning.Endpoints/PlatformCourseCatalog/PlatformCourseCatalogEndpoints.cs` | arquivo fica só com ele; muda de pasta ou projeto; rota sem banco: chama caso de uso; dividir (1237 linhas); mensagens para o catálogo do módulo (12); filtro de empresa à mão sai com o filtro global (4) |
| `PlatformCourseLessonDto` | record | `Api/SipatOnline.Api/Endpoints/PlatformCourseCatalogEndpoints.cs` | `Modules/Learning/Endpoints/SipatOnline.Learning.Endpoints/PlatformCourseCatalog/PlatformCourseLessonDto.cs` | arquivo próprio; muda de pasta ou projeto |
| `PlatformCourseResponse` | record | `Api/SipatOnline.Api/Endpoints/PlatformCourseCatalogEndpoints.cs` | `Modules/Learning/Endpoints/SipatOnline.Learning.Endpoints/PlatformCourseCatalog/PlatformCourseResponse.cs` | arquivo próprio; muda de pasta ou projeto |
| `PlatformCourseVideoResponse` | record | `Api/SipatOnline.Api/Endpoints/PlatformCourseCatalogEndpoints.cs` | `Modules/Learning/Endpoints/SipatOnline.Learning.Endpoints/PlatformCourseCatalog/PlatformCourseVideoResponse.cs` | arquivo próprio; muda de pasta ou projeto |
| `PlatformLibraryVideoResponse` | record | `Api/SipatOnline.Api/Endpoints/PlatformCourseCatalogEndpoints.cs` | `Modules/Learning/Endpoints/SipatOnline.Learning.Endpoints/PlatformCourseCatalog/PlatformLibraryVideoResponse.cs` | arquivo próprio; muda de pasta ou projeto |
| `ProgramDayDto` | record | `Api/SipatOnline.Api/Endpoints/PlatformCourseCatalogEndpoints.cs` | `Modules/Learning/Endpoints/SipatOnline.Learning.Endpoints/PlatformCourseCatalog/ProgramDayDto.cs` | arquivo próprio; muda de pasta ou projeto |
| `ProgramGamePlaceDto` | record | `Api/SipatOnline.Api/Endpoints/PlatformCourseCatalogEndpoints.cs` | `Modules/Learning/Endpoints/SipatOnline.Learning.Endpoints/PlatformCourseCatalog/ProgramGamePlaceDto.cs` | arquivo próprio; muda de pasta ou projeto |
| `ProgramResponse` | record | `Api/SipatOnline.Api/Endpoints/PlatformCourseCatalogEndpoints.cs` | `Modules/Learning/Endpoints/SipatOnline.Learning.Endpoints/PlatformCourseCatalog/ProgramResponse.cs` | arquivo próprio; muda de pasta ou projeto |
| `SaveGameModuleRequest` | record | `Api/SipatOnline.Api/Endpoints/PlatformCourseCatalogEndpoints.cs` | `Modules/Learning/Endpoints/SipatOnline.Learning.Endpoints/PlatformCourseCatalog/SaveGameModuleRequest.cs` | arquivo próprio; muda de pasta ou projeto |
| `SaveProgramRequest` | record | `Api/SipatOnline.Api/Endpoints/PlatformCourseCatalogEndpoints.cs` | `Modules/Learning/Endpoints/SipatOnline.Learning.Endpoints/PlatformCourseCatalog/SaveProgramRequest.cs` | arquivo próprio; muda de pasta ou projeto |
| `SetCourseModulesRequest` | record | `Api/SipatOnline.Api/Endpoints/PlatformCourseCatalogEndpoints.cs` | `Modules/Learning/Endpoints/SipatOnline.Learning.Endpoints/PlatformCourseCatalog/SetCourseModulesRequest.cs` | arquivo próprio; muda de pasta ou projeto |
| `SetGamesRankingRequest` | record | `Api/SipatOnline.Api/Endpoints/PlatformCourseCatalogEndpoints.cs` | `Modules/Learning/Endpoints/SipatOnline.Learning.Endpoints/PlatformCourseCatalog/SetGamesRankingRequest.cs` | arquivo próprio; muda de pasta ou projeto |
| `SetPlanSubjectsRequest` | record | `Api/SipatOnline.Api/Endpoints/PlatformCourseCatalogEndpoints.cs` | `Modules/Learning/Endpoints/SipatOnline.Learning.Endpoints/PlatformCourseCatalog/SetPlanSubjectsRequest.cs` | arquivo próprio; muda de pasta ou projeto |
| `SetPlatformCourseStructureRequest` | record | `Api/SipatOnline.Api/Endpoints/PlatformCourseCatalogEndpoints.cs` | `Modules/Learning/Endpoints/SipatOnline.Learning.Endpoints/PlatformCourseCatalog/SetPlatformCourseStructureRequest.cs` | arquivo próprio; muda de pasta ou projeto |
| `SetPlatformCourseVideosRequest` | record | `Api/SipatOnline.Api/Endpoints/PlatformCourseCatalogEndpoints.cs` | `Modules/Learning/Endpoints/SipatOnline.Learning.Endpoints/PlatformCourseCatalog/SetPlatformCourseVideosRequest.cs` | arquivo próprio; muda de pasta ou projeto |
| `SetReadySipatRequest` | record | `Api/SipatOnline.Api/Endpoints/PlatformCourseCatalogEndpoints.cs` | `Modules/Learning/Endpoints/SipatOnline.Learning.Endpoints/PlatformCourseCatalog/SetReadySipatRequest.cs` | arquivo próprio; muda de pasta ou projeto |
| `SetSubjectCompanyRequest` | record | `Api/SipatOnline.Api/Endpoints/PlatformCourseCatalogEndpoints.cs` | `Modules/Learning/Endpoints/SipatOnline.Learning.Endpoints/PlatformCourseCatalog/SetSubjectCompanyRequest.cs` | arquivo próprio; muda de pasta ou projeto |
| `SetVideoCheckpointsRequest` | record | `Api/SipatOnline.Api/Endpoints/PlatformCourseCatalogEndpoints.cs` | `Modules/Learning/Endpoints/SipatOnline.Learning.Endpoints/PlatformCourseCatalog/SetVideoCheckpointsRequest.cs` | arquivo próprio; muda de pasta ou projeto |
| `SetVideoSubjectsRequest` | record | `Api/SipatOnline.Api/Endpoints/PlatformCourseCatalogEndpoints.cs` | `Modules/Learning/Endpoints/SipatOnline.Learning.Endpoints/PlatformCourseCatalog/SetVideoSubjectsRequest.cs` | arquivo próprio; muda de pasta ou projeto |
| `SignChunkedUploadPartsRequest` | record | `Api/SipatOnline.Api/Endpoints/PlatformCourseCatalogEndpoints.cs` | `Modules/Learning/Endpoints/SipatOnline.Learning.Endpoints/PlatformCourseCatalog/SignChunkedUploadPartsRequest.cs` | arquivo próprio; muda de pasta ou projeto |
| `SignedUploadPartResponse` | record | `Api/SipatOnline.Api/Endpoints/PlatformCourseCatalogEndpoints.cs` | `Modules/Learning/Endpoints/SipatOnline.Learning.Endpoints/PlatformCourseCatalog/SignedUploadPartResponse.cs` | arquivo próprio; muda de pasta ou projeto |
| `SignedUploadPartsResponse` | record | `Api/SipatOnline.Api/Endpoints/PlatformCourseCatalogEndpoints.cs` | `Modules/Learning/Endpoints/SipatOnline.Learning.Endpoints/PlatformCourseCatalog/SignedUploadPartsResponse.cs` | arquivo próprio; muda de pasta ou projeto |
| `SipatCatalogResponse` | record | `Api/SipatOnline.Api/Endpoints/PlatformCourseCatalogEndpoints.cs` | `Modules/Learning/Endpoints/SipatOnline.Learning.Endpoints/PlatformCourseCatalog/SipatCatalogResponse.cs` | arquivo próprio; muda de pasta ou projeto |
| `StartPlatformVideoUploadRequest` | record | `Api/SipatOnline.Api/Endpoints/PlatformCourseCatalogEndpoints.cs` | `Modules/Learning/Endpoints/SipatOnline.Learning.Endpoints/PlatformCourseCatalog/StartPlatformVideoUploadRequest.cs` | arquivo próprio; muda de pasta ou projeto |
| `StoredUploadPartResponse` | record | `Api/SipatOnline.Api/Endpoints/PlatformCourseCatalogEndpoints.cs` | `Modules/Learning/Endpoints/SipatOnline.Learning.Endpoints/PlatformCourseCatalog/StoredUploadPartResponse.cs` | arquivo próprio; muda de pasta ou projeto |
| `StoredUploadPartsResponse` | record | `Api/SipatOnline.Api/Endpoints/PlatformCourseCatalogEndpoints.cs` | `Modules/Learning/Endpoints/SipatOnline.Learning.Endpoints/PlatformCourseCatalog/StoredUploadPartsResponse.cs` | arquivo próprio; muda de pasta ou projeto |
| `UpdatePlatformCourseRequest` | record | `Api/SipatOnline.Api/Endpoints/PlatformCourseCatalogEndpoints.cs` | `Modules/Learning/Endpoints/SipatOnline.Learning.Endpoints/PlatformCourseCatalog/UpdatePlatformCourseRequest.cs` | arquivo próprio; muda de pasta ou projeto |
| `VideoCheckpointDto` | record | `Api/SipatOnline.Api/Endpoints/PlatformCourseCatalogEndpoints.cs` | `Modules/Learning/Endpoints/SipatOnline.Learning.Endpoints/PlatformCourseCatalog/VideoCheckpointDto.cs` | arquivo próprio; muda de pasta ou projeto |
| `VideoCompaniesResponse` | record | `Api/SipatOnline.Api/Endpoints/PlatformCourseCatalogEndpoints.cs` | `Modules/Learning/Endpoints/SipatOnline.Learning.Endpoints/PlatformCourseCatalog/VideoCompaniesResponse.cs` | arquivo próprio; muda de pasta ou projeto |
| `VideoSubjectResponse` | record | `Api/SipatOnline.Api/Endpoints/PlatformCourseCatalogEndpoints.cs` | `Modules/Learning/Endpoints/SipatOnline.Learning.Endpoints/PlatformCourseCatalog/VideoSubjectResponse.cs` | arquivo próprio; muda de pasta ou projeto |
| `VideoSubjectsResponse` | record | `Api/SipatOnline.Api/Endpoints/PlatformCourseCatalogEndpoints.cs` | `Modules/Learning/Endpoints/SipatOnline.Learning.Endpoints/PlatformCourseCatalog/VideoSubjectsResponse.cs` | arquivo próprio; muda de pasta ou projeto |
| `PlaybackQualityDashboardEndpoints` | class | `Api/SipatOnline.Api/Endpoints/PlaybackQualityDashboardEndpoints.cs` | `Modules/Learning/Endpoints/SipatOnline.Learning.Endpoints/PlaybackQualityDashboard/PlaybackQualityDashboardEndpoints.cs` | muda de pasta ou projeto |
| `ReadyDayDto` | record | `Api/SipatOnline.Api/Endpoints/SipatPlanEndpoints.cs` | `Modules/Learning/Endpoints/SipatOnline.Learning.Endpoints/SipatPlan/ReadyDayDto.cs` | arquivo próprio; muda de pasta ou projeto |
| `ReadyTrainingDto` | record | `Api/SipatOnline.Api/Endpoints/SipatPlanEndpoints.cs` | `Modules/Learning/Endpoints/SipatOnline.Learning.Endpoints/SipatPlan/ReadyTrainingDto.cs` | arquivo próprio; muda de pasta ou projeto |
| `SaveSipatPlanRequest` | record | `Api/SipatOnline.Api/Endpoints/SipatPlanEndpoints.cs` | `Modules/Learning/Endpoints/SipatOnline.Learning.Endpoints/SipatPlan/SaveSipatPlanRequest.cs` | arquivo próprio; muda de pasta ou projeto |
| `SipatPlanEndpoints` | class | `Api/SipatOnline.Api/Endpoints/SipatPlanEndpoints.cs` | `Modules/Learning/Endpoints/SipatOnline.Learning.Endpoints/SipatPlan/SipatPlanEndpoints.cs` | arquivo fica só com ele; muda de pasta ou projeto |
| `TakeReadyTrainingRequest` | record | `Api/SipatOnline.Api/Endpoints/SipatPlanEndpoints.cs` | `Modules/Learning/Endpoints/SipatOnline.Learning.Endpoints/SipatPlan/TakeReadyTrainingRequest.cs` | arquivo próprio; muda de pasta ou projeto |
| `TrainingAudienceEndpoints` | class | `Api/SipatOnline.Api/Endpoints/TrainingAudienceEndpoints.cs` | `Modules/Learning/Endpoints/SipatOnline.Learning.Endpoints/TrainingAudience/TrainingAudienceEndpoints.cs` | arquivo fica só com ele; muda de pasta ou projeto |
| `TrainingAudienceRequest` | record | `Api/SipatOnline.Api/Endpoints/TrainingAudienceEndpoints.cs` | `Modules/Learning/Endpoints/SipatOnline.Learning.Endpoints/TrainingAudience/TrainingAudienceRequest.cs` | arquivo próprio; muda de pasta ou projeto |
| `TrainingAccess` | record | `Api/SipatOnline.Api/Endpoints/TrainingEditorEndpoints.cs` | `Modules/Learning/Endpoints/SipatOnline.Learning.Endpoints/TrainingEditor/TrainingAccess.cs` | arquivo fica só com ele; arquivo com o nome da classe; muda de pasta ou projeto; dividir (366 linhas); mensagens para o catálogo do módulo (13); filtro de empresa à mão sai com o filtro global (4) |
| `TrainingEditorEndpoints` | partial class | `Api/SipatOnline.Api/Endpoints/TrainingEditorEndpoints.cs` | `Modules/Learning/Endpoints/SipatOnline.Learning.Endpoints/TrainingEditor/TrainingEditorEndpoints.cs` | parte de `PlatformCourseCatalogEndpoints` vira classe própria `TrainingEditorEndpoints`; muda de pasta ou projeto; rota sem banco: chama caso de uso |
| `TrainingEditorResponse` | record | `Api/SipatOnline.Api/Endpoints/TrainingEditorEndpoints.cs` | `Modules/Learning/Endpoints/SipatOnline.Learning.Endpoints/TrainingEditor/TrainingEditorResponse.cs` | arquivo próprio; muda de pasta ou projeto |
| `TrainingNeed` | enum | `Api/SipatOnline.Api/Endpoints/TrainingEditorEndpoints.cs` | `Modules/Learning/Endpoints/SipatOnline.Learning.Endpoints/TrainingEditor/TrainingNeed.cs` | arquivo próprio; muda de pasta ou projeto |
| `DisableCaptionsRequest` | record | `Api/SipatOnline.Api/Endpoints/VideoDetailsEndpoints.cs` | `Modules/Learning/Endpoints/SipatOnline.Learning.Endpoints/VideoDetails/DisableCaptionsRequest.cs` | arquivo próprio; muda de pasta ou projeto |
| `DubRequest` | record | `Api/SipatOnline.Api/Endpoints/VideoDetailsEndpoints.cs` | `Modules/Learning/Endpoints/SipatOnline.Learning.Endpoints/VideoDetails/DubRequest.cs` | arquivo próprio; muda de pasta ou projeto |
| `PauseCaptionsRequest` | record | `Api/SipatOnline.Api/Endpoints/VideoDetailsEndpoints.cs` | `Modules/Learning/Endpoints/SipatOnline.Learning.Endpoints/VideoDetails/PauseCaptionsRequest.cs` | arquivo próprio; muda de pasta ou projeto |
| `QueueFrontRequest` | record | `Api/SipatOnline.Api/Endpoints/VideoDetailsEndpoints.cs` | `Modules/Learning/Endpoints/SipatOnline.Learning.Endpoints/VideoDetails/QueueFrontRequest.cs` | arquivo próprio; muda de pasta ou projeto |
| `TranslateCaptionsRequest` | record | `Api/SipatOnline.Api/Endpoints/VideoDetailsEndpoints.cs` | `Modules/Learning/Endpoints/SipatOnline.Learning.Endpoints/VideoDetails/TranslateCaptionsRequest.cs` | arquivo próprio; muda de pasta ou projeto |
| `VideoDetailsEndpoints` | partial class | `Api/SipatOnline.Api/Endpoints/VideoDetailsEndpoints.cs` | `Modules/Learning/Endpoints/SipatOnline.Learning.Endpoints/VideoDetails/VideoDetailsEndpoints.cs` | parte de `PlatformCourseCatalogEndpoints` vira classe própria `VideoDetailsEndpoints`; muda de pasta ou projeto; rota sem banco: chama caso de uso; prazos fixos para Options (1); mensagens para o catálogo do módulo (6) |
| `VideoRelay` | class | `Api/SipatOnline.Api/Endpoints/VideoRelay.cs` | `Modules/Learning/Endpoints/SipatOnline.Learning.Endpoints/Shared/VideoRelay.cs` | muda de pasta ou projeto; mensagens para o catálogo do módulo (1) |
| `CaptionSentence` | record | `Infrastructure/SipatOnline.Infrastructure/Learning/CaptionTranslation.cs` | `Modules/Learning/Infrastructure/SipatOnline.Learning.Infrastructure/CaptionSentence.cs` | arquivo fica só com ele; arquivo com o nome da classe; muda de pasta ou projeto; URL para configuração (1); mensagens para o catálogo do módulo (1) |
| `CaptionSentences` | partial class | `Infrastructure/SipatOnline.Infrastructure/Learning/CaptionTranslation.cs` | `Modules/Learning/Infrastructure/SipatOnline.Learning.Infrastructure/CaptionSentences.cs` | arquivo próprio; muda de pasta ou projeto |
| `ITextTranslator` | interface | `Infrastructure/SipatOnline.Infrastructure/Learning/CaptionTranslation.cs` | `Modules/Learning/Infrastructure/SipatOnline.Learning.Infrastructure/Adapters/ITextTranslator.cs` | arquivo próprio; muda de pasta ou projeto |
| `TranslationFormat` | partial class | `Infrastructure/SipatOnline.Infrastructure/Learning/CaptionTranslation.cs` | `Modules/Learning/Infrastructure/SipatOnline.Learning.Infrastructure/TranslationFormat.cs` | arquivo próprio; muda de pasta ou projeto |
| `WorkersAiTextTranslator` | class | `Infrastructure/SipatOnline.Infrastructure/Learning/CaptionTranslation.cs` | `Modules/Learning/Infrastructure/SipatOnline.Learning.Infrastructure/Adapters/WorkersAiTextTranslator.cs` | arquivo próprio; muda de pasta ou projeto |
| `CatalogVideoCopier` | class | `Infrastructure/SipatOnline.Infrastructure/Learning/CatalogVideoCopier.cs` | `Modules/Learning/Application/SipatOnline.Learning.Application/CatalogVideoCopier.cs` | arquivo fica só com ele; muda de pasta ou projeto; regra vai para casos de uso; banco atrás de porta Store/Queries |
| `CatalogVideoCopyLine` | record | `Infrastructure/SipatOnline.Infrastructure/Learning/CatalogVideoCopier.cs` | `Modules/Learning/Infrastructure/SipatOnline.Learning.Infrastructure/CatalogVideoCopyLine.cs` | arquivo próprio; muda de pasta ou projeto |
| `CatalogVideoCopyStatus` | enum | `Infrastructure/SipatOnline.Infrastructure/Learning/CatalogVideoCopier.cs` | `Modules/Learning/Infrastructure/SipatOnline.Learning.Infrastructure/CatalogVideoCopyStatus.cs` | arquivo próprio; muda de pasta ou projeto |
| `CatalogVideoPlaybackProvider` | class | `Infrastructure/SipatOnline.Infrastructure/Learning/CatalogVideoPlaybackProvider.cs` | `Modules/Learning/Infrastructure/SipatOnline.Learning.Infrastructure/Adapters/CatalogVideoPlaybackProvider.cs` | muda de pasta ou projeto; prazos fixos para Options (2); mensagens para o catálogo do módulo (2) |
| `CertificateArchivePath` | class | `Infrastructure/SipatOnline.Infrastructure/Learning/CertificateArchive.cs` | `Modules/Learning/Infrastructure/SipatOnline.Learning.Infrastructure/CertificateArchivePath.cs` | arquivo fica só com ele; arquivo com o nome da classe; muda de pasta ou projeto; mensagens para o catálogo do módulo (1) |
| `FileCertificateArchive` | class | `Infrastructure/SipatOnline.Infrastructure/Learning/CertificateArchive.cs` | `Modules/Learning/Infrastructure/SipatOnline.Learning.Infrastructure/Adapters/FileCertificateArchive.cs` | arquivo próprio; muda de pasta ou projeto |
| `ICertificateArchive` | interface | `Infrastructure/SipatOnline.Infrastructure/Learning/CertificateArchive.cs` | `Modules/Learning/Infrastructure/SipatOnline.Learning.Infrastructure/ICertificateArchive.cs` | arquivo próprio; muda de pasta ou projeto |
| `R2CertificateArchive` | class | `Infrastructure/SipatOnline.Infrastructure/Learning/CertificateArchive.cs` | `Modules/Learning/Infrastructure/SipatOnline.Learning.Infrastructure/Adapters/R2CertificateArchive.cs` | arquivo próprio; muda de pasta ou projeto |
| `CertificateArchiver` | class | `Infrastructure/SipatOnline.Infrastructure/Learning/CertificateArchiver.cs` | `Modules/Learning/Application/SipatOnline.Learning.Application/CertificateArchiver.cs` | arquivo fica só com ele; muda de pasta ou projeto; regra vai para casos de uso; banco atrás de porta Store/Queries; prazos fixos para Options (1) |
| `CertificateArchiveSignal` | class | `Infrastructure/SipatOnline.Infrastructure/Learning/CertificateArchiver.cs` | `Modules/Learning/Infrastructure/SipatOnline.Learning.Infrastructure/CertificateArchiveSignal.cs` | arquivo próprio; muda de pasta ou projeto |
| `CertificateArchiveWorker` | class | `Infrastructure/SipatOnline.Infrastructure/Learning/CertificateArchiver.cs` | `Modules/Learning/Infrastructure/SipatOnline.Learning.Infrastructure/CertificateArchiveWorker.cs` | arquivo próprio; muda de pasta ou projeto |
| `CertificateFontResolver` | class | `Infrastructure/SipatOnline.Infrastructure/Learning/CertificateFontResolver.cs` | `Modules/Learning/Infrastructure/SipatOnline.Learning.Infrastructure/CertificateFontResolver.cs` | arquivo fica só com ele; muda de pasta ou projeto; mensagens para o catálogo do módulo (3) |
| `PdfAccentGlyphs` | class | `Infrastructure/SipatOnline.Infrastructure/Learning/CertificateFontResolver.cs` | `Modules/Learning/Infrastructure/SipatOnline.Learning.Infrastructure/PdfAccentGlyphs.cs` | arquivo próprio; muda de pasta ou projeto |
| `CertificatePdfRenderer` | class | `Infrastructure/SipatOnline.Infrastructure/Learning/CertificatePdfRenderer.cs` | `Modules/Learning/Infrastructure/SipatOnline.Learning.Infrastructure/Adapters/CertificatePdfRenderer.cs` | muda de pasta ou projeto; mensagens para o catálogo do módulo (7) |
| `CertificateTemplates` | class | `Infrastructure/SipatOnline.Infrastructure/Learning/CertificateTemplates.cs` | `Modules/Learning/Application/SipatOnline.Learning.Application/CertificateTemplates.cs` | muda de pasta ou projeto; regra vai para casos de uso; banco atrás de porta Store/Queries; mensagens para o catálogo do módulo (3) |
| `CourseCategoryEntity` | class | `Infrastructure/SipatOnline.Infrastructure/Learning/CourseCategoryEntity.cs` | `Infrastructure/SipatOnline.Infrastructure/Persistence/Learning/CourseCategoryEntity.cs` | arquivo fica só com ele; muda de pasta ou projeto |
| `CourseCategoryEntityConfiguration` | class | `Infrastructure/SipatOnline.Infrastructure/Learning/CourseCategoryEntity.cs` | `Infrastructure/SipatOnline.Infrastructure/Persistence/Learning/CourseCategoryEntityConfiguration.cs` | arquivo próprio; muda de pasta ou projeto |
| `EfGameModuleStore` | class | `Infrastructure/SipatOnline.Infrastructure/Learning/EfGameModuleStore.cs` | `Modules/Learning/Infrastructure/SipatOnline.Learning.Infrastructure/Persistence/EfGameModuleStore.cs` | muda de pasta ou projeto |
| `EfLearningEngagementStore` | class | `Infrastructure/SipatOnline.Infrastructure/Learning/EfLearningEngagementStore.cs` | `Modules/Learning/Infrastructure/SipatOnline.Learning.Infrastructure/Persistence/EfLearningEngagementStore.cs` | muda de pasta ou projeto; mensagens para o catálogo do módulo (2); filtro de empresa à mão sai com o filtro global (7) |
| `EfLearningStore` | class | `Infrastructure/SipatOnline.Infrastructure/Learning/EfLearningStore.cs` | `Modules/Learning/Infrastructure/SipatOnline.Learning.Infrastructure/Persistence/EfLearningStore.cs` | muda de pasta ou projeto; dividir (831 linhas); URL para configuração (1); mensagens para o catálogo do módulo (1); filtro de empresa à mão sai com o filtro global (13) |
| `EfLessonMediaStore` | class | `Infrastructure/SipatOnline.Infrastructure/Learning/EfLessonMediaStore.cs` | `Modules/Learning/Infrastructure/SipatOnline.Learning.Infrastructure/Persistence/EfLessonMediaStore.cs` | muda de pasta ou projeto |
| `EfPlatformCourseCatalogStore` | class | `Infrastructure/SipatOnline.Infrastructure/Learning/EfPlatformCourseCatalogStore.cs` | `Modules/Learning/Infrastructure/SipatOnline.Learning.Infrastructure/Persistence/EfPlatformCourseCatalogStore.cs` | muda de pasta ou projeto; dividir (711 linhas) |
| `EfPlaybackQualityDashboardStore` | class | `Infrastructure/SipatOnline.Infrastructure/Learning/EfPlaybackQualityDashboardStore.cs` | `Modules/Learning/Infrastructure/SipatOnline.Learning.Infrastructure/Persistence/EfPlaybackQualityDashboardStore.cs` | muda de pasta ou projeto; filtro de empresa à mão sai com o filtro global (3) |
| `EfPlaybackQualityStore` | class | `Infrastructure/SipatOnline.Infrastructure/Learning/EfPlaybackQualityStore.cs` | `Modules/Learning/Infrastructure/SipatOnline.Learning.Infrastructure/Persistence/EfPlaybackQualityStore.cs` | muda de pasta ou projeto; filtro de empresa à mão sai com o filtro global (2) |
| `EfVideoConversionQueue` | class | `Infrastructure/SipatOnline.Infrastructure/Learning/EfVideoConversionQueue.cs` | `Modules/Learning/Infrastructure/SipatOnline.Learning.Infrastructure/Persistence/EfVideoConversionQueue.cs` | muda de pasta ou projeto |
| `FfmpegVideoTranscoder` | class | `Infrastructure/SipatOnline.Infrastructure/Learning/FfmpegVideoTranscoder.cs` | `Modules/Learning/Infrastructure/SipatOnline.Learning.Infrastructure/Adapters/FfmpegVideoTranscoder.cs` | arquivo fica só com ele; muda de pasta ou projeto; dividir (332 linhas); prazos fixos para Options (8); mensagens para o catálogo do módulo (3) |
| `TranscodeResult` | record | `Infrastructure/SipatOnline.Infrastructure/Learning/FfmpegVideoTranscoder.cs` | `Modules/Learning/Infrastructure/SipatOnline.Learning.Infrastructure/Adapters/TranscodeResult.cs` | arquivo próprio; muda de pasta ou projeto |
| `VideoConversionOptions` | class | `Infrastructure/SipatOnline.Infrastructure/Learning/FfmpegVideoTranscoder.cs` | `Modules/Learning/Infrastructure/SipatOnline.Learning.Infrastructure/Adapters/VideoConversionOptions.cs` | arquivo próprio; muda de pasta ou projeto |
| `FilePlatformCourseVideoStorage` | class | `Infrastructure/SipatOnline.Infrastructure/Learning/FilePlatformCourseVideoStorage.cs` | `Modules/Learning/Infrastructure/SipatOnline.Learning.Infrastructure/Adapters/FilePlatformCourseVideoStorage.cs` | arquivo fica só com ele; muda de pasta ou projeto; dividir (320 linhas); mensagens para o catálogo do módulo (6) |
| `StretchStream` | class | `Infrastructure/SipatOnline.Infrastructure/Learning/FilePlatformCourseVideoStorage.cs` | `Modules/Learning/Infrastructure/SipatOnline.Learning.Infrastructure/Adapters/StretchStream.cs` | arquivo próprio; muda de pasta ou projeto |
| `GameMetric` | record | `Infrastructure/SipatOnline.Infrastructure/Learning/GameRanking.cs` | `Modules/Learning/Infrastructure/SipatOnline.Learning.Infrastructure/GameMetric.cs` | arquivo próprio; muda de pasta ou projeto |
| `GameRankingService` | class | `Infrastructure/SipatOnline.Infrastructure/Learning/GameRanking.cs` | `Modules/Learning/Infrastructure/SipatOnline.Learning.Infrastructure/GameRankingService.cs` | arquivo próprio; muda de pasta ou projeto |
| `LibraryGameMetric` | record | `Infrastructure/SipatOnline.Infrastructure/Learning/GameRanking.cs` | `Modules/Learning/Infrastructure/SipatOnline.Learning.Infrastructure/LibraryGameMetric.cs` | arquivo próprio; muda de pasta ou projeto |
| `QuestionMetric` | record | `Infrastructure/SipatOnline.Infrastructure/Learning/GameRanking.cs` | `Modules/Learning/Infrastructure/SipatOnline.Learning.Infrastructure/QuestionMetric.cs` | arquivo próprio; muda de pasta ou projeto |
| `QuestionOptionMetric` | record | `Infrastructure/SipatOnline.Infrastructure/Learning/GameRanking.cs` | `Modules/Learning/Infrastructure/SipatOnline.Learning.Infrastructure/QuestionOptionMetric.cs` | arquivo próprio; muda de pasta ou projeto |
| `RankedGroup` | record | `Infrastructure/SipatOnline.Infrastructure/Learning/GameRanking.cs` | `Modules/Learning/Infrastructure/SipatOnline.Learning.Infrastructure/RankedGroup.cs` | arquivo próprio; muda de pasta ou projeto |
| `RankedPlayer` | record | `Infrastructure/SipatOnline.Infrastructure/Learning/GameRanking.cs` | `Modules/Learning/Infrastructure/SipatOnline.Learning.Infrastructure/RankedPlayer.cs` | arquivo próprio; muda de pasta ou projeto |
| `RankingBoard` | record | `Infrastructure/SipatOnline.Infrastructure/Learning/GameRanking.cs` | `Modules/Learning/Infrastructure/SipatOnline.Learning.Infrastructure/RankingBoard.cs` | arquivo próprio; muda de pasta ou projeto |
| `RankingPlayer` | record | `Infrastructure/SipatOnline.Infrastructure/Learning/GameRanking.cs` | `Modules/Learning/Infrastructure/SipatOnline.Learning.Infrastructure/RankingPlayer.cs` | arquivo próprio; muda de pasta ou projeto |
| `RankingSettings` | record | `Infrastructure/SipatOnline.Infrastructure/Learning/GameRanking.cs` | `Modules/Learning/Application/SipatOnline.Learning.Application/RankingSettings.cs` | arquivo fica só com ele; arquivo com o nome da classe; muda de pasta ou projeto; regra vai para casos de uso; banco atrás de porta Store/Queries; prazos fixos para Options (1); filtro de empresa à mão sai com o filtro global (9) |
| `FileVideoSourceStore` | class | `Infrastructure/SipatOnline.Infrastructure/Learning/IVideoSourceStore.cs` | `Modules/Learning/Infrastructure/SipatOnline.Learning.Infrastructure/Adapters/FileVideoSourceStore.cs` | arquivo próprio; muda de pasta ou projeto |
| `IVideoSourceStore` | interface | `Infrastructure/SipatOnline.Infrastructure/Learning/IVideoSourceStore.cs` | `Modules/Learning/Infrastructure/SipatOnline.Learning.Infrastructure/IVideoSourceStore.cs` | arquivo fica só com ele; muda de pasta ou projeto; mensagens para o catálogo do módulo (1) |
| `R2VideoSourceStore` | class | `Infrastructure/SipatOnline.Infrastructure/Learning/IVideoSourceStore.cs` | `Modules/Learning/Infrastructure/SipatOnline.Learning.Infrastructure/Adapters/R2VideoSourceStore.cs` | arquivo próprio; muda de pasta ou projeto |
| `AssignmentSync` | record | `Infrastructure/SipatOnline.Infrastructure/Learning/LearningDistributionService.cs` | `Modules/Learning/Infrastructure/SipatOnline.Learning.Infrastructure/AssignmentSync.cs` | arquivo próprio; muda de pasta ou projeto |
| `CompanyLearningCatalog` | record | `Infrastructure/SipatOnline.Infrastructure/Learning/LearningDistributionService.cs` | `Modules/Learning/Infrastructure/SipatOnline.Learning.Infrastructure/CompanyLearningCatalog.cs` | arquivo próprio; muda de pasta ou projeto |
| `DistributionCourse` | record | `Infrastructure/SipatOnline.Infrastructure/Learning/LearningDistributionService.cs` | `Modules/Learning/Infrastructure/SipatOnline.Learning.Infrastructure/DistributionCourse.cs` | arquivo próprio; muda de pasta ou projeto |
| `DistributionEvent` | record | `Infrastructure/SipatOnline.Infrastructure/Learning/LearningDistributionService.cs` | `Modules/Learning/Infrastructure/SipatOnline.Learning.Infrastructure/DistributionEvent.cs` | arquivo próprio; muda de pasta ou projeto |
| `LearningDistributionService` | class | `Infrastructure/SipatOnline.Infrastructure/Learning/LearningDistributionService.cs` | `Modules/Learning/Application/SipatOnline.Learning.Application/LearningDistributionService.cs` | arquivo fica só com ele; muda de pasta ou projeto; regra vai para casos de uso; banco atrás de porta Store/Queries; dividir (869 linhas); mensagens para o catálogo do módulo (8); filtro de empresa à mão sai com o filtro global (16) |
| `PlacementBefore` | record | `Infrastructure/SipatOnline.Infrastructure/Learning/LearningDistributionService.cs` | `Modules/Learning/Infrastructure/SipatOnline.Learning.Infrastructure/PlacementBefore.cs` | arquivo próprio; muda de pasta ou projeto |
| `ProgramApplication` | record | `Infrastructure/SipatOnline.Infrastructure/Learning/LearningDistributionService.cs` | `Modules/Learning/Infrastructure/SipatOnline.Learning.Infrastructure/ProgramApplication.cs` | arquivo próprio; muda de pasta ou projeto |
| `CertificateTemplateConfiguration` | class | `Infrastructure/SipatOnline.Infrastructure/Learning/LearningEngagementEntities.cs` | `Infrastructure/SipatOnline.Infrastructure/Persistence/Learning/CertificateTemplateConfiguration.cs` | arquivo próprio; muda de pasta ou projeto |
| `CertificateTemplateEntity` | class | `Infrastructure/SipatOnline.Infrastructure/Learning/LearningEngagementEntities.cs` | `Infrastructure/SipatOnline.Infrastructure/Persistence/Learning/CertificateTemplateEntity.cs` | arquivo próprio; muda de pasta ou projeto |
| `GameQuestionAnswerConfiguration` | class | `Infrastructure/SipatOnline.Infrastructure/Learning/LearningEngagementEntities.cs` | `Infrastructure/SipatOnline.Infrastructure/Persistence/Learning/GameQuestionAnswerConfiguration.cs` | arquivo próprio; muda de pasta ou projeto |
| `GameQuestionAnswerEntity` | class | `Infrastructure/SipatOnline.Infrastructure/Learning/LearningEngagementEntities.cs` | `Infrastructure/SipatOnline.Infrastructure/Persistence/Learning/GameQuestionAnswerEntity.cs` | arquivo próprio; muda de pasta ou projeto |
| `LearningActivityOutcomeConfiguration` | class | `Infrastructure/SipatOnline.Infrastructure/Learning/LearningEngagementEntities.cs` | `Infrastructure/SipatOnline.Infrastructure/Persistence/Learning/LearningActivityOutcomeConfiguration.cs` | arquivo próprio; muda de pasta ou projeto |
| `LearningActivityOutcomeEntity` | class | `Infrastructure/SipatOnline.Infrastructure/Learning/LearningEngagementEntities.cs` | `Infrastructure/SipatOnline.Infrastructure/Persistence/Learning/LearningActivityOutcomeEntity.cs` | arquivo próprio; muda de pasta ou projeto |
| `LearningContentSnapshot` | record | `Infrastructure/SipatOnline.Infrastructure/Learning/LearningEngagementEntities.cs` | `Modules/Learning/Infrastructure/SipatOnline.Learning.Infrastructure/LearningContentSnapshot.cs` | arquivo fica só com ele; arquivo com o nome da classe; muda de pasta ou projeto |
| `LearningContentSnapshotConfiguration` | class | `Infrastructure/SipatOnline.Infrastructure/Learning/LearningEngagementEntities.cs` | `Infrastructure/SipatOnline.Infrastructure/Persistence/Learning/LearningContentSnapshotConfiguration.cs` | arquivo próprio; muda de pasta ou projeto |
| `LearningContentSnapshotEntity` | class | `Infrastructure/SipatOnline.Infrastructure/Learning/LearningEngagementEntities.cs` | `Infrastructure/SipatOnline.Infrastructure/Persistence/Learning/LearningContentSnapshotEntity.cs` | arquivo próprio; muda de pasta ou projeto |
| `ParticipationCertificateConfiguration` | class | `Infrastructure/SipatOnline.Infrastructure/Learning/LearningEngagementEntities.cs` | `Infrastructure/SipatOnline.Infrastructure/Persistence/Learning/ParticipationCertificateConfiguration.cs` | arquivo próprio; muda de pasta ou projeto |
| `ParticipationCertificateEntity` | class | `Infrastructure/SipatOnline.Infrastructure/Learning/LearningEngagementEntities.cs` | `Infrastructure/SipatOnline.Infrastructure/Persistence/Learning/ParticipationCertificateEntity.cs` | arquivo próprio; muda de pasta ou projeto |
| `SnapshotVideo` | record | `Infrastructure/SipatOnline.Infrastructure/Learning/LearningEngagementEntities.cs` | `Modules/Learning/Infrastructure/SipatOnline.Learning.Infrastructure/SnapshotVideo.cs` | arquivo próprio; muda de pasta ou projeto |
| `LearningAssignmentEntity` | class | `Infrastructure/SipatOnline.Infrastructure/Learning/LearningEntities.cs` | `Infrastructure/SipatOnline.Infrastructure/Persistence/Learning/LearningAssignmentEntity.cs` | arquivo próprio; muda de pasta ou projeto |
| `LearningLessonEntity` | class | `Infrastructure/SipatOnline.Infrastructure/Learning/LearningEntities.cs` | `Infrastructure/SipatOnline.Infrastructure/Persistence/Learning/LearningLessonEntity.cs` | arquivo próprio; muda de pasta ou projeto |
| `LearningProgressEntity` | class | `Infrastructure/SipatOnline.Infrastructure/Learning/LearningEntities.cs` | `Infrastructure/SipatOnline.Infrastructure/Persistence/Learning/LearningProgressEntity.cs` | arquivo próprio; muda de pasta ou projeto |
| `LearningTrackEntity` | class | `Infrastructure/SipatOnline.Infrastructure/Learning/LearningEntities.cs` | `Infrastructure/SipatOnline.Infrastructure/Persistence/Learning/LearningTrackEntity.cs` | arquivo fica só com ele; arquivo com o nome da classe; muda de pasta ou projeto |
| `LearningTrackRevisionEntity` | class | `Infrastructure/SipatOnline.Infrastructure/Learning/LearningEntities.cs` | `Infrastructure/SipatOnline.Infrastructure/Persistence/Learning/LearningTrackRevisionEntity.cs` | arquivo próprio; muda de pasta ou projeto |
| `LearningAssignmentEntityConfiguration` | class | `Infrastructure/SipatOnline.Infrastructure/Learning/LearningEntityConfigurations.cs` | `Infrastructure/SipatOnline.Infrastructure/Persistence/Learning/LearningAssignmentEntityConfiguration.cs` | arquivo próprio; muda de pasta ou projeto |
| `LearningLessonEntityConfiguration` | class | `Infrastructure/SipatOnline.Infrastructure/Learning/LearningEntityConfigurations.cs` | `Infrastructure/SipatOnline.Infrastructure/Persistence/Learning/LearningLessonEntityConfiguration.cs` | arquivo próprio; muda de pasta ou projeto |
| `LearningProgressEntityConfiguration` | class | `Infrastructure/SipatOnline.Infrastructure/Learning/LearningEntityConfigurations.cs` | `Infrastructure/SipatOnline.Infrastructure/Persistence/Learning/LearningProgressEntityConfiguration.cs` | arquivo próprio; muda de pasta ou projeto |
| `LearningTrackEntityConfiguration` | class | `Infrastructure/SipatOnline.Infrastructure/Learning/LearningEntityConfigurations.cs` | `Infrastructure/SipatOnline.Infrastructure/Persistence/Learning/LearningTrackEntityConfiguration.cs` | arquivo fica só com ele; arquivo com o nome da classe; muda de pasta ou projeto |
| `LearningTrackRevisionEntityConfiguration` | class | `Infrastructure/SipatOnline.Infrastructure/Learning/LearningEntityConfigurations.cs` | `Infrastructure/SipatOnline.Infrastructure/Persistence/Learning/LearningTrackRevisionEntityConfiguration.cs` | arquivo próprio; muda de pasta ou projeto |
| `LearningProgressOptions` | class | `Infrastructure/SipatOnline.Infrastructure/Learning/LearningProgressOptions.cs` | `Modules/Learning/Infrastructure/SipatOnline.Learning.Infrastructure/Options/LearningProgressOptions.cs` | muda de pasta ou projeto |
| `NoDirectVideoUploadStore` | class | `Infrastructure/SipatOnline.Infrastructure/Learning/NoDirectVideoUploadStore.cs` | `Modules/Learning/Infrastructure/SipatOnline.Learning.Infrastructure/NoDirectVideoUploadStore.cs` | muda de pasta ou projeto |
| `GameModuleEntity` | class | `Infrastructure/SipatOnline.Infrastructure/Learning/PlatformCourseEntity.cs` | `Infrastructure/SipatOnline.Infrastructure/Persistence/Learning/GameModuleEntity.cs` | arquivo próprio; muda de pasta ou projeto |
| `PlatformCourseCoverEntity` | class | `Infrastructure/SipatOnline.Infrastructure/Learning/PlatformCourseEntity.cs` | `Infrastructure/SipatOnline.Infrastructure/Persistence/Learning/PlatformCourseCoverEntity.cs` | arquivo próprio; muda de pasta ou projeto |
| `PlatformCourseEntity` | class | `Infrastructure/SipatOnline.Infrastructure/Learning/PlatformCourseEntity.cs` | `Infrastructure/SipatOnline.Infrastructure/Persistence/Learning/PlatformCourseEntity.cs` | arquivo fica só com ele; muda de pasta ou projeto; mensagens para o catálogo do módulo (1) |
| `PlatformCourseLessonEntity` | class | `Infrastructure/SipatOnline.Infrastructure/Learning/PlatformCourseEntity.cs` | `Infrastructure/SipatOnline.Infrastructure/Persistence/Learning/PlatformCourseLessonEntity.cs` | arquivo próprio; muda de pasta ou projeto |
| `PlatformCourseModuleLinkEntity` | class | `Infrastructure/SipatOnline.Infrastructure/Learning/PlatformCourseEntity.cs` | `Infrastructure/SipatOnline.Infrastructure/Persistence/Learning/PlatformCourseModuleLinkEntity.cs` | arquivo próprio; muda de pasta ou projeto |
| `PlatformCourseVideoEntity` | class | `Infrastructure/SipatOnline.Infrastructure/Learning/PlatformCourseEntity.cs` | `Infrastructure/SipatOnline.Infrastructure/Persistence/Learning/PlatformCourseVideoEntity.cs` | arquivo próprio; muda de pasta ou projeto |
| `PlatformCourseVideoLinkEntity` | class | `Infrastructure/SipatOnline.Infrastructure/Learning/PlatformCourseEntity.cs` | `Infrastructure/SipatOnline.Infrastructure/Persistence/Learning/PlatformCourseVideoLinkEntity.cs` | arquivo próprio; muda de pasta ou projeto |
| `PlatformVideoCheckpointEntity` | class | `Infrastructure/SipatOnline.Infrastructure/Learning/PlatformCourseEntity.cs` | `Infrastructure/SipatOnline.Infrastructure/Persistence/Learning/PlatformVideoCheckpointEntity.cs` | arquivo próprio; muda de pasta ou projeto |
| `PlatformVideoThumbnailEntity` | class | `Infrastructure/SipatOnline.Infrastructure/Learning/PlatformCourseEntity.cs` | `Infrastructure/SipatOnline.Infrastructure/Persistence/Learning/PlatformVideoThumbnailEntity.cs` | arquivo próprio; muda de pasta ou projeto |
| `GameModuleEntityConfiguration` | class | `Infrastructure/SipatOnline.Infrastructure/Learning/PlatformCourseEntityConfiguration.cs` | `Infrastructure/SipatOnline.Infrastructure/Persistence/Learning/GameModuleEntityConfiguration.cs` | arquivo próprio; muda de pasta ou projeto |
| `PlatformCourseCoverEntityConfiguration` | class | `Infrastructure/SipatOnline.Infrastructure/Learning/PlatformCourseEntityConfiguration.cs` | `Infrastructure/SipatOnline.Infrastructure/Persistence/Learning/PlatformCourseCoverEntityConfiguration.cs` | arquivo próprio; muda de pasta ou projeto |
| `PlatformCourseEntityConfiguration` | class | `Infrastructure/SipatOnline.Infrastructure/Learning/PlatformCourseEntityConfiguration.cs` | `Infrastructure/SipatOnline.Infrastructure/Persistence/Learning/PlatformCourseEntityConfiguration.cs` | arquivo fica só com ele; muda de pasta ou projeto |
| `PlatformCourseLessonEntityConfiguration` | class | `Infrastructure/SipatOnline.Infrastructure/Learning/PlatformCourseEntityConfiguration.cs` | `Infrastructure/SipatOnline.Infrastructure/Persistence/Learning/PlatformCourseLessonEntityConfiguration.cs` | arquivo próprio; muda de pasta ou projeto |
| `PlatformCourseModuleLinkEntityConfiguration` | class | `Infrastructure/SipatOnline.Infrastructure/Learning/PlatformCourseEntityConfiguration.cs` | `Infrastructure/SipatOnline.Infrastructure/Persistence/Learning/PlatformCourseModuleLinkEntityConfiguration.cs` | arquivo próprio; muda de pasta ou projeto |
| `PlatformCourseVideoEntityConfiguration` | class | `Infrastructure/SipatOnline.Infrastructure/Learning/PlatformCourseEntityConfiguration.cs` | `Infrastructure/SipatOnline.Infrastructure/Persistence/Learning/PlatformCourseVideoEntityConfiguration.cs` | arquivo próprio; muda de pasta ou projeto |
| `PlatformCourseVideoLinkEntityConfiguration` | class | `Infrastructure/SipatOnline.Infrastructure/Learning/PlatformCourseEntityConfiguration.cs` | `Infrastructure/SipatOnline.Infrastructure/Persistence/Learning/PlatformCourseVideoLinkEntityConfiguration.cs` | arquivo próprio; muda de pasta ou projeto |
| `PlatformVideoCheckpointEntityConfiguration` | class | `Infrastructure/SipatOnline.Infrastructure/Learning/PlatformCourseEntityConfiguration.cs` | `Infrastructure/SipatOnline.Infrastructure/Persistence/Learning/PlatformVideoCheckpointEntityConfiguration.cs` | arquivo próprio; muda de pasta ou projeto |
| `PlatformVideoThumbnailEntityConfiguration` | class | `Infrastructure/SipatOnline.Infrastructure/Learning/PlatformCourseEntityConfiguration.cs` | `Infrastructure/SipatOnline.Infrastructure/Persistence/Learning/PlatformVideoThumbnailEntityConfiguration.cs` | arquivo próprio; muda de pasta ou projeto |
| `PlaybackGrantEntity` | class | `Infrastructure/SipatOnline.Infrastructure/Learning/PlaybackGrantEntity.cs` | `Infrastructure/SipatOnline.Infrastructure/Persistence/Learning/PlaybackGrantEntity.cs` | arquivo fica só com ele; muda de pasta ou projeto |
| `PlaybackGrantEntityConfiguration` | class | `Infrastructure/SipatOnline.Infrastructure/Learning/PlaybackGrantEntity.cs` | `Infrastructure/SipatOnline.Infrastructure/Persistence/Learning/PlaybackGrantEntityConfiguration.cs` | arquivo próprio; muda de pasta ou projeto |
| `PlaybackQualityPdfRenderer` | class | `Infrastructure/SipatOnline.Infrastructure/Learning/PlaybackQualityPdfRenderer.cs` | `Modules/Learning/Infrastructure/SipatOnline.Learning.Infrastructure/Adapters/PlaybackQualityPdfRenderer.cs` | muda de pasta ou projeto; mensagens para o catálogo do módulo (7) |
| `PlaybackQualitySessionEntity` | class | `Infrastructure/SipatOnline.Infrastructure/Learning/PlaybackQualitySessionEntity.cs` | `Infrastructure/SipatOnline.Infrastructure/Persistence/Learning/PlaybackQualitySessionEntity.cs` | arquivo fica só com ele; muda de pasta ou projeto |
| `PlaybackQualitySessionEntityConfiguration` | class | `Infrastructure/SipatOnline.Infrastructure/Learning/PlaybackQualitySessionEntity.cs` | `Infrastructure/SipatOnline.Infrastructure/Persistence/Learning/PlaybackQualitySessionEntityConfiguration.cs` | arquivo próprio; muda de pasta ou projeto |
| `R2DirectVideoUploadStore` | class | `Infrastructure/SipatOnline.Infrastructure/Learning/R2DirectVideoUploadStore.cs` | `Modules/Learning/Infrastructure/SipatOnline.Learning.Infrastructure/Adapters/R2DirectVideoUploadStore.cs` | muda de pasta ou projeto |
| `R2PlatformCourseVideoStorage` | class | `Infrastructure/SipatOnline.Infrastructure/Learning/R2PlatformCourseVideoStorage.cs` | `Modules/Learning/Infrastructure/SipatOnline.Learning.Infrastructure/Adapters/R2PlatformCourseVideoStorage.cs` | arquivo fica só com ele; muda de pasta ou projeto; dividir (379 linhas); mensagens para o catálogo do módulo (4) |
| `StagedVideoUpload` | class | `Infrastructure/SipatOnline.Infrastructure/Learning/R2PlatformCourseVideoStorage.cs` | `Modules/Learning/Infrastructure/SipatOnline.Learning.Infrastructure/Adapters/StagedVideoUpload.cs` | arquivo próprio; muda de pasta ou projeto |
| `VideoUploadValidation` | class | `Infrastructure/SipatOnline.Infrastructure/Learning/R2PlatformCourseVideoStorage.cs` | `Modules/Learning/Infrastructure/SipatOnline.Learning.Infrastructure/Adapters/VideoUploadValidation.cs` | arquivo próprio; muda de pasta ou projeto |
| `R2StorageOptions` | class | `Infrastructure/SipatOnline.Infrastructure/Learning/R2StorageOptions.cs` | `Modules/Learning/Infrastructure/SipatOnline.Learning.Infrastructure/Adapters/R2StorageOptions.cs` | muda de pasta ou projeto |
| `SignedVideoUrl` | class | `Infrastructure/SipatOnline.Infrastructure/Learning/SignedVideoUrl.cs` | `Modules/Learning/Infrastructure/SipatOnline.Learning.Infrastructure/SignedVideoUrl.cs` | muda de pasta ou projeto; mensagens para o catálogo do módulo (1) |
| `VLibrasGlossTranslator` | partial class | `Infrastructure/SipatOnline.Infrastructure/Learning/SignLanguage.cs` | `Modules/Learning/Infrastructure/SipatOnline.Learning.Infrastructure/Adapters/VLibrasGlossTranslator.cs` | arquivo com o nome da classe; muda de pasta ou projeto; prazos fixos para Options (1); mensagens para o catálogo do módulo (1) |
| `ReadyTraining` | record | `Infrastructure/SipatOnline.Infrastructure/Learning/SipatPlanService.cs` | `Modules/Learning/Infrastructure/SipatOnline.Learning.Infrastructure/ReadyTraining.cs` | arquivo próprio; muda de pasta ou projeto |
| `SipatPlanService` | class | `Infrastructure/SipatOnline.Infrastructure/Learning/SipatPlanService.cs` | `Modules/Learning/Application/SipatOnline.Learning.Application/SipatPlanService.cs` | arquivo fica só com ele; muda de pasta ou projeto; regra vai para casos de uso; banco atrás de porta Store/Queries; dividir (632 linhas); mensagens para o catálogo do módulo (19); filtro de empresa à mão sai com o filtro global (4) |
| `SipatPlanSummary` | record | `Infrastructure/SipatOnline.Infrastructure/Learning/SipatPlanService.cs` | `Modules/Learning/Infrastructure/SipatOnline.Learning.Infrastructure/SipatPlanSummary.cs` | arquivo próprio; muda de pasta ou projeto |
| `SipatWeekInfo` | record | `Infrastructure/SipatOnline.Infrastructure/Learning/SipatPlanService.cs` | `Modules/Learning/Infrastructure/SipatOnline.Learning.Infrastructure/SipatWeekInfo.cs` | arquivo próprio; muda de pasta ou projeto |
| `TrainingSchedule` | record | `Infrastructure/SipatOnline.Infrastructure/Learning/SipatPlanService.cs` | `Modules/Learning/Infrastructure/SipatOnline.Learning.Infrastructure/TrainingSchedule.cs` | arquivo próprio; muda de pasta ou projeto |
| `EfSipatProgramStore` | class | `Infrastructure/SipatOnline.Infrastructure/Learning/SipatProgramStore.cs` | `Modules/Learning/Infrastructure/SipatOnline.Learning.Infrastructure/Persistence/EfSipatProgramStore.cs` | arquivo próprio; muda de pasta ou projeto |
| `SipatProgramEntity` | class | `Infrastructure/SipatOnline.Infrastructure/Learning/SipatProgramStore.cs` | `Infrastructure/SipatOnline.Infrastructure/Persistence/Learning/SipatProgramEntity.cs` | arquivo fica só com ele; arquivo com o nome da classe; muda de pasta ou projeto |
| `SipatProgramEntityConfiguration` | class | `Infrastructure/SipatOnline.Infrastructure/Learning/SipatProgramStore.cs` | `Infrastructure/SipatOnline.Infrastructure/Persistence/Learning/SipatProgramEntityConfiguration.cs` | arquivo próprio; muda de pasta ou projeto |
| `AudienceCount` | record | `Infrastructure/SipatOnline.Infrastructure/Learning/TrainingAudienceService.cs` | `Modules/Learning/Infrastructure/SipatOnline.Learning.Infrastructure/AudienceCount.cs` | arquivo próprio; muda de pasta ou projeto |
| `AudienceSaved` | record | `Infrastructure/SipatOnline.Infrastructure/Learning/TrainingAudienceService.cs` | `Modules/Learning/Infrastructure/SipatOnline.Learning.Infrastructure/AudienceSaved.cs` | arquivo próprio; muda de pasta ou projeto |
| `AudienceView` | record | `Infrastructure/SipatOnline.Infrastructure/Learning/TrainingAudienceService.cs` | `Modules/Learning/Infrastructure/SipatOnline.Learning.Infrastructure/AudienceView.cs` | arquivo próprio; muda de pasta ou projeto |
| `TrainingAudienceService` | class | `Infrastructure/SipatOnline.Infrastructure/Learning/TrainingAudienceService.cs` | `Modules/Learning/Application/SipatOnline.Learning.Application/TrainingAudienceService.cs` | arquivo fica só com ele; muda de pasta ou projeto; regra vai para casos de uso; banco atrás de porta Store/Queries; mensagens para o catálogo do módulo (5); filtro de empresa à mão sai com o filtro global (1) |
| `TrainingCheckpoints` | class | `Infrastructure/SipatOnline.Infrastructure/Learning/TrainingCheckpoints.cs` | `Modules/Learning/Application/SipatOnline.Learning.Application/TrainingCheckpoints.cs` | muda de pasta ou projeto; regra vai para casos de uso; banco atrás de porta Store/Queries |
| `AudienceReach` | class | `Infrastructure/SipatOnline.Infrastructure/Learning/TrainingReach.cs` | `Modules/Learning/Infrastructure/SipatOnline.Learning.Infrastructure/AudienceReach.cs` | arquivo próprio; muda de pasta ou projeto |
| `TrainingReach` | class | `Infrastructure/SipatOnline.Infrastructure/Learning/TrainingReach.cs` | `Modules/Learning/Infrastructure/SipatOnline.Learning.Infrastructure/Queries/TrainingReach.cs` | arquivo fica só com ele; muda de pasta ou projeto; vira porta de leitura (Queries) com implementação EF; mensagens para o catálogo do módulo (2); filtro de empresa à mão sai com o filtro global (2) |
| `CaptionCues` | partial class | `Infrastructure/SipatOnline.Infrastructure/Learning/VideoCaptions.cs` | `Modules/Learning/Infrastructure/SipatOnline.Learning.Infrastructure/CaptionCues.cs` | arquivo próprio; muda de pasta ou projeto |
| `CaptionJob` | record | `Infrastructure/SipatOnline.Infrastructure/Learning/VideoCaptions.cs` | `Modules/Learning/Infrastructure/SipatOnline.Learning.Infrastructure/CaptionJob.cs` | arquivo próprio; muda de pasta ou projeto |
| `CaptionLabels` | class | `Infrastructure/SipatOnline.Infrastructure/Learning/VideoCaptions.cs` | `Modules/Learning/Application/SipatOnline.Learning.Application/Captions/CaptionWords.cs` | arquivo próprio; muda de pasta ou projeto; mudou de nome para `CaptionWords` no [PR 467](https://github.com/healthfy-app/sipat-online/pull/467) |
| `CaptionQueueStateEntity` | class | `Infrastructure/SipatOnline.Infrastructure/Learning/VideoCaptions.cs` | `Infrastructure/SipatOnline.Infrastructure/Persistence/Learning/CaptionQueueStateEntity.cs` | arquivo próprio; muda de pasta ou projeto |
| `CaptionQueueStateEntityConfiguration` | class | `Infrastructure/SipatOnline.Infrastructure/Learning/VideoCaptions.cs` | `Infrastructure/SipatOnline.Infrastructure/Persistence/Learning/CaptionQueueStateEntityConfiguration.cs` | arquivo próprio; muda de pasta ou projeto |
| `CaptionTranslationProgress` | record | `Infrastructure/SipatOnline.Infrastructure/Learning/VideoCaptions.cs` | `Modules/Learning/Infrastructure/SipatOnline.Learning.Infrastructure/CaptionTranslationProgress.cs` | arquivo próprio; muda de pasta ou projeto |
| `FrontJob` | record | `Infrastructure/SipatOnline.Infrastructure/Learning/VideoCaptions.cs` | `Modules/Learning/Infrastructure/SipatOnline.Learning.Infrastructure/FrontJob.cs` | arquivo próprio; muda de pasta ou projeto |
| `PlatformVideoCaptionEntity` | class | `Infrastructure/SipatOnline.Infrastructure/Learning/VideoCaptions.cs` | `Infrastructure/SipatOnline.Infrastructure/Persistence/Learning/PlatformVideoCaptionEntity.cs` | arquivo fica só com ele; arquivo com o nome da classe; muda de pasta ou projeto; dividir (1124 linhas); prazos fixos para Options (6); URL para configuração (2); mensagens para o catálogo do módulo (8) |
| `PlatformVideoCaptionEntityConfiguration` | class | `Infrastructure/SipatOnline.Infrastructure/Learning/VideoCaptions.cs` | `Infrastructure/SipatOnline.Infrastructure/Persistence/Learning/PlatformVideoCaptionEntityConfiguration.cs` | arquivo próprio; muda de pasta ou projeto |
| `SpeechSegment` | record | `Infrastructure/SipatOnline.Infrastructure/Learning/VideoCaptions.cs` | `Modules/Learning/Infrastructure/SipatOnline.Learning.Infrastructure/SpeechSegment.cs` | arquivo próprio; muda de pasta ou projeto |
| `SpeechWord` | record | `Infrastructure/SipatOnline.Infrastructure/Learning/VideoCaptions.cs` | `Modules/Learning/Infrastructure/SipatOnline.Learning.Infrastructure/SpeechWord.cs` | arquivo próprio; muda de pasta ou projeto |
| `VideoCaptionActivity` | class | `Infrastructure/SipatOnline.Infrastructure/Learning/VideoCaptions.cs` | `Modules/Learning/Infrastructure/SipatOnline.Learning.Infrastructure/VideoCaptionActivity.cs` | arquivo próprio; muda de pasta ou projeto |
| `VideoCaptionItem` | record | `Infrastructure/SipatOnline.Infrastructure/Learning/VideoCaptions.cs` | `Modules/Learning/Infrastructure/SipatOnline.Learning.Infrastructure/VideoCaptionItem.cs` | arquivo próprio; muda de pasta ou projeto |
| `VideoCaptionOptions` | class | `Infrastructure/SipatOnline.Infrastructure/Learning/VideoCaptions.cs` | `Modules/Learning/Infrastructure/SipatOnline.Learning.Infrastructure/Options/VideoCaptionOptions.cs` | arquivo próprio; muda de pasta ou projeto |
| `VideoCaptionProcessor` | class | `Infrastructure/SipatOnline.Infrastructure/Learning/VideoCaptions.cs` | `Modules/Learning/Infrastructure/SipatOnline.Learning.Infrastructure/VideoCaptionProcessor.cs` | arquivo próprio; muda de pasta ou projeto |
| `VideoCaptionProgress` | record | `Infrastructure/SipatOnline.Infrastructure/Learning/VideoCaptions.cs` | `Modules/Learning/Infrastructure/SipatOnline.Learning.Infrastructure/VideoCaptionProgress.cs` | arquivo próprio; muda de pasta ou projeto |
| `VideoCaptionState` | record | `Infrastructure/SipatOnline.Infrastructure/Learning/VideoCaptions.cs` | `Modules/Learning/Infrastructure/SipatOnline.Learning.Infrastructure/VideoCaptionState.cs` | arquivo próprio; muda de pasta ou projeto |
| `VideoCaptionTranslation` | record | `Infrastructure/SipatOnline.Infrastructure/Learning/VideoCaptions.cs` | `Modules/Learning/Infrastructure/SipatOnline.Learning.Infrastructure/Adapters/VideoCaptionTranslation.cs` | arquivo próprio; muda de pasta ou projeto |
| `VideoCaptionWorker` | class | `Infrastructure/SipatOnline.Infrastructure/Learning/VideoCaptions.cs` | `Modules/Learning/Infrastructure/SipatOnline.Learning.Infrastructure/VideoCaptionWorker.cs` | arquivo próprio; muda de pasta ou projeto |
| `WorkersAiSpeechClient` | class | `Infrastructure/SipatOnline.Infrastructure/Learning/VideoCaptions.cs` | `Modules/Learning/Infrastructure/SipatOnline.Learning.Infrastructure/WorkersAiSpeechClient.cs` | arquivo próprio; muda de pasta ou projeto |
| `VideoConversionActivity` | class | `Infrastructure/SipatOnline.Infrastructure/Learning/VideoConversionActivity.cs` | `Modules/Learning/Infrastructure/SipatOnline.Learning.Infrastructure/VideoConversionActivity.cs` | muda de pasta ou projeto |
| `VideoConversionInstance` | class | `Infrastructure/SipatOnline.Infrastructure/Learning/VideoConversionInstance.cs` | `Modules/Learning/Infrastructure/SipatOnline.Learning.Infrastructure/VideoConversionInstance.cs` | muda de pasta ou projeto |
| `VideoConversionJobEntity` | class | `Infrastructure/SipatOnline.Infrastructure/Learning/VideoConversionJobEntity.cs` | `Infrastructure/SipatOnline.Infrastructure/Persistence/Learning/VideoConversionJobEntity.cs` | arquivo fica só com ele; muda de pasta ou projeto |
| `VideoConversionJobEntityConfiguration` | class | `Infrastructure/SipatOnline.Infrastructure/Learning/VideoConversionJobEntity.cs` | `Infrastructure/SipatOnline.Infrastructure/Persistence/Learning/VideoConversionJobEntityConfiguration.cs` | arquivo próprio; muda de pasta ou projeto |
| `VideoConversionLease` | class | `Infrastructure/SipatOnline.Infrastructure/Learning/VideoConversionLease.cs` | `Modules/Learning/Application/SipatOnline.Learning.Application/VideoConversionLease.cs` | muda de pasta ou projeto; regra vai para casos de uso; banco atrás de porta Store/Queries |
| `ClaimedConversionJob` | record | `Infrastructure/SipatOnline.Infrastructure/Learning/VideoConversionProcessor.cs` | `Modules/Learning/Infrastructure/SipatOnline.Learning.Infrastructure/ClaimedConversionJob.cs` | arquivo próprio; muda de pasta ou projeto |
| `VideoConversionProcessor` | class | `Infrastructure/SipatOnline.Infrastructure/Learning/VideoConversionProcessor.cs` | `Modules/Learning/Application/SipatOnline.Learning.Application/VideoConversionProcessor.cs` | arquivo fica só com ele; muda de pasta ou projeto; regra vai para casos de uso; banco atrás de porta Store/Queries; dividir (484 linhas); mensagens para o catálogo do módulo (6) |
| `VideoConversionSignal` | class | `Infrastructure/SipatOnline.Infrastructure/Learning/VideoConversionWorker.cs` | `Modules/Learning/Infrastructure/SipatOnline.Learning.Infrastructure/VideoConversionSignal.cs` | arquivo próprio; muda de pasta ou projeto |
| `VideoConversionWorker` | class | `Infrastructure/SipatOnline.Infrastructure/Learning/VideoConversionWorker.cs` | `Modules/Learning/Infrastructure/SipatOnline.Learning.Infrastructure/VideoConversionWorker.cs` | arquivo fica só com ele; muda de pasta ou projeto; prazos fixos para Options (1) |
| `DubClip` | record | `Infrastructure/SipatOnline.Infrastructure/Learning/VideoDubbing.cs` | `Modules/Learning/Infrastructure/SipatOnline.Learning.Infrastructure/DubClip.cs` | arquivo próprio; muda de pasta ou projeto |
| `DubTiming` | class | `Infrastructure/SipatOnline.Infrastructure/Learning/VideoDubbing.cs` | `Modules/Learning/Infrastructure/SipatOnline.Learning.Infrastructure/DubTiming.cs` | arquivo próprio; muda de pasta ou projeto |
| `ISpeechSynthesizer` | interface | `Infrastructure/SipatOnline.Infrastructure/Learning/VideoDubbing.cs` | `Modules/Learning/Infrastructure/SipatOnline.Learning.Infrastructure/ISpeechSynthesizer.cs` | arquivo próprio; muda de pasta ou projeto |
| `PlatformVideoDubEntity` | class | `Infrastructure/SipatOnline.Infrastructure/Learning/VideoDubbing.cs` | `Infrastructure/SipatOnline.Infrastructure/Persistence/Learning/PlatformVideoDubEntity.cs` | arquivo fica só com ele; arquivo com o nome da classe; muda de pasta ou projeto; dividir (379 linhas); prazos fixos para Options (1); URL para configuração (1); mensagens para o catálogo do módulo (8) |
| `PlatformVideoDubEntityConfiguration` | class | `Infrastructure/SipatOnline.Infrastructure/Learning/VideoDubbing.cs` | `Infrastructure/SipatOnline.Infrastructure/Persistence/Learning/PlatformVideoDubEntityConfiguration.cs` | arquivo próprio; muda de pasta ou projeto |
| `VideoDubProcessor` | class | `Infrastructure/SipatOnline.Infrastructure/Learning/VideoDubbing.cs` | `Modules/Learning/Infrastructure/SipatOnline.Learning.Infrastructure/VideoDubProcessor.cs` | arquivo próprio; muda de pasta ou projeto |
| `VideoDubState` | record | `Infrastructure/SipatOnline.Infrastructure/Learning/VideoDubbing.cs` | `Modules/Learning/Infrastructure/SipatOnline.Learning.Infrastructure/VideoDubState.cs` | arquivo próprio; muda de pasta ou projeto |
| `WorkersAiSpeechSynthesizer` | class | `Infrastructure/SipatOnline.Infrastructure/Learning/VideoDubbing.cs` | `Modules/Learning/Infrastructure/SipatOnline.Learning.Infrastructure/WorkersAiSpeechSynthesizer.cs` | arquivo próprio; muda de pasta ou projeto |
| `GameImageEntity` | class | `Infrastructure/SipatOnline.Infrastructure/Learning/VideoSubjectEntity.cs` | `Infrastructure/SipatOnline.Infrastructure/Persistence/Learning/GameImageEntity.cs` | arquivo próprio; muda de pasta ou projeto |
| `GameImageEntityConfiguration` | class | `Infrastructure/SipatOnline.Infrastructure/Learning/VideoSubjectEntity.cs` | `Infrastructure/SipatOnline.Infrastructure/Persistence/Learning/GameImageEntityConfiguration.cs` | arquivo próprio; muda de pasta ou projeto |
| `GameSubjectLinkEntity` | class | `Infrastructure/SipatOnline.Infrastructure/Learning/VideoSubjectEntity.cs` | `Infrastructure/SipatOnline.Infrastructure/Persistence/Learning/GameSubjectLinkEntity.cs` | arquivo próprio; muda de pasta ou projeto |
| `GameSubjectLinkEntityConfiguration` | class | `Infrastructure/SipatOnline.Infrastructure/Learning/VideoSubjectEntity.cs` | `Infrastructure/SipatOnline.Infrastructure/Persistence/Learning/GameSubjectLinkEntityConfiguration.cs` | arquivo próprio; muda de pasta ou projeto |
| `VideoSubjectEntity` | class | `Infrastructure/SipatOnline.Infrastructure/Learning/VideoSubjectEntity.cs` | `Infrastructure/SipatOnline.Infrastructure/Persistence/Learning/VideoSubjectEntity.cs` | arquivo fica só com ele; muda de pasta ou projeto |
| `VideoSubjectEntityConfiguration` | class | `Infrastructure/SipatOnline.Infrastructure/Learning/VideoSubjectEntity.cs` | `Infrastructure/SipatOnline.Infrastructure/Persistence/Learning/VideoSubjectEntityConfiguration.cs` | arquivo próprio; muda de pasta ou projeto |
| `VideoSubjectLinkEntity` | class | `Infrastructure/SipatOnline.Infrastructure/Learning/VideoSubjectEntity.cs` | `Infrastructure/SipatOnline.Infrastructure/Persistence/Learning/VideoSubjectLinkEntity.cs` | arquivo próprio; muda de pasta ou projeto |
| `VideoSubjectLinkEntityConfiguration` | class | `Infrastructure/SipatOnline.Infrastructure/Learning/VideoSubjectEntity.cs` | `Infrastructure/SipatOnline.Infrastructure/Persistence/Learning/VideoSubjectLinkEntityConfiguration.cs` | arquivo próprio; muda de pasta ou projeto |
| `WorkersAiError` | class | `Infrastructure/SipatOnline.Infrastructure/Learning/WorkersAiLimit.cs` | `Modules/Learning/Infrastructure/SipatOnline.Learning.Infrastructure/WorkersAiError.cs` | arquivo próprio; muda de pasta ou projeto |
| `WorkersAiLimitException` | class | `Infrastructure/SipatOnline.Infrastructure/Learning/WorkersAiLimit.cs` | `Modules/Learning/Infrastructure/SipatOnline.Learning.Infrastructure/WorkersAiLimitException.cs` | arquivo fica só com ele; arquivo com o nome da classe; muda de pasta ou projeto; prazos fixos para Options (1) |
| `BonusLesson` | class | `Modules/Learning/Application/SipatOnline.Learning.Application/BonusLesson.cs` | `Modules/Learning/Application/SipatOnline.Learning.Application/BonusLessonErrors.cs` | mensagens para o catálogo do módulo (1); mudou de nome para `BonusLessonErrors` no [PR 467](https://github.com/healthfy-app/sipat-online/pull/467) |
| `CatalogAccessGrant` | class | `Modules/Learning/Application/SipatOnline.Learning.Application/Catalog/CatalogAccessGrant.cs` | `Modules/Learning/Application/SipatOnline.Learning.Application/Catalog/CatalogAccessGrant.cs` | fica como está |
| `ExternalVideoLink` | class | `Modules/Learning/Application/SipatOnline.Learning.Application/Catalog/ExternalVideo.cs` | `Modules/Learning/Application/SipatOnline.Learning.Application/Catalog/ExternalVideoLink.cs` | arquivo próprio |
| `LessonReference` | class | `Modules/Learning/Application/SipatOnline.Learning.Application/Catalog/ExternalVideo.cs` | `Modules/Learning/Application/SipatOnline.Learning.Application/Catalog/LessonReference.cs` | arquivo próprio |
| `VideoProvider` | enum | `Modules/Learning/Application/SipatOnline.Learning.Application/Catalog/ExternalVideo.cs` | `Modules/Learning/Application/SipatOnline.Learning.Application/Catalog/VideoProvider.cs` | arquivo fica só com ele; arquivo com o nome da classe |
| `CourseModulePlacement` | record | `Modules/Learning/Application/SipatOnline.Learning.Application/Catalog/GameModules.cs` | `Modules/Learning/Application/SipatOnline.Learning.Application/Catalog/CourseModulePlacement.cs` | arquivo próprio |
| `GameCard` | record | `Modules/Learning/Application/SipatOnline.Learning.Application/Catalog/GameModules.cs` | `Modules/Learning/Application/SipatOnline.Learning.Application/Catalog/GameCard.cs` | arquivo próprio |
| `GameContent` | record | `Modules/Learning/Application/SipatOnline.Learning.Application/Catalog/GameModules.cs` | `Modules/Learning/Application/SipatOnline.Learning.Application/Catalog/GameContent.cs` | arquivo próprio |
| `GameDifficulty` | enum | `Modules/Learning/Application/SipatOnline.Learning.Application/Catalog/GameModules.cs` | `Modules/Learning/Application/SipatOnline.Learning.Application/Catalog/GameDifficulty.cs` | arquivo próprio |
| `GameModule` | record | `Modules/Learning/Application/SipatOnline.Learning.Application/Catalog/GameModules.cs` | `Modules/Learning/Application/SipatOnline.Learning.Application/Catalog/GameModule.cs` | arquivo próprio |
| `GamePair` | record | `Modules/Learning/Application/SipatOnline.Learning.Application/Catalog/GameModules.cs` | `Modules/Learning/Application/SipatOnline.Learning.Application/Catalog/GamePair.cs` | arquivo próprio |
| `GameQuestion` | record | `Modules/Learning/Application/SipatOnline.Learning.Application/Catalog/GameModules.cs` | `Modules/Learning/Application/SipatOnline.Learning.Application/Catalog/GameQuestion.cs` | arquivo fica só com ele; arquivo com o nome da classe |
| `GameRisk` | record | `Modules/Learning/Application/SipatOnline.Learning.Application/Catalog/GameModules.cs` | `Modules/Learning/Application/SipatOnline.Learning.Application/Catalog/GameRisk.cs` | arquivo próprio |
| `LibraryGameModule` | record | `Modules/Learning/Application/SipatOnline.Learning.Application/Catalog/GameModules.cs` | `Modules/Learning/Application/SipatOnline.Learning.Application/Catalog/LibraryGameModule.cs` | arquivo próprio |
| `VideoCheckpoint` | record | `Modules/Learning/Application/SipatOnline.Learning.Application/Catalog/GameModules.cs` | `Modules/Learning/Application/SipatOnline.Learning.Application/Catalog/VideoCheckpoint.cs` | arquivo próprio |
| `GameModuleService` | class | `Modules/Learning/Application/SipatOnline.Learning.Application/Catalog/GameModuleService.cs` | `Modules/Learning/Application/SipatOnline.Learning.Application/Catalog/GameModuleService.cs` | dividir (355 linhas); mensagens para o catálogo do módulo (12) |
| `ChunkedUploadOpening` | record | `Modules/Learning/Application/SipatOnline.Learning.Application/Catalog/IDirectVideoUploadStore.cs` | `Modules/Learning/Application/SipatOnline.Learning.Application/Catalog/ChunkedUploadOpening.cs` | arquivo próprio |
| `ChunkedUploadStart` | record | `Modules/Learning/Application/SipatOnline.Learning.Application/Catalog/IDirectVideoUploadStore.cs` | `Modules/Learning/Application/SipatOnline.Learning.Application/Catalog/ChunkedUploadStart.cs` | arquivo próprio |
| `DirectUploadStart` | record | `Modules/Learning/Application/SipatOnline.Learning.Application/Catalog/IDirectVideoUploadStore.cs` | `Modules/Learning/Application/SipatOnline.Learning.Application/Catalog/DirectUploadStart.cs` | arquivo próprio |
| `DirectUploadTicket` | record | `Modules/Learning/Application/SipatOnline.Learning.Application/Catalog/IDirectVideoUploadStore.cs` | `Modules/Learning/Application/SipatOnline.Learning.Application/Catalog/DirectUploadTicket.cs` | arquivo próprio |
| `IDirectVideoUploadStore` | interface | `Modules/Learning/Application/SipatOnline.Learning.Application/Catalog/IDirectVideoUploadStore.cs` | `Modules/Learning/Application/SipatOnline.Learning.Application/Catalog/IDirectVideoUploadStore.cs` | arquivo fica só com ele; interface menor (9 métodos) |
| `SignedUploadPart` | record | `Modules/Learning/Application/SipatOnline.Learning.Application/Catalog/IDirectVideoUploadStore.cs` | `Modules/Learning/Application/SipatOnline.Learning.Application/Catalog/SignedUploadPart.cs` | arquivo próprio |
| `StoredUploadPart` | record | `Modules/Learning/Application/SipatOnline.Learning.Application/Catalog/IDirectVideoUploadStore.cs` | `Modules/Learning/Application/SipatOnline.Learning.Application/Catalog/StoredUploadPart.cs` | arquivo próprio |
| `UploadedObject` | record | `Modules/Learning/Application/SipatOnline.Learning.Application/Catalog/IDirectVideoUploadStore.cs` | `Modules/Learning/Application/SipatOnline.Learning.Application/Catalog/UploadedObject.cs` | arquivo próprio |
| `IGameModuleStore` | interface | `Modules/Learning/Application/SipatOnline.Learning.Application/Catalog/IGameModuleStore.cs` | `Modules/Learning/Application/SipatOnline.Learning.Application/Catalog/IGameModuleStore.cs` | interface menor (9 métodos) |
| `IPlatformCourseCatalogStore` | interface | `Modules/Learning/Application/SipatOnline.Learning.Application/Catalog/IPlatformCourseCatalogStore.cs` | `Modules/Learning/Application/SipatOnline.Learning.Application/Catalog/IPlatformCourseCatalogStore.cs` | arquivo fica só com ele; interface menor (20 métodos) |
| `PlatformVideoUsage` | record | `Modules/Learning/Application/SipatOnline.Learning.Application/Catalog/IPlatformCourseCatalogStore.cs` | `Modules/Learning/Application/SipatOnline.Learning.Application/Catalog/PlatformVideoUsage.cs` | arquivo próprio |
| `IPlatformCourseVideoStorage` | interface | `Modules/Learning/Application/SipatOnline.Learning.Application/Catalog/IPlatformCourseVideoStorage.cs` | `Modules/Learning/Application/SipatOnline.Learning.Application/Catalog/IPlatformCourseVideoStorage.cs` | arquivo fica só com ele; mensagens para o catálogo do módulo (1) |
| `VideoByteRange` | record | `Modules/Learning/Application/SipatOnline.Learning.Application/Catalog/IPlatformCourseVideoStorage.cs` | `Modules/Learning/Application/SipatOnline.Learning.Application/Catalog/VideoByteRange.cs` | arquivo próprio |
| `VideoRangeNotSatisfiableException` | class | `Modules/Learning/Application/SipatOnline.Learning.Application/Catalog/IPlatformCourseVideoStorage.cs` | `Modules/Learning/Application/SipatOnline.Learning.Application/Catalog/VideoRangeNotSatisfiableException.cs` | arquivo próprio |
| `IVideoConversionQueue` | interface | `Modules/Learning/Application/SipatOnline.Learning.Application/Catalog/IVideoConversionQueue.cs` | `Modules/Learning/Application/SipatOnline.Learning.Application/Catalog/IVideoConversionQueue.cs` | fica como está |
| `CourseLessonDraft` | record | `Modules/Learning/Application/SipatOnline.Learning.Application/Catalog/PlatformCourseCatalog.cs` | `Modules/Learning/Application/SipatOnline.Learning.Application/Catalog/CourseLessonDraft.cs` | arquivo próprio |
| `CourseLessonVideoDraft` | record | `Modules/Learning/Application/SipatOnline.Learning.Application/Catalog/PlatformCourseCatalog.cs` | `Modules/Learning/Application/SipatOnline.Learning.Application/Catalog/CourseLessonVideoDraft.cs` | arquivo próprio |
| `GamificationGameType` | enum | `Modules/Learning/Application/SipatOnline.Learning.Application/Catalog/PlatformCourseCatalog.cs` | `Modules/Learning/Application/SipatOnline.Learning.Application/Catalog/GamificationGameType.cs` | arquivo próprio |
| `PlatformCourse` | record | `Modules/Learning/Application/SipatOnline.Learning.Application/Catalog/PlatformCourseCatalog.cs` | `Modules/Learning/Application/SipatOnline.Learning.Application/Catalog/PlatformCourse.cs` | arquivo próprio |
| `PlatformCourseCover` | record | `Modules/Learning/Application/SipatOnline.Learning.Application/Catalog/PlatformCourseCatalog.cs` | `Modules/Learning/Application/SipatOnline.Learning.Application/Catalog/PlatformCourseCover.cs` | arquivo próprio |
| `PlatformCourseLesson` | record | `Modules/Learning/Application/SipatOnline.Learning.Application/Catalog/PlatformCourseCatalog.cs` | `Modules/Learning/Application/SipatOnline.Learning.Application/Catalog/PlatformCourseLesson.cs` | arquivo próprio |
| `PlatformCourseStatus` | enum | `Modules/Learning/Application/SipatOnline.Learning.Application/Catalog/PlatformCourseCatalog.cs` | `Modules/Learning/Application/SipatOnline.Learning.Application/Catalog/PlatformCourseStatus.cs` | arquivo fica só com ele; arquivo com o nome da classe |
| `PlatformCourseVideo` | record | `Modules/Learning/Application/SipatOnline.Learning.Application/Catalog/PlatformCourseCatalog.cs` | `Modules/Learning/Application/SipatOnline.Learning.Application/Catalog/PlatformCourseVideo.cs` | arquivo próprio |
| `PlatformLibraryVideo` | record | `Modules/Learning/Application/SipatOnline.Learning.Application/Catalog/PlatformCourseCatalog.cs` | `Modules/Learning/Application/SipatOnline.Learning.Application/Catalog/PlatformLibraryVideo.cs` | arquivo próprio |
| `PlatformVideoFile` | record | `Modules/Learning/Application/SipatOnline.Learning.Application/Catalog/PlatformCourseCatalog.cs` | `Modules/Learning/Application/SipatOnline.Learning.Application/Catalog/PlatformVideoFile.cs` | arquivo próprio |
| `PlatformVideoStatus` | enum | `Modules/Learning/Application/SipatOnline.Learning.Application/Catalog/PlatformCourseCatalog.cs` | `Modules/Learning/Application/SipatOnline.Learning.Application/Catalog/PlatformVideoStatus.cs` | arquivo próprio |
| `StoredPlatformVideo` | record | `Modules/Learning/Application/SipatOnline.Learning.Application/Catalog/PlatformCourseCatalog.cs` | `Modules/Learning/Application/SipatOnline.Learning.Application/Catalog/StoredPlatformVideo.cs` | arquivo próprio |
| `PlatformCourseCatalogService` | class | `Modules/Learning/Application/SipatOnline.Learning.Application/Catalog/PlatformCourseCatalogService.cs` | `Modules/Learning/Application/SipatOnline.Learning.Application/Catalog/PlatformCourseCatalogService.cs` | dividir (1211 linhas); prazos fixos para Options (4); mensagens para o catálogo do módulo (42) |
| `ISipatProgramStore` | interface | `Modules/Learning/Application/SipatOnline.Learning.Application/Catalog/SipatPrograms.cs` | `Modules/Learning/Application/SipatOnline.Learning.Application/Catalog/ISipatProgramStore.cs` | arquivo próprio |
| `ProgramDay` | record | `Modules/Learning/Application/SipatOnline.Learning.Application/Catalog/SipatPrograms.cs` | `Modules/Learning/Application/SipatOnline.Learning.Application/Catalog/ProgramDay.cs` | arquivo fica só com ele; arquivo com o nome da classe; mensagens para o catálogo do módulo (14) |
| `ProgramDayRules` | class | `Modules/Learning/Application/SipatOnline.Learning.Application/Catalog/SipatPrograms.cs` | `Modules/Learning/Application/SipatOnline.Learning.Application/Catalog/ProgramDayRules.cs` | arquivo próprio |
| `ProgramGamePlace` | record | `Modules/Learning/Application/SipatOnline.Learning.Application/Catalog/SipatPrograms.cs` | `Modules/Learning/Application/SipatOnline.Learning.Application/Catalog/ProgramGamePlace.cs` | arquivo próprio |
| `SipatProgram` | record | `Modules/Learning/Application/SipatOnline.Learning.Application/Catalog/SipatPrograms.cs` | `Modules/Learning/Application/SipatOnline.Learning.Application/Catalog/SipatProgram.cs` | arquivo próprio |
| `SipatProgramService` | class | `Modules/Learning/Application/SipatOnline.Learning.Application/Catalog/SipatPrograms.cs` | `Modules/Learning/Application/SipatOnline.Learning.Application/Catalog/SipatProgramService.cs` | arquivo próprio |
| `VideoRendition` | enum | `Modules/Learning/Application/SipatOnline.Learning.Application/Catalog/VideoRendition.cs` | `Modules/Learning/Application/SipatOnline.Learning.Application/Catalog/VideoRendition.cs` | arquivo fica só com ele |
| `VideoRenditions` | class | `Modules/Learning/Application/SipatOnline.Learning.Application/Catalog/VideoRendition.cs` | `Modules/Learning/Application/SipatOnline.Learning.Application/Catalog/VideoRenditions.cs` | arquivo próprio |
| `DayOpening` | class | `Modules/Learning/Application/SipatOnline.Learning.Application/DayOpening.cs` | `Modules/Learning/Application/SipatOnline.Learning.Application/DayOpening.cs` | mensagens para o catálogo do módulo (1) |
| `ILearningStore` | interface | `Modules/Learning/Application/SipatOnline.Learning.Application/ILearningStore.cs` | `Modules/Learning/Application/SipatOnline.Learning.Application/ILearningStore.cs` | arquivo fica só com ele; interface menor (22 métodos) |
| `PersonPlace` | record | `Modules/Learning/Application/SipatOnline.Learning.Application/ILearningStore.cs` | `Modules/Learning/Application/SipatOnline.Learning.Application/PersonPlace.cs` | arquivo próprio |
| `IPlaybackEvidenceVerifier` | interface | `Modules/Learning/Application/SipatOnline.Learning.Application/IVideoPlaybackProvider.cs` | `Modules/Learning/Application/SipatOnline.Learning.Application/IPlaybackEvidenceVerifier.cs` | arquivo próprio |
| `IVideoPlaybackProvider` | interface | `Modules/Learning/Application/SipatOnline.Learning.Application/IVideoPlaybackProvider.cs` | `Modules/Learning/Application/SipatOnline.Learning.Application/IVideoPlaybackProvider.cs` | arquivo fica só com ele |
| `CertificateCandidate` | record | `Modules/Learning/Application/SipatOnline.Learning.Application/LearningEngagement.cs` | `Modules/Learning/Application/SipatOnline.Learning.Application/CertificateCandidate.cs` | arquivo próprio |
| `CertificateEligibility` | record | `Modules/Learning/Application/SipatOnline.Learning.Application/LearningEngagement.cs` | `Modules/Learning/Application/SipatOnline.Learning.Application/CertificateEligibility.cs` | arquivo próprio |
| `CertificateLogo` | record | `Modules/Learning/Application/SipatOnline.Learning.Application/LearningEngagement.cs` | `Modules/Learning/Application/SipatOnline.Learning.Application/CertificateLogo.cs` | arquivo próprio |
| `CertificateTemplate` | record | `Modules/Learning/Application/SipatOnline.Learning.Application/LearningEngagement.cs` | `Modules/Learning/Application/SipatOnline.Learning.Application/CertificateTemplate.cs` | arquivo próprio |
| `GameAnswer` | record | `Modules/Learning/Application/SipatOnline.Learning.Application/LearningEngagement.cs` | `Modules/Learning/Application/SipatOnline.Learning.Application/GameAnswer.cs` | arquivo próprio |
| `ICertificatePdfRenderer` | interface | `Modules/Learning/Application/SipatOnline.Learning.Application/LearningEngagement.cs` | `Modules/Learning/Application/SipatOnline.Learning.Application/ICertificatePdfRenderer.cs` | arquivo próprio |
| `ILearningEngagementStore` | interface | `Modules/Learning/Application/SipatOnline.Learning.Application/LearningEngagement.cs` | `Modules/Learning/Application/SipatOnline.Learning.Application/ILearningEngagementStore.cs` | arquivo próprio |
| `LearningActivities` | record | `Modules/Learning/Application/SipatOnline.Learning.Application/LearningEngagement.cs` | `Modules/Learning/Application/SipatOnline.Learning.Application/LearningActivities.cs` | arquivo próprio |
| `LearningActivity` | record | `Modules/Learning/Application/SipatOnline.Learning.Application/LearningEngagement.cs` | `Modules/Learning/Application/SipatOnline.Learning.Application/LearningActivity.cs` | arquivo fica só com ele; arquivo com o nome da classe; mensagens para o catálogo do módulo (11) |
| `LearningEngagementService` | class | `Modules/Learning/Application/SipatOnline.Learning.Application/LearningEngagement.cs` | `Modules/Learning/Application/SipatOnline.Learning.Application/LearningEngagementService.cs` | arquivo próprio |
| `ParticipationCertificate` | record | `Modules/Learning/Application/SipatOnline.Learning.Application/LearningEngagement.cs` | `Modules/Learning/Application/SipatOnline.Learning.Application/ParticipationCertificate.cs` | arquivo próprio |
| `LearningParticipantProgress` | record | `Modules/Learning/Application/SipatOnline.Learning.Application/LearningParticipantProgress.cs` | `Modules/Learning/Application/SipatOnline.Learning.Application/LearningParticipantProgress.cs` | fica como está |
| `LearningService` | class | `Modules/Learning/Application/SipatOnline.Learning.Application/LearningService.cs` | `Modules/Learning/Application/SipatOnline.Learning.Application/LearningService.cs` | dividir (832 linhas); mensagens para o catálogo do módulo (24) |
| `LearningExperience` | record | `Modules/Learning/Application/SipatOnline.Learning.Application/LearningTrackCard.cs` | `Modules/Learning/Application/SipatOnline.Learning.Application/LearningExperience.cs` | arquivo próprio |
| `LearningLessonContext` | record | `Modules/Learning/Application/SipatOnline.Learning.Application/LearningTrackCard.cs` | `Modules/Learning/Application/SipatOnline.Learning.Application/LearningLessonContext.cs` | arquivo próprio |
| `LearningLessonProgress` | record | `Modules/Learning/Application/SipatOnline.Learning.Application/LearningTrackCard.cs` | `Modules/Learning/Application/SipatOnline.Learning.Application/LearningLessonProgress.cs` | arquivo próprio |
| `LearningParticipantReport` | record | `Modules/Learning/Application/SipatOnline.Learning.Application/LearningTrackCard.cs` | `Modules/Learning/Application/SipatOnline.Learning.Application/LearningParticipantReport.cs` | arquivo próprio |
| `LearningTrackCard` | record | `Modules/Learning/Application/SipatOnline.Learning.Application/LearningTrackCard.cs` | `Modules/Learning/Application/SipatOnline.Learning.Application/LearningTrackCard.cs` | arquivo fica só com ele; mensagens para o catálogo do módulo (1) |
| `PlaybackAudioTrack` | record | `Modules/Learning/Application/SipatOnline.Learning.Application/LearningTrackCard.cs` | `Modules/Learning/Application/SipatOnline.Learning.Application/PlaybackAudioTrack.cs` | arquivo próprio |
| `PlaybackCaption` | record | `Modules/Learning/Application/SipatOnline.Learning.Application/LearningTrackCard.cs` | `Modules/Learning/Application/SipatOnline.Learning.Application/PlaybackCaption.cs` | arquivo próprio |
| `PlaybackSession` | record | `Modules/Learning/Application/SipatOnline.Learning.Application/LearningTrackCard.cs` | `Modules/Learning/Application/SipatOnline.Learning.Application/PlaybackSession.cs` | arquivo próprio |
| `PlaybackSource` | record | `Modules/Learning/Application/SipatOnline.Learning.Application/LearningTrackCard.cs` | `Modules/Learning/Application/SipatOnline.Learning.Application/PlaybackSource.cs` | arquivo próprio |
| `LearningDraftLesson` | record | `Modules/Learning/Application/SipatOnline.Learning.Application/LearningTrackDraft.cs` | `Modules/Learning/Application/SipatOnline.Learning.Application/LearningDraftLesson.cs` | arquivo próprio |
| `LearningTrackDraft` | record | `Modules/Learning/Application/SipatOnline.Learning.Application/LearningTrackDraft.cs` | `Modules/Learning/Application/SipatOnline.Learning.Application/LearningTrackDraft.cs` | arquivo fica só com ele |
| `LearningTrackSummary` | record | `Modules/Learning/Application/SipatOnline.Learning.Application/LearningTrackSummary.cs` | `Modules/Learning/Application/SipatOnline.Learning.Application/LearningTrackSummary.cs` | fica como está |
| `ILessonMediaStore` | interface | `Modules/Learning/Application/SipatOnline.Learning.Application/LessonMediaAccess.cs` | `Modules/Learning/Application/SipatOnline.Learning.Application/ILessonMediaStore.cs` | arquivo próprio |
| `LessonMedia` | record | `Modules/Learning/Application/SipatOnline.Learning.Application/LessonMediaAccess.cs` | `Modules/Learning/Application/SipatOnline.Learning.Application/LessonMedia.cs` | arquivo fica só com ele; arquivo com o nome da classe; mensagens para o catálogo do módulo (3) |
| `LessonMediaAccessService` | class | `Modules/Learning/Application/SipatOnline.Learning.Application/LessonMediaAccess.cs` | `Modules/Learning/Application/SipatOnline.Learning.Application/LessonMediaAccessService.cs` | arquivo próprio |
| `LessonThumbnail` | record | `Modules/Learning/Application/SipatOnline.Learning.Application/LessonMediaAccess.cs` | `Modules/Learning/Application/SipatOnline.Learning.Application/LessonThumbnail.cs` | arquivo próprio |
| `IPlaybackQualityPdfRenderer` | interface | `Modules/Learning/Application/SipatOnline.Learning.Application/Quality/IPlaybackQualityPdfRenderer.cs` | `Modules/Learning/Application/SipatOnline.Learning.Application/Quality/IPlaybackQualityPdfRenderer.cs` | arquivo fica só com ele |
| `PlaybackQualityPdfContent` | record | `Modules/Learning/Application/SipatOnline.Learning.Application/Quality/IPlaybackQualityPdfRenderer.cs` | `Modules/Learning/Application/SipatOnline.Learning.Application/Quality/PlaybackQualityPdfContent.cs` | arquivo próprio |
| `IPlaybackQualityStore` | interface | `Modules/Learning/Application/SipatOnline.Learning.Application/Quality/IPlaybackQualityStore.cs` | `Modules/Learning/Application/SipatOnline.Learning.Application/Quality/IPlaybackQualityStore.cs` | fica como está |
| `PlaybackQualityConclusion` | class | `Modules/Learning/Application/SipatOnline.Learning.Application/Quality/PlaybackQualityConclusion.cs` | `Modules/Learning/Application/SipatOnline.Learning.Application/Quality/PlaybackQualityWords.cs` | mensagens para o catálogo do módulo (8); mudou de nome para `PlaybackQualityWords` no [PR 467](https://github.com/healthfy-app/sipat-online/pull/467) |
| `CompanyPlaybackQuality` | record | `Modules/Learning/Application/SipatOnline.Learning.Application/Quality/PlaybackQualityDashboard.cs` | `Modules/Learning/Application/SipatOnline.Learning.Application/Quality/CompanyPlaybackQuality.cs` | arquivo próprio |
| `CompanyQualityComparison` | record | `Modules/Learning/Application/SipatOnline.Learning.Application/Quality/PlaybackQualityDashboard.cs` | `Modules/Learning/Application/SipatOnline.Learning.Application/Quality/CompanyQualityComparison.cs` | arquivo próprio |
| `CompanyQualityItem` | record | `Modules/Learning/Application/SipatOnline.Learning.Application/Quality/PlaybackQualityDashboard.cs` | `Modules/Learning/Application/SipatOnline.Learning.Application/Quality/CompanyQualityItem.cs` | arquivo próprio |
| `CompanyQualityScope` | record | `Modules/Learning/Application/SipatOnline.Learning.Application/Quality/PlaybackQualityDashboard.cs` | `Modules/Learning/Application/SipatOnline.Learning.Application/Quality/CompanyQualityScope.cs` | arquivo próprio |
| `CompanyQualityTotals` | record | `Modules/Learning/Application/SipatOnline.Learning.Application/Quality/PlaybackQualityDashboard.cs` | `Modules/Learning/Application/SipatOnline.Learning.Application/Quality/CompanyQualityTotals.cs` | arquivo próprio |
| `HourBucket` | record | `Modules/Learning/Application/SipatOnline.Learning.Application/Quality/PlaybackQualityDashboard.cs` | `Modules/Learning/Application/SipatOnline.Learning.Application/Quality/HourBucket.cs` | arquivo próprio |
| `IPlaybackQualityDashboardStore` | interface | `Modules/Learning/Application/SipatOnline.Learning.Application/Quality/PlaybackQualityDashboard.cs` | `Modules/Learning/Application/SipatOnline.Learning.Application/Quality/IPlaybackQualityDashboardStore.cs` | arquivo próprio |
| `PlaybackQualityThresholds` | class | `Modules/Learning/Application/SipatOnline.Learning.Application/Quality/PlaybackQualityDashboard.cs` | `Modules/Learning/Application/SipatOnline.Learning.Application/Quality/PlaybackQualityThresholds.cs` | arquivo próprio |
| `ProblemParticipant` | record | `Modules/Learning/Application/SipatOnline.Learning.Application/Quality/PlaybackQualityDashboard.cs` | `Modules/Learning/Application/SipatOnline.Learning.Application/Quality/ProblemParticipant.cs` | arquivo próprio |
| `QualityAggregate` | record | `Modules/Learning/Application/SipatOnline.Learning.Application/Quality/PlaybackQualityDashboard.cs` | `Modules/Learning/Application/SipatOnline.Learning.Application/Quality/QualityAggregate.cs` | arquivo próprio |
| `QualityBreakdownItem` | record | `Modules/Learning/Application/SipatOnline.Learning.Application/Quality/PlaybackQualityDashboard.cs` | `Modules/Learning/Application/SipatOnline.Learning.Application/Quality/QualityBreakdownItem.cs` | arquivo próprio |
| `QualityBucket` | record | `Modules/Learning/Application/SipatOnline.Learning.Application/Quality/PlaybackQualityDashboard.cs` | `Modules/Learning/Application/SipatOnline.Learning.Application/Quality/QualityBucket.cs` | arquivo próprio |
| `QualityIndicator` | record | `Modules/Learning/Application/SipatOnline.Learning.Application/Quality/PlaybackQualityDashboard.cs` | `Modules/Learning/Application/SipatOnline.Learning.Application/Quality/QualityIndicator.cs` | arquivo próprio |
| `QualityIndicators` | record | `Modules/Learning/Application/SipatOnline.Learning.Application/Quality/PlaybackQualityDashboard.cs` | `Modules/Learning/Application/SipatOnline.Learning.Application/Quality/QualityIndicators.cs` | arquivo próprio |
| `QualityLevel` | enum | `Modules/Learning/Application/SipatOnline.Learning.Application/Quality/PlaybackQualityDashboard.cs` | `Modules/Learning/Application/SipatOnline.Learning.Application/Quality/QualityLevel.cs` | arquivo fica só com ele; arquivo com o nome da classe |
| `QualityTotals` | record | `Modules/Learning/Application/SipatOnline.Learning.Application/Quality/PlaybackQualityDashboard.cs` | `Modules/Learning/Application/SipatOnline.Learning.Application/Quality/QualityTotals.cs` | arquivo próprio |
| `SipatOption` | record | `Modules/Learning/Application/SipatOnline.Learning.Application/Quality/PlaybackQualityDashboard.cs` | `Modules/Learning/Application/SipatOnline.Learning.Application/Quality/SipatOption.cs` | arquivo próprio |
| `VideoQualityItem` | record | `Modules/Learning/Application/SipatOnline.Learning.Application/Quality/PlaybackQualityDashboard.cs` | `Modules/Learning/Application/SipatOnline.Learning.Application/Quality/VideoQualityItem.cs` | arquivo próprio |
| `VideoQualityRow` | record | `Modules/Learning/Application/SipatOnline.Learning.Application/Quality/PlaybackQualityDashboard.cs` | `Modules/Learning/Application/SipatOnline.Learning.Application/Quality/VideoQualityRow.cs` | arquivo próprio |
| `PlaybackQualityDashboardService` | class | `Modules/Learning/Application/SipatOnline.Learning.Application/Quality/PlaybackQualityDashboardService.cs` | `Modules/Learning/Application/SipatOnline.Learning.Application/Quality/PlaybackQualityDashboardService.cs` | mensagens para o catálogo do módulo (5) |
| `PlaybackQualityRequest` | record | `Modules/Learning/Application/SipatOnline.Learning.Application/Quality/PlaybackQualityService.cs` | `Modules/Learning/Application/SipatOnline.Learning.Application/Quality/PlaybackQualityRequest.cs` | arquivo próprio |
| `PlaybackQualityService` | class | `Modules/Learning/Application/SipatOnline.Learning.Application/Quality/PlaybackQualityService.cs` | `Modules/Learning/Application/SipatOnline.Learning.Application/Quality/PlaybackQualityService.cs` | arquivo fica só com ele; mensagens para o catálogo do módulo (5) |
| `AudienceTarget` | record | `Modules/Learning/Application/SipatOnline.Learning.Application/TrainingAudience.cs` | `Modules/Learning/Application/SipatOnline.Learning.Application/AudienceTarget.cs` | arquivo próprio |
| `TrainingAudience` | record | `Modules/Learning/Application/SipatOnline.Learning.Application/TrainingAudience.cs` | `Modules/Learning/Application/SipatOnline.Learning.Application/TrainingAudience.cs` | arquivo fica só com ele |
| `LearningAssignment` | class | `Modules/Learning/Domain/SipatOnline.Learning.Domain/Assignments/LearningAssignment.cs` | `Modules/Learning/Domain/SipatOnline.Learning.Domain/Assignments/LearningAssignment.cs` | mensagens para o catálogo do módulo (5) |
| `LearningProgress` | class | `Modules/Learning/Domain/SipatOnline.Learning.Domain/Progress/LearningProgress.cs` | `Modules/Learning/Domain/SipatOnline.Learning.Domain/Progress/LearningProgress.cs` | mensagens para o catálogo do módulo (11) |
| `PlaybackEvidencePolicy` | class | `Modules/Learning/Domain/SipatOnline.Learning.Domain/Progress/PlaybackEvidencePolicy.cs` | `Modules/Learning/Domain/SipatOnline.Learning.Domain/Progress/PlaybackEvidencePolicy.cs` | fica como está |
| `WatchedRange` | record struct | `Modules/Learning/Domain/SipatOnline.Learning.Domain/Progress/WatchedRange.cs` | `Modules/Learning/Domain/SipatOnline.Learning.Domain/Progress/WatchedRange.cs` | fica como está |
| `PlaybackDevice` | enum | `Modules/Learning/Domain/SipatOnline.Learning.Domain/Quality/PlaybackQualityReport.cs` | `Modules/Learning/Domain/SipatOnline.Learning.Domain/Quality/PlaybackDevice.cs` | arquivo próprio |
| `PlaybackErrorKind` | enum | `Modules/Learning/Domain/SipatOnline.Learning.Domain/Quality/PlaybackQualityReport.cs` | `Modules/Learning/Domain/SipatOnline.Learning.Domain/Quality/PlaybackErrorKind.cs` | arquivo próprio |
| `PlaybackQualityReport` | record | `Modules/Learning/Domain/SipatOnline.Learning.Domain/Quality/PlaybackQualityReport.cs` | `Modules/Learning/Domain/SipatOnline.Learning.Domain/Quality/PlaybackQualityReport.cs` | arquivo fica só com ele; mensagens para o catálogo do módulo (1) |
| `LearningLesson` | class | `Modules/Learning/Domain/SipatOnline.Learning.Domain/Tracks/LearningLesson.cs` | `Modules/Learning/Domain/SipatOnline.Learning.Domain/Tracks/LearningLesson.cs` | mensagens para o catálogo do módulo (7) |
| `LearningTrack` | class | `Modules/Learning/Domain/SipatOnline.Learning.Domain/Tracks/LearningTrack.cs` | `Modules/Learning/Domain/SipatOnline.Learning.Domain/Tracks/LearningTrack.cs` | mensagens para o catálogo do módulo (8) |
| `LearningTrackRevision` | class | `Modules/Learning/Domain/SipatOnline.Learning.Domain/Tracks/LearningTrackRevision.cs` | `Modules/Learning/Domain/SipatOnline.Learning.Domain/Tracks/LearningTrackRevision.cs` | arquivo fica só com ele; mensagens para o catálogo do módulo (11) |
| `LearningTrackRevisionStatus` | enum | `Modules/Learning/Domain/SipatOnline.Learning.Domain/Tracks/LearningTrackRevision.cs` | `Modules/Learning/Domain/SipatOnline.Learning.Domain/Tracks/LearningTrackRevisionStatus.cs` | arquivo próprio |

### O que a Fase 3d decidiu diferente da tabela

A fase saiu em duas levas: seis PRs por área ([258](https://github.com/healthfy-app/sipat-online/pull/258) a [262](https://github.com/healthfy-app/sipat-online/pull/262) e [264](https://github.com/healthfy-app/sipat-online/pull/264)) e nove lotes ([437](https://github.com/healthfy-app/sipat-online/pull/437) a [444](https://github.com/healthfy-app/sipat-online/pull/444) e [446](https://github.com/healthfy-app/sipat-online/pull/446)). Dos 397 tipos da tabela, 37 estão no destino previsto, 292 estão em outra pasta e 68 nomes deixaram de existir. A diferença quase toda vem de uma decisão: cada pasta tem o nome de um assunto. A tabela usava o nome do arquivo antigo ou o tipo da peça.

| Tipo | Ficou em | Por quê |
| --- | --- | --- |
| `LearningService`, `LearningEngagementService`, `PlatformCourseCatalogService`, `GameModuleService`, `LearningDistributionService`, `SipatPlanService`, `TrainingAudienceService`, `LessonMediaAccessService`, `PlaybackQualityService` e `PlaybackQualityDashboardService` | deixaram de existir: viraram casos de uso, em 28 pastas de `Learning.Application` | a regra foi para casos de uso, como a tabela pedia |
| o que um treinamento é (`PlatformCourse`, `GameModule`, `ProgramDay`, `VideoCheckpoint`, `LessonReference` e outros) | `Learning.Domain/Catalog`, `Games` e `Programs`, não o `Learning.Application/Catalog` | é o modelo do módulo, com as regras que não precisam de banco ([PR 439](https://github.com/healthfy-app/sipat-online/pull/439)) |
| `CaptionCues`, `CaptionSentences`, `CaptionSentence`, `SpeechSegment`, `SpeechWord` e `DubTiming` | `Learning.Domain/Captions/`, com `DubTiming` em `Learning.Domain/Dubs/`, não o `Learning.Infrastructure` | são regras de texto e de tempo. `WebVtt`, `CaptionNoise` e `CaptionLanguages` ficaram junto das legendas ([PR 446](https://github.com/healthfy-app/sipat-online/pull/446)). A dublagem ganhou pasta própria em cada camada no [PR 473](https://github.com/healthfy-app/sipat-online/pull/473). Quem fala em cada trecho (`SpeakingTurn`, `HeardPeople`) e com que voz (`IDubCast`: `OneVoice` ou `VideoCast`) está em `Learning.Domain/Dubs/` ([PR 475](https://github.com/healthfy-app/sipat-online/pull/475)) |
| as rotas (`PlatformCourseCatalogEndpoints`, `LearningEngagementEndpoints`, `TrainingEditorEndpoints`, `GameRankingEndpoints`, `CourseCategoryEndpoints` e `PlaybackQualityDashboardEndpoints`) | deixaram de existir: as rotas estão em 22 pastas de `Learning.Endpoints`. O que várias usam está em `Shared/` (`MediaFiles`, `PictureForm` e `VideoRelay`) | a tabela criava uma pasta para cada arquivo antigo, e esses arquivos juntavam assuntos diferentes |
| os adaptadores (`Ef*`, R2, ffmpeg, Workers AI e PDF) | `Learning.Infrastructure/<Assunto>/`, não `Persistence/` nem `Adapters/` | cada pasta registra o que usa (`CatalogServices`, `DistributionServices` e outros), e o `LearningModule` é a lista das áreas ([PR 442](https://github.com/healthfy-app/sipat-online/pull/442)) |
| `ILearningStore` | `Participation` (`IDeliveredDays` e `ILessonProgressStore`), `Reports` (`IParticipationReads`) e `Playback` (`IPlayableVideos` e `IPlaybackGrants`) | uma porta por assunto, com até 8 métodos. A antiga chegou a 23 ([PR 442](https://github.com/healthfy-app/sipat-online/pull/442)) |
| `IPlatformCourseCatalogStore` | `ICourseStore`, `ICourseReads`, `ICourseCoverStore`, `IVideoLibraryStore`, `IVideoLibraryReads` e `IVideoPictureStore` | tinha 21 métodos, com um adaptador de 724 linhas ([PR 439](https://github.com/healthfy-app/sipat-online/pull/439)) |
| `ILearningEngagementStore` | `ICertificateStore`, `ICertificateLogoStore`, `ICompanyCertificateQueries` e `IActivityStore` | certificado e jogo do dia são assuntos diferentes ([PR 438](https://github.com/healthfy-app/sipat-online/pull/438)) |
| `IGameModuleStore` e `IDirectVideoUploadStore` | `IGameReads` e `IGameStore`; o envio em partes foi para `IChunkedVideoUploadStore` | tinham 9 métodos cada uma ([PR 439](https://github.com/healthfy-app/sipat-online/pull/439) e [PR 440](https://github.com/healthfy-app/sipat-online/pull/440)) |
| quem entra numa coisa da empresa | três portas de entrada no Application: `CompanyTrainingDoor`, `CompanyGameDoor` e `CertificateTemplateDoor`. A da operação é `CompanyLearningAccess`, em `Reach/` | quem entra, para quê e em que ordem as recusas saem ficam num lugar só. A permissão que as duas primeiras abrem (`CatalogAccessGrant`) vale para aquele treinamento ou aquele jogo ([PR 440](https://github.com/healthfy-app/sipat-online/pull/440)) |
| o que um treinamento tem (títulos, vídeos e jogos) | `TrainingGrid`, com `GridChange`, `GridLesson` e `GamePlaces`, em `Learning.Domain/Catalog/`. Os dias são uma leitura dela (`GridDays` e `DaySpan`, em `Programs/`). `ITrainingGrids` (`EfTrainingGrids`) lê e grava a grade inteira | o editor da operação e o quadro de dias da empresa mudam a mesma coisa. Um adaptador tomou o lugar de oito, que tinham regra dentro ([PR 443](https://github.com/healthfy-app/sipat-online/pull/443)) |
| a mudança de um dia já entregue | `DayPlan` e `ExtrasPlan`, em `Learning.Application/Distribution/` | decidem o que entra, o que sai e o que fica, e um adaptador só aplica. Antes, a decisão era tomada durante a gravação ([PR 443](https://github.com/healthfy-app/sipat-online/pull/443)) |
| `TrainingCheckpoints` | `ITrainingCheckpoints` (`EfTrainingCheckpoints`) e `ModelCheckpoints` | ler e gravar os jogos no meio do vídeo é da porta. Que o vídeo chega com os jogos do modelo da operação é regra do Application ([PR 443](https://github.com/healthfy-app/sipat-online/pull/443)) |
| a mudança num treinamento da empresa | `ProgramChange` (a mudança e a linha dela no histórico, `ProgramAct`), `ProgramLaunching` e `ProgramLaunch` (o que pode ir ao ar hoje) e `ProgramRelease` (o treinamento e os dias, os dois ou nenhum), em `Learning.Application/Programs/` | uma mudança e o histórico dela gravam juntos, e um dia que não pôde ser entregue deixa o treinamento como estava ([PR 450](https://github.com/healthfy-app/sipat-online/pull/450)) |
| `AudienceReach` | `Learning.Application/Audiences/`, com `AudienceRules` e `TrainingAudience`, não o `Learning.Infrastructure` | o que um coordenador lê e muda do público de um treinamento é decidido sem banco ([PR 442](https://github.com/healthfy-app/sipat-online/pull/442)) |
| `GameRankingService` e os tipos dele | dividido em `Ranking` (quem está em que lugar) e `GameMetrics` (como foi cada jogo e cada pergunta) | são duas perguntas, com regras próprias ([PR 441](https://github.com/healthfy-app/sipat-online/pull/441)) |
| a memória curta do ranking e do sorteio | `IShortMemory` (`ShortMemory`), na raiz do Application e da Infrastructure | cada um tinha a sua versão da mesma ideia: um lê, e os outros esperam a leitura dele ([PR 441](https://github.com/healthfy-app/sipat-online/pull/441)) |
| `CatalogVideoPlaybackProvider`, `IVideoPlaybackProvider` e `IPlaybackEvidenceVerifier` | `CatalogPlayback` e as duas portas, em `Learning.Application/Playback/`, não `Adapters/` | que versões, legendas e dublagens entregar, e o que uma sessão aceita como visto, são decisões ([PR 442](https://github.com/healthfy-app/sipat-online/pull/442)) |
| como o arquivo de um vídeo chega a quem assiste | `VideoHandover` e `VideoDelivery`, em `Learning.Application/Videos/` | link do armazenamento ou entrega pela API: a mesma decisão estava em cinco rotas ([PR 437](https://github.com/healthfy-app/sipat-online/pull/437) e [PR 446](https://github.com/healthfy-app/sipat-online/pull/446)) |
| `VideoConversionProcessor`, `VideoConversionLease` e `EfVideoConversionQueue` | `Learning.Application/Conversion/`: a fila (`ConversionQueue`), a vez (`ConversionTurn`), a conversão (`ConversionRun`, `RenditionPlan` e `ConversionResults`) e a reserva do trabalho (`ConversionLease`). O SQL da fila está em `EfConversionJobs`, e o ffmpeg em `ConversionBench` | que versões fazer e quando tentar de novo são regras. O motivo de uma falha está em `ConversionErrors`: a frase para quem enviou e a causa técnica, em `ConversionError` ([PR 446](https://github.com/healthfy-app/sipat-online/pull/446)) |
| `VideoCaptionProcessor`, `VideoDubProcessor`, `WorkersAiError` e `WorkersAiLimitException` | `Captions/` (`CaptionTurn`, `CaptionMaking`, `CaptionResults` e `QueuePace`) e `Dubs/` (`DubMaking` e `DubResults`), no Application. Os três clientes do Workers AI usam uma chamada só, `WorkersAi`, na Infrastructure | fila, tentativas e espera são regra. Quando o motor recusa por estar cheio (`EngineBusyException`), o trabalho espera sem gastar tentativa. A falha que a operação pode ler é `WorkFailedException` ([PR 446](https://github.com/healthfy-app/sipat-online/pull/446)) |
| o que a operação muda à mão nas legendas e dublagens | `CaptionChanges`, em `Learning.Application/Captions/` | a mudança e a linha do histórico gravam juntas ([PR 453](https://github.com/healthfy-app/sipat-online/pull/453)) |
| `CertificateTemplates` e `CertificateArchiver` | o modelo da empresa em `ICertificateTemplateStore`, quem concluiu em `CertificateRules`, a emissão em `CertificateIssuing` e `CertificateAutoIssuer`, o arquivo dos PDFs em `Certificates/Archive/` e as listas da empresa em `CompanyCertificates/` | a pessoa e o trabalhador emitem pela mesma regra, uma vez só ([PR 438](https://github.com/healthfy-app/sipat-online/pull/438) e [PR 446](https://github.com/healthfy-app/sipat-online/pull/446)) |
| `CompanyQualityScope`, `QualityAggregate` e `VideoQualityRow` | saíram. `CompanyQualityReading` monta a qualidade de uma empresa, um corte de cada vez (`QualityDimension`), e `WorstPlayback` escolhe os piores casos | as somas são do PostgreSQL. A escolha e a classificação são do Application ([PR 446](https://github.com/healthfy-app/sipat-online/pull/446)) |
| `CertificateFontResolver` e `PdfAccentGlyphs` | `PdfFonts` e `PdfAccentGlyphs`, em `Infrastructure/SipatOnline.Infrastructure/Pdf/` | os PDFs da plataforma dividem as fontes ([PR 438](https://github.com/healthfy-app/sipat-online/pull/438)) |
| `CatalogVideoCopier`, `CatalogVideoCopyLine` e `CatalogVideoCopyStatus` | `Learning.Infrastructure/Videos/`, não o Application | só copiam arquivos de um armazenamento para outro |
| `LearningProgressOptions` | raiz do `Learning.Application`, não `Options/` na Infrastructure | diz quanto de um vídeo conta como visto, e quem usa é o Application (`ProgressSaving`) |
| `PlatformVideoUsage` e `PlatformVideoFile` | `VideoUsage`, em `Learning.Domain/Catalog/`, e `VideoDelivery` | onde um vídeo ainda é usado decide se ele pode sair ([PR 439](https://github.com/healthfy-app/sipat-online/pull/439)) |
| `SipatProgram`, `SipatProgramService`, `ISipatProgramStore`, `EfSipatProgramStore`, `LearningTrackDraft`, `LearningDraftLesson`, `LearningTrackSummary` e os pedidos e respostas das rotas que os usavam | saíram com 16 rotas ([PR 464](https://github.com/healthfy-app/sipat-online/pull/464)). A entidade `SipatProgramEntity` fica até a próxima subida para produção | nenhuma tela chamava, e elas gravavam as mesmas tabelas sem as esperas do caminho de hoje |
| as entidades | `Persistence/Learning/`, em oito pastas por assunto: `Audiences`, `Catalog`, `Certificates`, `Distribution`, `Draws`, `Games`, `Participation` e `Videos` | são 40, e a pasta diz o assunto. O dono é o módulo que grava a tabela ([PR 454](https://github.com/healthfy-app/sipat-online/pull/454)) |
| novos | os registros `LearningModule` e `LearningVideoModule`; `GamesOfTraining` (os jogos que um treinamento pode ter), `SnapshotGame` (o jogo dentro de um dia entregue), `CourseDetailsChange` (os dados do conteúdo e o nome do treinamento que o mostra, juntos), `VideoAcceptance` (o que se confere antes do arquivo), `ChangeableVideos`, `CompanyVideoRoom` e `GameScoreCeiling` (o máximo de pontos que um jogo pode dar). Os sorteios (`Draws`) nasceram depois deste mapa: `DrawTicket` tira um bilhete, e `IDrawOutlines` lê a lista sem trazer a urna inteira | regra que estava repetida ou dentro de uma rota passou a ter um nome |

## Fase 4 — Host, comum e dados de demonstração

| Tipo | Espécie | Hoje em | Vai para | O que muda |
| --- | --- | --- | --- | --- |
| `ApiAntiforgeryMiddleware` | class | `Api/SipatOnline.Api/ApiAntiforgeryMiddleware.cs` | `Api/SipatOnline.Api/Middleware/ApiAntiforgeryMiddleware.cs` | muda de pasta ou projeto; mensagens para o catálogo do módulo (1) |
| `ClientAbortMiddleware` | class | `Api/SipatOnline.Api/ClientAbortMiddleware.cs` | `Api/SipatOnline.Api/Middleware/ClientAbortMiddleware.cs` | muda de pasta ou projeto |
| `ClientErrorEndpoints` | class | `Api/SipatOnline.Api/Endpoints/ClientErrorEndpoints.cs` | `Api/SipatOnline.Api/Endpoints/ClientError/ClientErrorEndpoints.cs` | arquivo fica só com ele; muda de pasta ou projeto; rota sem banco: chama caso de uso |
| `ClientErrorReport` | record | `Api/SipatOnline.Api/Endpoints/ClientErrorEndpoints.cs` | `Api/SipatOnline.Api/Endpoints/ClientError/ClientErrorReport.cs` | arquivo próprio; muda de pasta ou projeto |
| `LightPicture` | class | `Api/SipatOnline.Api/Endpoints/LightPicture.cs` | `Api/SipatOnline.Api/Endpoints/Pictures/LightPicture.cs` | arquivo fica só com ele; muda de pasta ou projeto; prazos fixos para Options (3) |
| `LightPictureConverter` | class | `Api/SipatOnline.Api/Endpoints/LightPicture.cs` | `Api/SipatOnline.Api/Endpoints/Pictures/LightPictureConverter.cs` | arquivo próprio; muda de pasta ou projeto |
| `VersionedPicture` | class | `Api/SipatOnline.Api/Endpoints/VersionedPicture.cs` | `Api/SipatOnline.Api/Endpoints/Pictures/VersionedPicture.cs` | muda de pasta ou projeto |
| `VitalMeasurement` | record | `Api/SipatOnline.Api/Endpoints/WebVitalsEndpoints.cs` | `Api/SipatOnline.Api/Endpoints/WebVitals/VitalMeasurement.cs` | arquivo próprio; muda de pasta ou projeto |
| `VitalsReport` | record | `Api/SipatOnline.Api/Endpoints/WebVitalsEndpoints.cs` | `Api/SipatOnline.Api/Endpoints/WebVitals/VitalsReport.cs` | arquivo próprio; muda de pasta ou projeto |
| `WebVitalsEndpoints` | partial class | `Api/SipatOnline.Api/Endpoints/WebVitalsEndpoints.cs` | `Api/SipatOnline.Api/Endpoints/WebVitals/WebVitalsEndpoints.cs` | arquivo fica só com ele; muda de pasta ou projeto; mensagens para o catálogo do módulo (2) |
| `LoginAttemptLimiter` | class | `Api/SipatOnline.Api/LoginAttemptLimiter.cs` | `Api/SipatOnline.Api/Security/LoginAttemptLimiter.cs` | muda de pasta ou projeto; prazos fixos para Options (1) |
| `Observability` | class | `Api/SipatOnline.Api/Observability.cs` | `Api/SipatOnline.Api/Hosting/Observability.cs` | arquivo fica só com ele; muda de pasta ou projeto |
| `ObservabilityContextMiddleware` | class | `Api/SipatOnline.Api/Observability.cs` | `Api/SipatOnline.Api/Hosting/ObservabilityContextMiddleware.cs` | arquivo próprio; muda de pasta ou projeto |
| `SkipBackgroundDatabaseSampler` | class | `Api/SipatOnline.Api/Observability.cs` | `Api/SipatOnline.Api/Hosting/SkipBackgroundDatabaseSampler.cs` | arquivo próprio; muda de pasta ou projeto |
| `PlatformCompanyContextMiddleware` | class | `Api/SipatOnline.Api/PlatformCompanyContextMiddleware.cs` | `Api/SipatOnline.Api/Middleware/PlatformCompanyContextMiddleware.cs` | muda de pasta ou projeto; mensagens para o catálogo do módulo (2) |
| `Program` | partial class | `Api/SipatOnline.Api/Program.cs` | `Api/SipatOnline.Api/Program.cs` | prazos fixos para Options (3); mensagens para o catálogo do módulo (2) |
| `TenantAuthorizationMiddleware` | class | `Api/SipatOnline.Api/TenantAuthorizationMiddleware.cs` | `Api/SipatOnline.Api/Middleware/TenantAuthorizationMiddleware.cs` | muda de pasta ou projeto; mensagens para o catálogo do módulo (1) |
| `TenantResolutionMiddleware` | class | `Api/SipatOnline.Api/TenantResolutionMiddleware.cs` | `Api/SipatOnline.Api/Middleware/TenantResolutionMiddleware.cs` | muda de pasta ou projeto; mensagens para o catálogo do módulo (1) |
| `AuditEntryEntity` | class | `Infrastructure/SipatOnline.Infrastructure/Auditing/AuditEntryEntity.cs` | `Infrastructure/SipatOnline.Infrastructure/Auditing/AuditEntryEntity.cs` | fica como está |
| `AuditEntryEntityConfiguration` | class | `Infrastructure/SipatOnline.Infrastructure/Auditing/AuditEntryEntityConfiguration.cs` | `Infrastructure/SipatOnline.Infrastructure/Auditing/AuditEntryEntityConfiguration.cs` | fica como está |
| `EfAuditTrail` | class | `Infrastructure/SipatOnline.Infrastructure/Auditing/EfAuditTrail.cs` | `Infrastructure/SipatOnline.Infrastructure/Auditing/EfAuditTrail.cs` | fica como está |
| `DatabaseInitializer` | class | `Infrastructure/SipatOnline.Infrastructure/DatabaseInitializer.cs` | `Infrastructure/SipatOnline.Infrastructure/Persistence/DatabaseInitializer.cs` | muda de pasta ou projeto; dividir (316 linhas) |
| `DataProtectionSetup` | class | `Infrastructure/SipatOnline.Infrastructure/DataProtectionSetup.cs` | `Infrastructure/SipatOnline.Infrastructure/Security/DataProtectionSetup.cs` | muda de pasta ou projeto; prazos fixos para Options (1) |
| `EfApplicationUnitOfWork` | class | `Infrastructure/SipatOnline.Infrastructure/EfApplicationUnitOfWork.cs` | `Infrastructure/SipatOnline.Infrastructure/Persistence/EfApplicationUnitOfWork.cs` | muda de pasta ou projeto |
| `HttpCurrentActor` | class | `Infrastructure/SipatOnline.Infrastructure/HttpCurrentActor.cs` | `Infrastructure/SipatOnline.Infrastructure/Context/HttpCurrentActor.cs` | muda de pasta ou projeto |
| `InfrastructureServiceCollectionExtensions` | class | `Infrastructure/SipatOnline.Infrastructure/InfrastructureServiceCollectionExtensions.cs` | `Infrastructure/SipatOnline.Infrastructure/InfrastructureServiceCollectionExtensions.cs` | vira um registro por módulo; dividir (527 linhas); prazos fixos para Options (7); mensagens para o catálogo do módulo (1) |
| `DevelopmentCatalogVideoProvider` | class | `Infrastructure/SipatOnline.Infrastructure/Learning/DevelopmentCatalogVideoProvider.cs` | `Infrastructure/SipatOnline.DevelopmentData/Learning/DevelopmentCatalogVideoProvider.cs` | sai para o projeto de dados de demonstração |
| `DevelopmentDemoPresentationInitializer` | class | `Infrastructure/SipatOnline.Infrastructure/Learning/DevelopmentDemoPresentationInitializer.cs` | `Infrastructure/SipatOnline.DevelopmentData/Learning/DevelopmentDemoPresentationInitializer.cs` | sai para o projeto de dados de demonstração; dividir (586 linhas); filtro de empresa à mão sai com o filtro global (1) |
| `DevelopmentEngagementInitializer` | class | `Infrastructure/SipatOnline.Infrastructure/Learning/DevelopmentEngagementInitializer.cs` | `Infrastructure/SipatOnline.DevelopmentData/Learning/DevelopmentEngagementInitializer.cs` | sai para o projeto de dados de demonstração; filtro de empresa à mão sai com o filtro global (1) |
| `DevelopmentLearningSampleInitializer` | class | `Infrastructure/SipatOnline.Infrastructure/Learning/DevelopmentLearningSampleInitializer.cs` | `Infrastructure/SipatOnline.DevelopmentData/Learning/DevelopmentLearningSampleInitializer.cs` | sai para o projeto de dados de demonstração; dividir (396 linhas) |
| `DevelopmentSampleParticipantOptions` | class | `Infrastructure/SipatOnline.Infrastructure/Learning/DevelopmentSampleParticipantOptions.cs` | `Infrastructure/SipatOnline.DevelopmentData/Learning/DevelopmentSampleParticipantOptions.cs` | sai para o projeto de dados de demonstração |
| `DevelopmentSampleVideoProvider` | class | `Infrastructure/SipatOnline.Infrastructure/Learning/DevelopmentSampleVideoProvider.cs` | `Infrastructure/SipatOnline.DevelopmentData/Learning/DevelopmentSampleVideoProvider.cs` | sai para o projeto de dados de demonstração; prazos fixos para Options (1); URL para configuração (4) |
| `PlatformDbContext` | class | `Infrastructure/SipatOnline.Infrastructure/PlatformDbContext.cs` | `Infrastructure/SipatOnline.Infrastructure/Persistence/PlatformDbContext.cs` | muda de pasta ou projeto |
| `PlatformDbContextFactory` | class | `Infrastructure/SipatOnline.Infrastructure/PlatformDbContextFactory.cs` | `Infrastructure/SipatOnline.Infrastructure/Persistence/PlatformDbContextFactory.cs` | muda de pasta ou projeto |
| `PlatformOperatorAccountOptions` | class | `Infrastructure/SipatOnline.Infrastructure/PlatformOperatorOptions.cs` | `Infrastructure/SipatOnline.Infrastructure/Configuration/PlatformOperatorAccountOptions.cs` | arquivo próprio; muda de pasta ou projeto |
| `PlatformOperatorOptions` | class | `Infrastructure/SipatOnline.Infrastructure/PlatformOperatorOptions.cs` | `Infrastructure/SipatOnline.Infrastructure/Configuration/PlatformOperatorOptions.cs` | arquivo fica só com ele; muda de pasta ou projeto |
| `IRequestTenantContext` | interface | `Infrastructure/SipatOnline.Infrastructure/RequestTenantContext.cs` | `Infrastructure/SipatOnline.Infrastructure/Context/IRequestTenantContext.cs` | arquivo próprio; muda de pasta ou projeto |
| `RequestTenantContext` | class | `Infrastructure/SipatOnline.Infrastructure/RequestTenantContext.cs` | `Infrastructure/SipatOnline.Infrastructure/Context/RequestTenantContext.cs` | arquivo fica só com ele; muda de pasta ou projeto |
| `TenantRuntimeOptions` | class | `Infrastructure/SipatOnline.Infrastructure/TenantRuntimeOptions.cs` | `Infrastructure/SipatOnline.Infrastructure/Configuration/TenantRuntimeOptions.cs` | muda de pasta ou projeto |

### O que a Fase 4 decidiu diferente da tabela

Dos 39 tipos da tabela, 25 estão no destino previsto, 9 estão em outra pasta e 5 nomes deixaram de existir. A maior parte desta seção é o que a tabela não previa: as peças comuns, que os módulos repetiam.

| Tipo | Ficou em | Por quê |
| --- | --- | --- |
| `LightPicture` e `VersionedPicture` | raiz do `SipatOnline.BuildingBlocks.Endpoints`, não o Api. `LightPictureConverter` foi para `Infrastructure/SipatOnline.Infrastructure/Pictures/` | quem responde imagem são as rotas dos módulos, e módulo não depende do Api. A conversão usa o ffmpeg |
| `LoginAttemptLimiter` | `Identity.Infrastructure/Security/` | decidido na Fase 3b-3 |
| `ObservabilityContextMiddleware` | `Api/SipatOnline.Api/Middleware/`, não `Hosting/` | é um passo do pedido, como os outros dessa pasta |
| `PlatformOperatorOptions` e `PlatformOperatorAccountOptions` | `Identity.Infrastructure/Seeds/`, não a Infrastructure comum | as contas da operação são do Identity, que as cria quando o banco é preparado (`PlatformOperatorsSeed`) |
| `DataProtectionSetup` | `DataProtectionKeySeed`, em `Infrastructure/SipatOnline.Infrastructure/Security/`, ao lado do registro das chaves (`KeyRingServices`) | a primeira chave passou a ser criada como o resto do que o banco precisa ter no começo |
| `DatabaseInitializer` | aplica as migrations e roda cada `IDatabaseSeed` | ele conhecia as tabelas de todos os módulos. Agora cada módulo diz com o que começa ([PR 451](https://github.com/healthfy-app/sipat-online/pull/451)) |
| `DevelopmentCatalogVideoProvider` e `DevelopmentSampleVideoProvider` | `SipatOnline.DevelopmentData/Videos/`, não `Learning/` | o projeto de demonstração tem uma pasta por assunto |
| `DevelopmentDemoPresentationInitializer`, `DevelopmentEngagementInitializer`, `DevelopmentLearningSampleInitializer` e `DevelopmentSampleParticipantOptions` | `DemoPresentationSeed`, `DemoGamesSeed` com `DemoActivities`, `LearningSampleSeed` e `SampleParticipantOptions` | os três primeiros rodam como `IDatabaseSeed`, só em desenvolvimento ([PR 451](https://github.com/healthfy-app/sipat-online/pull/451)) |
| `InfrastructureServiceCollectionExtensions` | continua, com sete chamadas | registra só o que é de todos. Cada módulo registra o que é dele |
| as entidades e as configurações delas | `Persistence/<Módulo>/`, na Infrastructure comum: 75 entidades, um tipo por arquivo | a pasta é a do módulo que grava a tabela, mesmo quando o esquema do banco tem o nome de outro. O público do treinamento, por exemplo, está no esquema `sipats` e na pasta do Learning ([PR 454](https://github.com/healthfy-app/sipat-online/pull/454)) |
| `CompanyFilter` | `Persistence/`, com o `PlatformDbContext` | ficou na raiz da Infrastructure até o [PR 454](https://github.com/healthfy-app/sipat-online/pull/454) |

Peças comuns que não estavam no mapa:

| Peça | Onde está | O que faz |
| --- | --- | --- |
| `AuditedChange` e `AuditLines` | `BuildingBlocks.Application` | a mudança e as linhas dela no histórico gravam na mesma transação: uma linha para cada coisa que mudou, nenhuma quando nada mudou ([PR 455](https://github.com/healthfy-app/sipat-online/pull/455)) |
| `IAuditTrail.Queue` e `IAuditTrail.KeepAsync` | `BuildingBlocks.Application` | a linha vai com a gravação de quem chamou, ou é gravada na hora. Eram dois nomes parecidos ([PR 467](https://github.com/healthfy-app/sipat-online/pull/467)) |
| `Done` | `BuildingBlocks.Domain` | a resposta do caso de uso que não tem o que devolver. Era um `true` que nunca era `false` ([PR 455](https://github.com/healthfy-app/sipat-online/pull/455)) |
| `Page<T>` e `PageRequest` | `BuildingBlocks.Application` | as listas longas, de 100 em 100, ou com o teto que a lista disser ([PR 455](https://github.com/healthfy-app/sipat-online/pull/455)) |
| `PlanErrors` e `PlanRefusal` | `BuildingBlocks.Application/Plans` | o que se diz de um plano que não existe, e a recusa do que o plano não tem, com o plano que tem |
| `WhenCompanyCloses` (`ClosedCompany` e `StillAnswers`) | `BuildingBlocks.Endpoints` | a rota diz quem ela ainda atende depois do último dia da empresa. Sem marca, só o administrador, e só para ler ([PR 455](https://github.com/healthfy-app/sipat-online/pull/455)) |
| `AfterCommit` | `Persistence/`, na Infrastructure comum | o cache é esquecido depois que a mudança está no banco. Antes disso, outro pedido podia guardar de novo o valor velho ([PR 455](https://github.com/healthfy-app/sipat-online/pull/455)) |
| `SearchPattern` | `Persistence/`, na Infrastructure comum | o texto da busca, com os sinais que o banco leria como comando ([PR 466](https://github.com/healthfy-app/sipat-online/pull/466)) |
| `RetentionWorker` e `IRetention` | `Retention/`, na Infrastructure comum, e `BuildingBlocks.Application` | um trabalhador só, e cada módulo diz o que apaga e quando ([PR 444](https://github.com/healthfy-app/sipat-online/pull/444)) |
| `ITrainingWindow` | `Sipats.Contracts`, com a regra em `TrainingWindow`, no Application do Sipats | numa empresa com prazo, o treinamento encerrado não muda mais, e nenhum termina depois do último dia dela ([PR 455](https://github.com/healthfy-app/sipat-online/pull/455)) |
| `ShownBranding` e `ICompanyLooks` | `Tenancy.Application/Branding` e `Tenancy.Contracts` | que logo e que cor a empresa mostra no plano dela. Os outros módulos perguntam pelo contrato ([PR 466](https://github.com/healthfy-app/sipat-online/pull/466)) |

### A vez de cada mudança

Quando duas pessoas mudam a mesma coisa, uma espera a outra. Quem muda segura antes a linha da tabela abaixo, na transação da mudança, e só depois lê o que precisa para decidir. A linha é solta no fim da transação.

A ordem é sempre a mesma: o treinamento, o conteúdo dele e os dias ([PR 457](https://github.com/healthfy-app/sipat-online/pull/457)). A empresa vem antes dos dias, e os dias vão em ordem de identificador ([PR 461](https://github.com/healthfy-app/sipat-online/pull/461)). Sem ordem fixa, duas mudanças poderiam ficar presas, uma esperando pela outra.

| O que muda | Quem segura | O que fica seguro |
| --- | --- | --- |
| um treinamento da empresa: datas, público, dias, publicação e exclusão | `ISipatEventStore.HoldAsync`, no Sipats. O Learning pede por `ITrainingRecords` (`HoldAsync` e `HoldByContentAsync`) | a linha do treinamento, em `sipats."SipatEvents"` |
| o conteúdo de um treinamento: vídeos, jogos e capa | `ITrainingGrids.HoldAsync` | a linha do treinamento, se houver, e depois a do conteúdo, em `learning."PlatformCourses"` |
| os dias já entregues | `DayTurn`: `OfChangeAsync` para quem muda, `OfParticipantAsync` para quem responde um jogo ou começa um vídeo. Antes dos dias, `IDayTracks.HoldAsync` segura a empresa | nenhuma linha de dia: é uma trava do banco para cada dia (`pg_advisory_xact_lock`). Os participantes dividem a mesma, e só a mudança do dia espera por eles |
| os sorteios de um treinamento | `DrawTurn` e, no sorteio marcado, `IScheduledDrawStore.HoldAsync` | uma trava do banco para cada treinamento, e a linha do sorteio marcado |
| os jogos que entram num treinamento | `GamesInUse.HoldAsync` | as linhas dos jogos, em ordem de identificador, para nenhum ser excluído no meio |
| a categoria de um treinamento | `ICategoryStore.HoldAsync` | a linha da categoria, para ela não ser excluída no meio |
| o modelo do certificado | `ICertificateTemplateStore.HoldAsync` | a linha da empresa, em `tenancy."Tenants"` |
| o espaço dos vídeos da empresa | `ICompanyVideoAccounts.HoldAsync` | a linha da empresa: o espaço é conferido dentro da gravação |
| a renovação do prazo | `ICompanySettingsStore.HoldAsync` | a linha da empresa: a segunda renovação soma os dias dela à primeira |
| a entrada de pessoas numa empresa com limite | `ICompanySeats.RefusalAsync` | a linha da empresa. Quem não tem limite não espera |
| quem administra, quem coordena e quem tem acesso numa empresa | `CompanyLevels.LockCompanyAsync` | a linha da empresa: duas mudanças juntas podiam deixá-la sem nenhum administrador |
| a unidade e o setor de muitas pessoas de uma vez | `IParticipantRecordStore.HoldAsync` | as linhas das pessoas, em ordem de identificador |
| os pedidos do autocadastro | `ISignupDecisionStore.HoldAsync` | as linhas dos pedidos, em ordem de identificador |
| uma mensagem do chat, um comentário ou um pedido da Ajuda | `IChatPosts.HoldAsync`, `ICommentStore.HoldAsync` e `IHelpRequestStore.HoldAsync` | a linha dela |
| o progresso num vídeo e a sessão de quem assiste | `ILessonProgressStore.HoldAsync` e `IPlaybackGrants.HoldAsync` | a linha da pessoa naquele vídeo e a linha da sessão |
| a exclusão de um vídeo | `IVideoLibraryStore.HoldAsync` | a linha do vídeo |

Três casos não esperam por uma linha:

- **Certificado:** a pessoa e o trabalhador podem emitir ao mesmo tempo. O `EfCertificateStore` usa uma transação serializável e tenta até três vezes, e sai um certificado só.
- **Conversão de vídeo e e-mail do site:** o `EfConversionJobs` e o `EfSiteMailOutbox` pulam o trabalho que outro processo já pegou (`FOR UPDATE SKIP LOCKED`).
- **Pagamento de um pedido do site:** a vez fica na memória do servidor (`OrderTurns`), pelo [ADR 0003](../../adr/0003-vez-do-pedido-na-memoria.md).

### Rotas aposentadas

Em relação ao que estava em produção antes da 1.71.0, saíram 20 rotas e entraram três assuntos. Nenhuma tela da `dev` chama as que saíram. O que vale é o contrato, em `tests/SipatOnline.IntegrationTests/Baselines/route-contract.txt`.

| Rota | Para que servia | PR |
| --- | --- | --- |
| `GET /api/admin/learning/tracks`, `GET /api/admin/learning/tracks/{id}/draft`, `POST /api/admin/learning/tracks/{id}/lessons`, `POST /api/admin/learning/tracks/{id}/revisions`, `POST /api/admin/learning/tracks/{id}/publish`, `POST /api/admin/learning/tracks/{id}/assignments` e `POST /api/admin/sipats/{id}/tracks` | montar um dia à mão. Hoje o dia nasce do quadro de dias | [PR 464](https://github.com/healthfy-app/sipat-online/pull/464) |
| `GET`, `POST`, `PUT` e `DELETE` de `/api/platform/catalog/programs` | os programas do catálogo, que viraram os treinamentos prontos | [PR 464](https://github.com/healthfy-app/sipat-online/pull/464) |
| `GET /api/platform/companies/{id}/learning`, `POST /api/platform/companies/{id}/learning/sipats/{id}/courses/{id}` e `POST /api/platform/companies/{id}/learning/sipats/{id}/programs/{id}` | distribuir um conteúdo por fora do quadro de dias | [PR 464](https://github.com/healthfy-app/sipat-online/pull/464) |
| `PUT /api/platform/catalog/courses/{id}/videos` | gravar os vídeos por fora do quadro de dias | [PR 464](https://github.com/healthfy-app/sipat-online/pull/464) |
| `PUT /api/platform/catalog/videos/{id}/captions/{language}/disabled` | desligar a legenda em outro idioma. A de português continua | [PR 464](https://github.com/healthfy-app/sipat-online/pull/464) |
| `PUT /api/platform/catalog/videos/{id}/subjects` | os assuntos de um vídeo. A tela usa a rota de vários vídeos, também para um | [PR 457](https://github.com/healthfy-app/sipat-online/pull/457) |
| `GET /api/admin/users` e `PUT /api/admin/registry/rules` | a lista antiga de pessoas e as regras do cadastro | [PR 462](https://github.com/healthfy-app/sipat-online/pull/462) |
| `POST /api/admin/sipats/{id}/publish` | publicar sem entregar os dias. Quem publica é `POST /api/admin/sipats/{id}/plan/launch` | [PR 466](https://github.com/healthfy-app/sipat-online/pull/466) |

Entraram `GET /api/platform/companies/{id}`, que responde uma empresa sem baixar a lista de todas ([PR 466](https://github.com/healthfy-app/sipat-online/pull/466)); `PUT /api/platform/catalog/videos/{id}/dubs/{idioma}/people/{pessoa}`, que troca a voz de uma pessoa da dublagem ([PR 475](https://github.com/healthfy-app/sipat-online/pull/475)); e os endereços da página da API, em `/api/platform/docs` ([PR 478](https://github.com/healthfy-app/sipat-online/pull/478)).

## Front: arquivo a arquivo (trilha F1 a F5)

No front os componentes são funções, então o mapa é por arquivo: 321 arquivos, 153 com alguma ação. Cores fixas: 417 em 75 arquivos. Planos escritos à mão: 78 em 20 arquivos. `fetch` fora do `api.ts`: 5 em 5 arquivos.

| Pasta | Arquivo | Linhas | Vai para | O que muda (fase) |
| --- | --- | --- | --- | --- |
| (raiz) | `AchievementMark.tsx` | 6 | `learning/AchievementMark.tsx` | mudar para a pasta da área (F2) |
| (raiz) | `AdminComponents.tsx` | 113 | `components/admin/AdminComponents.tsx` | mudar para a pasta da área (F2); um componente exportado por arquivo (5) (F2) |
| (raiz) | `api.ts` | 2865 | `api/<área>.ts (api/index.ts reexporta)` | dividir por área, com reexport (F1); planos do catálogo único (4) (F2) |
| (raiz) | `App.tsx` | 1085 | `app/ (rotas, LoginPage, ProtectedPortal, um por arquivo)` | separar rotas, login e portal (F1); planos do catálogo único (1) (F2); hooks de dados (9 useEffect) (F3); cores do tema em vez de #hex (2) (F5) |
| (raiz) | `branding.ts` | 115 | `branding/branding.ts` | mudar para a pasta da área (F2); cores do tema em vez de #hex (5) (F5) |
| (raiz) | `BrandingPage.tsx` | 55 | `branding/BrandingPage.tsx` | mudar para a pasta da área (F2) |
| (raiz) | `CertificatesPage.tsx` | 68 | `certificates/CertificatesPage.tsx` | mudar para a pasta da área (F2) |
| (raiz) | `CertificateTemplatePage.tsx` | 333 | `certificates/CertificateTemplatePage.tsx` | mudar para a pasta da área (F2); dividir (333 linhas) (F3); cores do tema em vez de #hex (7) (F5) |
| (raiz) | `CompanyCertificateLogoPanel.tsx` | 74 | `certificates/CompanyCertificateLogoPanel.tsx` | mudar para a pasta da área (F2) |
| (raiz) | `courseCover.ts` | 11 | `courseCatalog/courseCover.ts` | mudar para a pasta da área (F2) |
| (raiz) | `CourseDialog.tsx` | 31 | `courseCatalog/CourseDialog.tsx` | mudar para a pasta da área (F2) |
| (raiz) | `ExternalVideoPreview.tsx` | 25 | `videoLibrary/ExternalVideoPreview.tsx` | mudar para a pasta da área (F2); um componente exportado por arquivo (3) (F2) |
| (raiz) | `GamePlayer.tsx` | 100 | `games/GamePlayer.tsx` | mudar para a pasta da área (F2) |
| (raiz) | `gamificationGames.ts` | 20 | `games/gamificationGames.ts` | mudar para a pasta da área (F2) |
| (raiz) | `imageEdgeColor.ts` | 28 | `lib/imageEdgeColor.ts` | mudar para a pasta da área (F2) |
| (raiz) | `LearningActivitiesPanel.tsx` | 207 | `learning/LearningActivitiesPanel.tsx` | mudar para a pasta da área (F2); hooks de dados (5 useEffect) (F3) |
| (raiz) | `LearningPage.tsx` | 28 | `learning/LearningPage.tsx` | mudar para a pasta da área (F2) |
| (raiz) | `LoadingState.tsx` | 24 | `components/LoadingState.tsx` | mudar para a pasta da área (F2) |
| (raiz) | `main.tsx` | 27 | `main.tsx` | fica como está |
| (raiz) | `participantCsv.ts` | 58 | `collaborators/participantCsv.ts` | mudar para a pasta da área (F2) |
| (raiz) | `ParticipantOutcomesPanel.tsx` | 48 | `dashboard/ParticipantOutcomesPanel.tsx` | mudar para a pasta da área (F2) |
| (raiz) | `participantProgress.ts` | 189 | `learning/participantProgress.ts` | mudar para a pasta da área (F2) |
| (raiz) | `participantReports.ts` | 56 | `dashboard/participantReports.ts` | mudar para a pasta da área (F2) |
| (raiz) | `PlatformCompaniesPage.tsx` | 6 | `companies/PlatformCompaniesPage.tsx` | mudar para a pasta da área (F2) |
| (raiz) | `PlatformCompanyEmployeesPage.tsx` | 1 | `companies/PlatformCompanyEmployeesPage.tsx` | mudar para a pasta da área (F2) |
| (raiz) | `PlatformCoursesPage.tsx` | 196 | `courseCatalog/PlatformCoursesPage.tsx` | mudar para a pasta da área (F2); hooks de dados (4 useEffect) (F3) |
| (raiz) | `PlatformHomePage.tsx` | 1 | `dashboard/PlatformHomePage.tsx` | mudar para a pasta da área (F2) |
| (raiz) | `PlatformSettingsPage.tsx` | 57 | `settings/PlatformSettingsPage.tsx` | mudar para a pasta da área (F2) |
| (raiz) | `telemetry.ts` | 106 | `lib/telemetry.ts` | mudar para a pasta da área (F2); chamar a API só por api/<área> (1 fetch) (F1) |
| (raiz) | `TenantAppearancePage.tsx` | 408 | `branding/TenantAppearancePage.tsx` | mudar para a pasta da área (F2); um componente exportado por arquivo (2) (F2); dividir (408 linhas) (F3); cores do tema em vez de #hex (2) (F5) |
| (raiz) | `TenantLearningDashboardPage.tsx` | 828 | `dashboard/TenantLearningDashboardPage.tsx` | mudar para a pasta da área (F2); dividir (828 linhas) (F3); hooks de dados (5 useEffect) (F3); cores do tema em vez de #hex (1) (F5) |
| (raiz) | `testSession.ts` | 12 | `test/testSession.ts` | mudar para a pasta da área (F2) |
| (raiz) | `versionWatch.ts` | 46 | `lib/versionWatch.ts` | mudar para a pasta da área (F2); chamar a API só por api/<área> (1 fetch) (F1) |
| (raiz) | `VideoPreview.tsx` | 38 | `videoLibrary/VideoPreview.tsx` | mudar para a pasta da área (F2) |
| (raiz) | `videoVersions.ts` | 26 | `videoLibrary/videoVersions.ts` | mudar para a pasta da área (F2) |
| (raiz) | `vitals.ts` | 65 | `lib/vitals.ts` | mudar para a pasta da área (F2); chamar a API só por api/<área> (1 fetch) (F1) |
| chat | `chat/ChatLawPage.tsx` | 146 | `chat/ChatLawPage.tsx` | um componente exportado por arquivo (2) (F2) |
| chat | `chat/ChatOperationPage.tsx` | 232 | `chat/ChatOperationPage.tsx` | cores do tema em vez de #hex (3) (F5) |
| chat | `chat/chatSound.ts` | 96 | `chat/chatSound.ts` | fica como está |
| chat | `chat/ChatTaste.tsx` | 87 | `chat/ChatTaste.tsx` | cores do tema em vez de #hex (9) (F5) |
| chat | `chat/ChatWidget.tsx` | 523 | `chat/ChatWidget.tsx` | um componente exportado por arquivo (3) (F2); dividir (523 linhas) (F3); hooks de dados (7 useEffect) (F3); cores do tema em vez de #hex (11) (F5) |
| chat | `chat/help/AskChannel.tsx` | 185 | `chat/help/AskChannel.tsx` | um componente exportado por arquivo (3) (F2); hooks de dados (4 useEffect) (F3); cores do tema em vez de #hex (3) (F5) |
| chat | `chat/help/DeskChannel.tsx` | 124 | `chat/help/DeskChannel.tsx` | um componente exportado por arquivo (3) (F2); cores do tema em vez de #hex (1) (F5) |
| chat | `chat/help/FaqDialog.tsx` | 87 | `chat/help/FaqDialog.tsx` | fica como está |
| chat | `chat/help/FaqList.tsx` | 32 | `chat/help/FaqList.tsx` | cores do tema em vez de #hex (1) (F5) |
| chat | `chat/help/FaqPanel.tsx` | 128 | `chat/help/FaqPanel.tsx` | cores do tema em vez de #hex (1) (F5) |
| chat | `chat/help/HelpConversation.tsx` | 114 | `chat/help/HelpConversation.tsx` | cores do tema em vez de #hex (1) (F5) |
| chat | `chat/help/HelpPieces.tsx` | 95 | `chat/help/HelpPieces.tsx` | um componente exportado por arquivo (6) (F2); cores do tema em vez de #hex (2) (F5) |
| chat | `chat/help/helpText.ts` | 70 | `chat/help/helpText.ts` | fica como está |
| chat | `chat/help/kinds.ts` | 73 | `chat/help/kinds.ts` | fica como está |
| chat | `chat/help/subjects.ts` | 38 | `chat/help/subjects.ts` | fica como está |
| chat | `chat/help/SupportBadge.tsx` | 27 | `chat/help/SupportBadge.tsx` | cores do tema em vez de #hex (1) (F5) |
| chat | `chat/help/SupportReader.tsx` | 173 | `chat/help/SupportReader.tsx` | cores do tema em vez de #hex (2) (F5) |
| chat | `chat/parts.tsx` | 62 | `chat/parts.tsx` | um componente exportado por arquivo (3) (F2); cores do tema em vez de #hex (12) (F5) |
| chat | `chat/reportKinds.ts` | 7 | `chat/reportKinds.ts` | fica como está |
| collaborators | `collaborators/AccountDialogs.tsx` | 217 | `collaborators/AccountDialogs.tsx` | um componente exportado por arquivo (4) (F2) |
| collaborators | `collaborators/AddCollaboratorsDialog.tsx` | 351 | `collaborators/AddCollaboratorsDialog.tsx` | dividir (351 linhas) (F3); hooks de dados (4 useEffect) (F3) |
| collaborators | `collaborators/CertificatesRepositoryPage.tsx` | 212 | `collaborators/CertificatesRepositoryPage.tsx` | fica como está |
| collaborators | `collaborators/CollaboratorsPage.tsx` | 391 | `collaborators/CollaboratorsPage.tsx` | dividir (391 linhas) (F3) |
| collaborators | `collaborators/csvFile.ts` | 5 | `collaborators/csvFile.ts` | fica como está |
| collaborators | `collaborators/EditCollaboratorDialog.tsx` | 154 | `collaborators/EditCollaboratorDialog.tsx` | fica como está |
| collaborators | `collaborators/importSheet.ts` | 335 | `collaborators/importSheet.ts` | dividir (335 linhas) (F3) |
| collaborators | `collaborators/levels.tsx` | 18 | `collaborators/levels.tsx` | fica como está |
| collaborators | `collaborators/PlacementDialog.tsx` | 142 | `collaborators/PlacementDialog.tsx` | fica como está |
| collaborators | `collaborators/profileFilter.ts` | 18 | `collaborators/profileFilter.ts` | fica como está |
| collaborators | `collaborators/ProgressDialog.tsx` | 80 | `collaborators/ProgressDialog.tsx` | fica como está |
| collaborators | `collaborators/unitSectors.ts` | 13 | `collaborators/unitSectors.ts` | fica como está |
| collaborators | `collaborators/UnplacedNotice.tsx` | 65 | `collaborators/UnplacedNotice.tsx` | um componente exportado por arquivo (2) (F2) |
| comments | `comments/CommentsBadge.tsx` | 25 | `comments/CommentsBadge.tsx` | cores do tema em vez de #hex (1) (F5) |
| comments | `comments/CommentsPage.tsx` | 335 | `comments/CommentsPage.tsx` | dividir (335 linhas) (F3); cores do tema em vez de #hex (1) (F5) |
| comments | `comments/commentText.ts` | 24 | `comments/commentText.ts` | fica como está |
| comments | `comments/sampleComments.ts` | 36 | `comments/sampleComments.ts` | fica como está |
| comments | `comments/VideoComments.tsx` | 406 | `comments/VideoComments.tsx` | dividir (406 linhas) (F3); hooks de dados (5 useEffect) (F3); cores do tema em vez de #hex (8) (F5) |
| comments | `comments/VideoLikeButton.tsx` | 236 | `comments/VideoLikeButton.tsx` | hooks de dados (5 useEffect) (F3); cores do tema em vez de #hex (15) (F5) |
| comments | `comments/VideoLikesPage.tsx` | 503 | `comments/VideoLikesPage.tsx` | dividir (503 linhas) (F3); hooks de dados (4 useEffect) (F3); cores do tema em vez de #hex (16) (F5) |
| companies | `companies/AddAdministratorDialog.tsx` | 71 | `companies/AddAdministratorDialog.tsx` | fica como está |
| companies | `companies/CompaniesPage.tsx` | 382 | `companies/CompaniesPage.tsx` | planos do catálogo único (3) (F2); dividir (382 linhas) (F3) |
| companies | `companies/CompanyAddress.tsx` | 45 | `companies/CompanyAddress.tsx` | fica como está |
| companies | `companies/CompanyAvatar.tsx` | 31 | `companies/CompanyAvatar.tsx` | cores do tema em vez de #hex (4) (F5) |
| companies | `companies/CompanyContext.tsx` | 20 | `companies/CompanyContext.tsx` | fica como está |
| companies | `companies/companyContextMode.ts` | 9 | `companies/companyContextMode.ts` | fica como está |
| companies | `companies/CompanyContractDialog.tsx` | 64 | `companies/CompanyContractDialog.tsx` | planos do catálogo único (2) (F2) |
| companies | `companies/CompanyHome.tsx` | 7 | `companies/CompanyHome.tsx` | fica como está |
| companies | `companies/CompanyNav.tsx` | 83 | `companies/CompanyNav.tsx` | cores do tema em vez de #hex (3) (F5) |
| companies | `companies/CompanyPage.tsx` | 409 | `companies/CompanyPage.tsx` | planos do catálogo único (2) (F2); dividir (409 linhas) (F3); hooks de dados (4 useEffect) (F3) |
| companies | `companies/CompanyPlanButton.tsx` | 15 | `companies/CompanyPlanButton.tsx` | fica como está |
| companies | `companies/CompanyPlanDialog.tsx` | 37 | `companies/CompanyPlanDialog.tsx` | fica como está |
| companies | `companies/CreateCompanyDialog.tsx` | 135 | `companies/CreateCompanyDialog.tsx` | planos do catálogo único (2) (F2) |
| companies | `companies/PeopleLimitButton.tsx` | 18 | `companies/PeopleLimitButton.tsx` | fica como está |
| companies | `companies/PeopleLimitDialog.tsx` | 63 | `companies/PeopleLimitDialog.tsx` | um componente exportado por arquivo (2) (F2) |
| companies | `companies/PlanMedal.tsx` | 79 | `companies/PlanMedal.tsx` | fica como está |
| companies | `companies/PlanSelect.tsx` | 96 | `companies/PlanSelect.tsx` | um componente exportado por arquivo (2) (F2); planos do catálogo único (19) (F2); cores do tema em vez de #hex (8) (F5) |
| components | `components/ui/badge.tsx` | 25 | `components/ui/badge.tsx` | fica como está |
| components | `components/ui/button.tsx` | 50 | `components/ui/button.tsx` | fica como está |
| components | `components/ui/card.tsx` | 26 | `components/ui/card.tsx` | um componente exportado por arquivo (6) (F2) |
| components | `components/ui/choice-list.tsx` | 113 | `components/ui/choice-list.tsx` | fica como está |
| components | `components/ui/count-up.tsx` | 35 | `components/ui/count-up.tsx` | fica como está |
| components | `components/ui/dialog.tsx` | 98 | `components/ui/dialog.tsx` | um componente exportado por arquivo (2) (F2) |
| components | `components/ui/dropdown-menu.tsx` | 48 | `components/ui/dropdown-menu.tsx` | um componente exportado por arquivo (4) (F2) |
| components | `components/ui/field.tsx` | 74 | `components/ui/field.tsx` | um componente exportado por arquivo (3) (F2) |
| components | `components/ui/file-picker.tsx` | 55 | `components/ui/file-picker.tsx` | fica como está |
| components | `components/ui/input.tsx` | 49 | `components/ui/input.tsx` | um componente exportado por arquivo (3) (F2) |
| components | `components/ui/page.tsx` | 66 | `components/ui/page.tsx` | um componente exportado por arquivo (4) (F2) |
| components | `components/ui/select-check.tsx` | 44 | `components/ui/select-check.tsx` | fica como está |
| components | `components/ui/sheet.tsx` | 70 | `components/ui/sheet.tsx` | fica como está |
| components | `components/ui/sparkle.tsx` | 11 | `components/ui/sparkle.tsx` | fica como está |
| components | `components/ui/table.tsx` | 40 | `components/ui/table.tsx` | um componente exportado por arquivo (6) (F2) |
| components | `components/ui/tabs.tsx` | 54 | `components/ui/tabs.tsx` | um componente exportado por arquivo (5) (F2) |
| components | `components/ui/tooltip.tsx` | 34 | `components/ui/tooltip.tsx` | um componente exportado por arquivo (2) (F2) |
| coordination | `coordination/AdministrationPage.tsx` | 8 | `coordination/AdministrationPage.tsx` | fica como está |
| coordination | `coordination/AdministrationPanel.tsx` | 212 | `coordination/AdministrationPanel.tsx` | fica como está |
| coordination | `coordination/DelegateDialog.tsx` | 261 | `coordination/DelegateDialog.tsx` | fica como está |
| coordination | `coordination/FirstCoordinationCard.tsx` | 39 | `coordination/FirstCoordinationCard.tsx` | fica como está |
| coordination | `coordination/MovedCoordinatorsDialog.tsx` | 57 | `coordination/MovedCoordinatorsDialog.tsx` | fica como está |
| coordination | `coordination/PeoplePicker.tsx` | 57 | `coordination/PeoplePicker.tsx` | fica como está |
| courseCatalog | `courseCatalog/catalogFilters.ts` | 67 | `courseCatalog/catalogFilters.ts` | fica como está |
| courseCatalog | `courseCatalog/CatalogToolbar.tsx` | 102 | `courseCatalog/CatalogToolbar.tsx` | fica como está |
| courseCatalog | `courseCatalog/CategorySelect.tsx` | 86 | `courseCatalog/CategorySelect.tsx` | fica como está |
| courseCatalog | `courseCatalog/CourseCatalog.tsx` | 452 | `courseCatalog/CourseCatalog.tsx` | dividir (452 linhas) (F3); hooks de dados (4 useEffect) (F3) |
| courseCatalog | `courseCatalog/CoursesPanel.tsx` | 91 | `courseCatalog/CoursesPanel.tsx` | cores do tema em vez de #hex (1) (F5) |
| courseCatalog | `courseCatalog/CourseStartOptions.tsx` | 51 | `courseCatalog/CourseStartOptions.tsx` | fica como está |
| courseCatalog | `courseCatalog/CreateCourseDialog.tsx` | 124 | `courseCatalog/CreateCourseDialog.tsx` | fica como está |
| courseCatalog | `courseCatalog/GameContentEditor.tsx` | 137 | `courseCatalog/GameContentEditor.tsx` | fica como está |
| courseCatalog | `courseCatalog/GameModuleForm.tsx` | 269 | `courseCatalog/GameModuleForm.tsx` | cores do tema em vez de #hex (2) (F5) |
| courseCatalog | `courseCatalog/GameModulesPanel.tsx` | 144 | `courseCatalog/GameModulesPanel.tsx` | cores do tema em vez de #hex (1) (F5) |
| courseCatalog | `courseCatalog/GameTypeGrid.tsx` | 86 | `courseCatalog/GameTypeGrid.tsx` | um componente exportado por arquivo (2) (F2) |
| courseCatalog | `courseCatalog/ManageCategoriesDialog.tsx` | 107 | `courseCatalog/ManageCategoriesDialog.tsx` | fica como está |
| courseCatalog | `courseCatalog/PlanSubjectsPanel.tsx` | 209 | `courseCatalog/PlanSubjectsPanel.tsx` | fica como está |
| courseCatalog | `courseCatalog/SafeCardsEditor.tsx` | 66 | `courseCatalog/SafeCardsEditor.tsx` | fica como está |
| courseCatalog | `courseCatalog/SegmentedControl.tsx` | 45 | `courseCatalog/SegmentedControl.tsx` | fica como está |
| courseCatalog | `courseCatalog/useCourseCategories.ts` | 25 | `courseCatalog/useCourseCategories.ts` | fica como está |
| courseEditor | `courseEditor/AddVideoDialog.tsx` | 72 | `courseEditor/AddVideoDialog.tsx` | fica como está |
| courseEditor | `courseEditor/CourseConfigureStep.tsx` | 126 | `courseEditor/CourseConfigureStep.tsx` | fica como está |
| courseEditor | `courseEditor/CourseEditor.tsx` | 472 | `courseEditor/CourseEditor.tsx` | dividir (472 linhas) (F3) |
| courseEditor | `courseEditor/CourseEditorFrame.tsx` | 151 | `courseEditor/CourseEditorFrame.tsx` | cores do tema em vez de #hex (1) (F5) |
| courseEditor | `courseEditor/courseFormat.ts` | 62 | `courseEditor/courseFormat.ts` | fica como está |
| courseEditor | `courseEditor/CourseItemBar.tsx` | 101 | `courseEditor/CourseItemBar.tsx` | planos do catálogo único (1) (F2) |
| courseEditor | `courseEditor/CourseMediaForms.tsx` | 231 | `courseEditor/CourseMediaForms.tsx` | um componente exportado por arquivo (2) (F2) |
| courseEditor | `courseEditor/CourseOutlinePanel.tsx` | 361 | `courseEditor/CourseOutlinePanel.tsx` | planos do catálogo único (1) (F2); dividir (361 linhas) (F3); cores do tema em vez de #hex (1) (F5) |
| courseEditor | `courseEditor/CoursePreviewCanvas.tsx` | 108 | `courseEditor/CoursePreviewCanvas.tsx` | fica como está |
| courseEditor | `courseEditor/CoursePublishStep.tsx` | 132 | `courseEditor/CoursePublishStep.tsx` | fica como está |
| courseEditor | `courseEditor/CourseStepHeading.tsx` | 41 | `courseEditor/CourseStepHeading.tsx` | um componente exportado por arquivo (2) (F2) |
| courseEditor | `courseEditor/courseStructure.ts` | 75 | `courseEditor/courseStructure.ts` | fica como está |
| courseEditor | `courseEditor/courseTrack.ts` | 156 | `courseEditor/courseTrack.ts` | fica como está |
| courseEditor | `courseEditor/externalLink.ts` | 44 | `courseEditor/externalLink.ts` | fica como está |
| courseEditor | `courseEditor/ExternalVideoForm.tsx` | 81 | `courseEditor/ExternalVideoForm.tsx` | fica como está |
| courseEditor | `courseEditor/ExtraBadge.tsx` | 7 | `courseEditor/ExtraBadge.tsx` | fica como está |
| courseEditor | `courseEditor/GamePickerDialog.tsx` | 164 | `courseEditor/GamePickerDialog.tsx` | fica como está |
| courseEditor | `courseEditor/InlineText.tsx` | 59 | `courseEditor/InlineText.tsx` | fica como está |
| courseEditor | `courseEditor/LibraryVideoPicker.tsx` | 83 | `courseEditor/LibraryVideoPicker.tsx` | cores do tema em vez de #hex (1) (F5) |
| dashboard | `dashboard/activity.ts` | 31 | `dashboard/activity.ts` | fica como está |
| dashboard | `dashboard/byUnit.ts` | 53 | `dashboard/byUnit.ts` | fica como está |
| dashboard | `dashboard/charts.tsx` | 141 | `dashboard/charts.tsx` | um componente exportado por arquivo (2) (F2) |
| dashboard | `dashboard/companyDashboardData.ts` | 138 | `dashboard/companyDashboardData.ts` | cores do tema em vez de #hex (5) (F5) |
| dashboard | `dashboard/companyExcelReport.ts` | 616 | `dashboard/companyExcelReport.ts` | dividir (616 linhas) (F3) |
| dashboard | `dashboard/StepPanels.tsx` | 138 | `dashboard/StepPanels.tsx` | um componente exportado por arquivo (2) (F2) |
| dashboard | `dashboard/whereAreThey.ts` | 217 | `dashboard/whereAreThey.ts` | fica como está |
| games | `games/difficulty.tsx` | 82 | `games/difficulty.tsx` | um componente exportado por arquivo (2) (F2); cores do tema em vez de #hex (2) (F5) |
| games | `games/gameKit.ts` | 98 | `games/gameKit.ts` | fica como está |
| games | `games/GameShell.tsx` | 270 | `games/GameShell.tsx` | um componente exportado por arquivo (7) (F2); cores do tema em vez de #hex (7) (F5) |
| games | `games/GameStage.tsx` | 41 | `games/GameStage.tsx` | fica como está |
| games | `games/gameTypes.ts` | 40 | `games/gameTypes.ts` | fica como está |
| games | `games/LazyGamePlayer.tsx` | 21 | `games/LazyGamePlayer.tsx` | fica como está |
| games | `games/MemoryGame.tsx` | 130 | `games/MemoryGame.tsx` | fica como está |
| games | `games/OrderingGame.tsx` | 97 | `games/OrderingGame.tsx` | fica como está |
| games | `games/PuzzleGame.tsx` | 125 | `games/PuzzleGame.tsx` | fica como está |
| games | `games/QuizGame.tsx` | 150 | `games/QuizGame.tsx` | cores do tema em vez de #hex (8) (F5) |
| games | `games/RiskSpottingGame.tsx` | 126 | `games/RiskSpottingGame.tsx` | fica como está |
| games | `games/SafeOrRiskyGame.tsx` | 128 | `games/SafeOrRiskyGame.tsx` | fica como está |
| i18n | `i18n/domTranslator.ts` | 68 | `i18n/domTranslator.ts` | fica como está |
| i18n | `i18n/es.ts` | 3306 | `i18n/es.ts` | planos do catálogo único (3) (F2) |
| i18n | `i18n/language.ts` | 27 | `i18n/language.ts` | fica como está |
| i18n | `i18n/LanguageSwitch.tsx` | 30 | `i18n/LanguageSwitch.tsx` | fica como está |
| i18n | `i18n/start.ts` | 19 | `i18n/start.ts` | fica como está |
| i18n | `i18n/translate.ts` | 59 | `i18n/translate.ts` | fica como está |
| learning | `learning/box.ts` | 20 | `learning/box.ts` | fica como está |
| learning | `learning/buddy/brand.ts` | 184 | `learning/buddy/brand.ts` | cores do tema em vez de #hex (5) (F5) |
| learning | `learning/buddy/BuddyFigure.tsx` | 86 | `learning/buddy/BuddyFigure.tsx` | cores do tema em vez de #hex (3) (F5) |
| learning | `learning/buddy/buddyScene.ts` | 390 | `learning/buddy/buddyScene.ts` | dividir (390 linhas) (F3) |
| learning | `learning/buddy/catalog.ts` | 206 | `learning/buddy/catalog.ts` | cores do tema em vez de #hex (10) (F5) |
| learning | `learning/buddy/character.ts` | 188 | `learning/buddy/character.ts` | fica como está |
| learning | `learning/buddy/LearnerBuddy.tsx` | 141 | `learning/buddy/LearnerBuddy.tsx` | chamar a API só por api/<área> (1 fetch) (F1) |
| learning | `learning/buddy/picture.ts` | 252 | `learning/buddy/picture.ts` | fica como está |
| learning | `learning/buddy/studio.ts` | 480 | `learning/buddy/studio.ts` | chamar a API só por api/<área> (1 fetch) (F1); dividir (480 linhas) (F3); cores do tema em vez de #hex (11) (F5) |
| learning | `learning/buddy/useBuddyPicture.ts` | 22 | `learning/buddy/useBuddyPicture.ts` | fica como está |
| learning | `learning/coverTravel.ts` | 51 | `learning/coverTravel.ts` | fica como está |
| learning | `learning/day/DayActivities.tsx` | 64 | `learning/day/DayActivities.tsx` | fica como está |
| learning | `learning/day/dayLessons.ts` | 77 | `learning/day/dayLessons.ts` | fica como está |
| learning | `learning/day/DayParts.tsx` | 250 | `learning/day/DayParts.tsx` | um componente exportado por arquivo (7) (F2); cores do tema em vez de #hex (2) (F5) |
| learning | `learning/learningHelpers.ts` | 299 | `learning/learningHelpers.ts` | fica como está |
| learning | `learning/LearningTrackPage.tsx` | 837 | `learning/LearningTrackPage.tsx` | dividir (837 linhas) (F3); hooks de dados (10 useEffect) (F3) |
| learning | `learning/LessonPicture.tsx` | 52 | `learning/LessonPicture.tsx` | fica como está |
| learning | `learning/MyPhoto.tsx` | 40 | `learning/MyPhoto.tsx` | fica como está |
| learning | `learning/ProgressBar.tsx` | 16 | `learning/ProgressBar.tsx` | fica como está |
| learning | `learning/Stage.tsx` | 6 | `learning/Stage.tsx` | fica como está |
| learning | `learning/TrainingBox.tsx` | 124 | `learning/TrainingBox.tsx` | um componente exportado por arquivo (2) (F2); cores do tema em vez de #hex (17) (F5) |
| learning | `learning/TrainingCover.tsx` | 33 | `learning/TrainingCover.tsx` | cores do tema em vez de #hex (9) (F5) |
| learning | `learning/TrainingPage.tsx` | 282 | `learning/TrainingPage.tsx` | hooks de dados (4 useEffect) (F3); cores do tema em vez de #hex (6) (F5) |
| learning | `learning/trainings.ts` | 165 | `learning/trainings.ts` | fica como está |
| learning | `learning/TrainingsPage.tsx` | 164 | `learning/TrainingsPage.tsx` | cores do tema em vez de #hex (10) (F5) |
| learning | `learning/UpNextCard.tsx` | 60 | `learning/UpNextCard.tsx` | fica como está |
| learning | `learning/useDayOpening.ts` | 33 | `learning/useDayOpening.ts` | fica como está |
| learning | `learning/useLearningHome.ts` | 73 | `learning/useLearningHome.ts` | fica como está |
| learning | `learning/WeekVideos.tsx` | 215 | `learning/WeekVideos.tsx` | cores do tema em vez de #hex (12) (F5) |
| legal | `legal/LegalPage.tsx` | 108 | `legal/LegalPage.tsx` | fica como está |
| lib | `lib/fitPicture.ts` | 42 | `lib/fitPicture.ts` | fica como está |
| lib | `lib/isolatedLayer.ts` | 46 | `lib/isolatedLayer.ts` | fica como está |
| lib | `lib/newVersion.ts` | 12 | `lib/newVersion.ts` | fica como está |
| lib | `lib/passwordRules.ts` | 18 | `lib/passwordRules.ts` | fica como está |
| lib | `lib/saveFile.ts` | 21 | `lib/saveFile.ts` | fica como está |
| lib | `lib/utils.ts` | 7 | `lib/utils.ts` | fica como está |
| patchNotes | `patchNotes/PatchNotesPage.tsx` | 158 | `patchNotes/PatchNotesPage.tsx` | cores do tema em vez de #hex (2) (F5) |
| patchNotes | `patchNotes/releases.ts` | 678 | `patchNotes/releases.ts` | fica como está |
| pictures | `pictures/fitPicture.ts` | 60 | `pictures/fitPicture.ts` | cores do tema em vez de #hex (1) (F5) |
| plans | `plans/LockedTray.tsx` | 24 | `plans/LockedTray.tsx` | planos do catálogo único (1) (F2) |
| plans | `plans/metal.ts` | 18 | `plans/metal.ts` | cores do tema em vez de #hex (16) (F5) |
| plans | `plans/offers.ts` | 116 | `plans/offers.ts` | planos do catálogo único (15) (F2) |
| plans | `plans/PlanContext.tsx` | 56 | `plans/PlanContext.tsx` | fica como está |
| plans | `plans/PlanDoor.tsx` | 25 | `plans/PlanDoor.tsx` | fica como está |
| plans | `plans/PlanLadder.tsx` | 38 | `plans/PlanLadder.tsx` | fica como está |
| plans | `plans/PlanPage.tsx` | 18 | `plans/PlanPage.tsx` | fica como está |
| plans | `plans/PlanPieces.tsx` | 61 | `plans/PlanPieces.tsx` | um componente exportado por arquivo (5) (F2); planos do catálogo único (1) (F2) |
| plans | `plans/PlanStrip.tsx` | 38 | `plans/PlanStrip.tsx` | fica como está |
| plans | `plans/sampleGames.ts` | 39 | `plans/sampleGames.ts` | fica como está |
| plans | `plans/TasteBanner.tsx` | 43 | `plans/TasteBanner.tsx` | fica como está |
| plans | `plans/UpgradeDialog.tsx` | 108 | `plans/UpgradeDialog.tsx` | fica como está |
| profile | `profile/Avatar.tsx` | 14 | `profile/Avatar.tsx` | cores do tema em vez de #hex (1) (F5) |
| profile | `profile/AvatarEditorPage.tsx` | 193 | `profile/AvatarEditorPage.tsx` | cores do tema em vez de #hex (1) (F5) |
| profile | `profile/ProfilePage.tsx` | 198 | `profile/ProfilePage.tsx` | fica como está |
| profile | `profile/profilePicture.ts` | 36 | `profile/profilePicture.ts` | fica como está |
| quality | `quality/PlaybackQualityComparisonPage.tsx` | 167 | `quality/PlaybackQualityComparisonPage.tsx` | fica como está |
| quality | `quality/PlaybackQualityPage.tsx` | 144 | `quality/PlaybackQualityPage.tsx` | um componente exportado por arquivo (2) (F2) |
| quality | `quality/QualityCharts.tsx` | 74 | `quality/QualityCharts.tsx` | um componente exportado por arquivo (2) (F2) |
| quality | `quality/qualityLabels.ts` | 24 | `quality/qualityLabels.ts` | fica como está |
| ranking | `ranking/CompanyRankingPage.tsx` | 382 | `ranking/CompanyRankingPage.tsx` | dividir (382 linhas) (F3); hooks de dados (7 useEffect) (F3); cores do tema em vez de #hex (5) (F5) |
| ranking | `ranking/MyBuddy.tsx` | 37 | `ranking/MyBuddy.tsx` | fica como está |
| ranking | `ranking/RankingBadge.tsx` | 95 | `ranking/RankingBadge.tsx` | cores do tema em vez de #hex (4) (F5) |
| ranking | `ranking/RankingPage.tsx` | 442 | `ranking/RankingPage.tsx` | dividir (442 linhas) (F3); cores do tema em vez de #hex (18) (F5) |
| ranking | `ranking/RankingTaste.tsx` | 33 | `ranking/RankingTaste.tsx` | fica como está |
| ranking | `ranking/Stage.tsx` | 96 | `ranking/Stage.tsx` | um componente exportado por arquivo (4) (F2) |
| registry | `registry/RegistryList.tsx` | 79 | `registry/RegistryList.tsx` | fica como está |
| registry | `registry/RegistryPage.tsx` | 69 | `registry/RegistryPage.tsx` | fica como está |
| registry | `registry/UnitTree.tsx` | 136 | `registry/UnitTree.tsx` | fica como está |
| signup | `signup/cardColors.ts` | 35 | `signup/cardColors.ts` | cores do tema em vez de #hex (6) (F5) |
| signup | `signup/Cracha.tsx` | 123 | `signup/Cracha.tsx` | cores do tema em vez de #hex (21) (F5) |
| signup | `signup/draft.ts` | 46 | `signup/draft.ts` | fica como está |
| signup | `signup/formPieces.tsx` | 40 | `signup/formPieces.tsx` | um componente exportado por arquivo (2) (F2) |
| signup | `signup/framing.ts` | 76 | `signup/framing.ts` | fica como está |
| signup | `signup/look.ts` | 32 | `signup/look.ts` | cores do tema em vez de #hex (12) (F5) |
| signup | `signup/ownPassword.ts` | 9 | `signup/ownPassword.ts` | fica como está |
| signup | `signup/PictureStep.tsx` | 163 | `signup/PictureStep.tsx` | fica como está |
| signup | `signup/PlaceStep.tsx` | 79 | `signup/PlaceStep.tsx` | cores do tema em vez de #hex (5) (F5) |
| signup | `signup/poster.ts` | 106 | `signup/poster.ts` | cores do tema em vez de #hex (4) (F5) |
| signup | `signup/qr.ts` | 197 | `signup/qr.ts` | fica como está |
| signup | `signup/rosterTemplate.ts` | 46 | `signup/rosterTemplate.ts` | fica como está |
| signup | `signup/rosterText.ts` | 71 | `signup/rosterText.ts` | fica como está |
| signup | `signup/SignupBadge.tsx` | 26 | `signup/SignupBadge.tsx` | cores do tema em vez de #hex (1) (F5) |
| signup | `signup/SignupDeskPage.tsx` | 115 | `signup/SignupDeskPage.tsx` | hooks de dados (4 useEffect) (F3); cores do tema em vez de #hex (1) (F5) |
| signup | `signup/SignupDoorCard.tsx` | 128 | `signup/SignupDoorCard.tsx` | cores do tema em vez de #hex (5) (F5) |
| signup | `signup/signupKey.ts` | 53 | `signup/signupKey.ts` | fica como está |
| signup | `signup/SignupLinksPanel.tsx` | 346 | `signup/SignupLinksPanel.tsx` | dividir (346 linhas) (F3); cores do tema em vez de #hex (1) (F5) |
| signup | `signup/SignupPage.tsx` | 595 | `signup/SignupPage.tsx` | dividir (595 linhas) (F3); hooks de dados (10 useEffect) (F3); cores do tema em vez de #hex (16) (F5) |
| signup | `signup/SignupQueuePanel.tsx` | 323 | `signup/SignupQueuePanel.tsx` | dividir (323 linhas) (F3); hooks de dados (7 useEffect) (F3); cores do tema em vez de #hex (5) (F5) |
| signup | `signup/SignupRosterDialog.tsx` | 202 | `signup/SignupRosterDialog.tsx` | fica como está |
| signup | `signup/SignupRosterPanel.tsx` | 98 | `signup/SignupRosterPanel.tsx` | fica como está |
| signup | `signup/signupText.ts` | 41 | `signup/signupText.ts` | fica como está |
| signup | `signup/SignupWay.tsx` | 28 | `signup/SignupWay.tsx` | cores do tema em vez de #hex (4) (F5) |
| signup | `signup/textures.ts` | 76 | `signup/textures.ts` | cores do tema em vez de #hex (6) (F5) |
| signup | `signup/useSignupPulse.ts` | 43 | `signup/useSignupPulse.ts` | fica como está |
| signup | `signup/useSwing.ts` | 102 | `signup/useSwing.ts` | fica como está |
| sipatBuilder | `sipatBuilder/BuilderGrid.tsx` | 286 | `sipatBuilder/BuilderGrid.tsx` | planos do catálogo único (3) (F2) |
| sipatBuilder | `sipatBuilder/BuilderSetup.tsx` | 101 | `sipatBuilder/BuilderSetup.tsx` | fica como está |
| sipatBuilder | `sipatBuilder/csv.ts` | 171 | `sipatBuilder/csv.ts` | fica como está |
| sipatBuilder | `sipatBuilder/GameDialog.tsx` | 68 | `sipatBuilder/GameDialog.tsx` | fica como está |
| sipatBuilder | `sipatBuilder/ImportDialog.tsx` | 73 | `sipatBuilder/ImportDialog.tsx` | fica como está |
| sipatBuilder | `sipatBuilder/model.ts` | 299 | `sipatBuilder/model.ts` | cores do tema em vez de #hex (12) (F5) |
| sipatBuilder | `sipatBuilder/Opening.tsx` | 83 | `sipatBuilder/Opening.tsx` | um componente exportado por arquivo (3) (F2) |
| sipatBuilder | `sipatBuilder/preview/previewModel.ts` | 73 | `sipatBuilder/preview/previewModel.ts` | fica como está |
| sipatBuilder | `sipatBuilder/preview/PreviewPlayer.tsx` | 57 | `sipatBuilder/preview/PreviewPlayer.tsx` | um componente exportado por arquivo (2) (F2) |
| sipatBuilder | `sipatBuilder/preview/previewSession.ts` | 249 | `sipatBuilder/preview/previewSession.ts` | fica como está |
| sipatBuilder | `sipatBuilder/preview/TrainingPreview.tsx` | 191 | `sipatBuilder/preview/TrainingPreview.tsx` | fica como está |
| sipatBuilder | `sipatBuilder/readyModel.ts` | 21 | `sipatBuilder/readyModel.ts` | fica como está |
| sipatBuilder | `sipatBuilder/ReadyShelf.tsx` | 56 | `sipatBuilder/ReadyShelf.tsx` | planos do catálogo único (2) (F2) |
| sipatBuilder | `sipatBuilder/SipatBuilderPage.tsx` | 983 | `sipatBuilder/SipatBuilderPage.tsx` | planos do catálogo único (9) (F2); dividir (983 linhas) (F3); hooks de dados (13 useEffect) (F3); cores do tema em vez de #hex (1) (F5) |
| sipatBuilder | `sipatBuilder/sipatPhase.ts` | 44 | `sipatBuilder/sipatPhase.ts` | fica como está |
| sipatBuilder | `sipatBuilder/SipatsPage.tsx` | 260 | `sipatBuilder/SipatsPage.tsx` | planos do catálogo único (1) (F2) |
| sipatBuilder | `sipatBuilder/ThemeCards.tsx` | 443 | `sipatBuilder/ThemeCards.tsx` | um componente exportado por arquivo (3) (F2); planos do catálogo único (6) (F2); dividir (443 linhas) (F3); cores do tema em vez de #hex (1) (F5) |
| sipatBuilder | `sipatBuilder/UseReadyDialog.tsx` | 65 | `sipatBuilder/UseReadyDialog.tsx` | fica como está |
| test | `test/setup.ts` | 4 | `test/setup.ts` | fica como está |
| trainings | `trainings/AudienceDialog.tsx` | 46 | `trainings/AudienceDialog.tsx` | fica como está |
| trainings | `trainings/AudienceFilter.tsx` | 50 | `trainings/AudienceFilter.tsx` | fica como está |
| trainings | `trainings/audienceLabel.ts` | 20 | `trainings/audienceLabel.ts` | fica como está |
| trainings | `trainings/AudiencePicker.tsx` | 157 | `trainings/AudiencePicker.tsx` | fica como está |
| trainings | `trainings/AudienceRow.tsx` | 59 | `trainings/AudienceRow.tsx` | planos do catálogo único (1) (F2) |
| trainings | `trainings/dayOpening.ts` | 23 | `trainings/dayOpening.ts` | fica como está |
| trainings | `trainings/defaultTraining.ts` | 35 | `trainings/defaultTraining.ts` | fica como está |
| trainings | `trainings/deliverOnLeaving.ts` | 22 | `trainings/deliverOnLeaving.ts` | fica como está |
| trainings | `trainings/duplicateTraining.ts` | 20 | `trainings/duplicateTraining.ts` | fica como está |
| trainings | `trainings/LegacySipatRedirect.tsx` | 7 | `trainings/LegacySipatRedirect.tsx` | fica como está |
| trainings | `trainings/partWord.ts` | 4 | `trainings/partWord.ts` | fica como está |
| trainings | `trainings/PublishDialog.tsx` | 59 | `trainings/PublishDialog.tsx` | fica como está |
| trainings | `trainings/TrainingCard.tsx` | 115 | `trainings/TrainingCard.tsx` | planos do catálogo único (1) (F2); cores do tema em vez de #hex (7) (F5) |
| trainings | `trainings/TrainingEditorPage.tsx` | 116 | `trainings/TrainingEditorPage.tsx` | fica como está |
| trainings | `trainings/trainingFormat.ts` | 21 | `trainings/trainingFormat.ts` | fica como está |
| trainings | `trainings/trainingGrid.ts` | 2 | `trainings/trainingGrid.ts` | fica como está |
| trainings | `trainings/trainingLink.ts` | 67 | `trainings/trainingLink.ts` | fica como está |
| trainings | `trainings/TrainingSelect.tsx` | 30 | `trainings/TrainingSelect.tsx` | fica como está |
| trainings | `trainings/TrainingTitle.tsx` | 171 | `trainings/TrainingTitle.tsx` | fica como está |
| trainings | `trainings/unitScope.tsx` | 199 | `trainings/unitScope.tsx` | um componente exportado por arquivo (2) (F2); cores do tema em vez de #hex (4) (F5) |
| trainings | `trainings/UnitTree.tsx` | 78 | `trainings/UnitTree.tsx` | um componente exportado por arquivo (2) (F2) |
| trainings | `trainings/useAudiences.ts` | 25 | `trainings/useAudiences.ts` | fica como está |
| trainings | `trainings/useTrainingFilter.ts` | 51 | `trainings/useTrainingFilter.ts` | fica como está |
| ui | `ui/motion.ts` | 22 | `ui/motion.ts` | fica como está |
| videoLibrary | `videoLibrary/AddLinkDialog.tsx` | 24 | `videoLibrary/AddLinkDialog.tsx` | fica como está |
| videoLibrary | `videoLibrary/AssociateVideosDialog.tsx` | 128 | `videoLibrary/AssociateVideosDialog.tsx` | fica como está |
| videoLibrary | `videoLibrary/CaptionsBreakdown.tsx` | 135 | `videoLibrary/CaptionsBreakdown.tsx` | cores do tema em vez de #hex (7) (F5) |
| videoLibrary | `videoLibrary/CaptionsPanel.tsx` | 128 | `videoLibrary/CaptionsPanel.tsx` | cores do tema em vez de #hex (4) (F5) |
| videoLibrary | `videoLibrary/SampleVideos.tsx` | 27 | `videoLibrary/SampleVideos.tsx` | cores do tema em vez de #hex (5) (F5) |
| videoLibrary | `videoLibrary/VideoLibraryPage.tsx` | 683 | `videoLibrary/VideoLibraryPage.tsx` | dividir (683 linhas) (F3); hooks de dados (7 useEffect) (F3); cores do tema em vez de #hex (7) (F5) |
| videoUploads | `videoUploads/uploadQueue.ts` | 762 | `videoUploads/uploadQueue.ts` | dividir (762 linhas) (F3) |
| videoUploads | `videoUploads/VideoUploadTray.tsx` | 271 | `videoUploads/VideoUploadTray.tsx` | fica como está |

### O que o Front decidiu diferente da tabela

Dos 321 arquivos da tabela, 284 não precisavam mudar de lugar e estão onde estavam, 2 foram para o destino previsto, 2 foram divididos (`api.ts` e `App.tsx`), 30 foram depois para a pasta do assunto ([PR 514](https://github.com/healthfy-app/sipat-online/pull/514)) e 3 deixaram de existir. Hoje o portal, o player e o site têm 1.429 arquivos de produção, contados como o placar conta (sem os testes, as traduções e as notas de versão), e nenhum passa de 300 linhas.

| Arquivo | Ficou em | Por quê |
| --- | --- | --- |
| `api.ts` (2.865 linhas) | `src/api/`, com 35 arquivos, um por assunto. O `index.ts` reexporta os outros. As chamadas do painel do parceiro estão em `partners/api.ts`, que usa o mesmo `api/http.ts` | as telas continuam importando de `@/api`, como antes ([PR 267](https://github.com/healthfy-app/sipat-online/pull/267)) |
| `App.tsx` (1.085 linhas) | continua na raiz, com 114 linhas. As rotas, a moldura do portal e os ganchos estão em `src/app/`, e a tela de entrada em `login/LoginPage.tsx` | o arquivo só junta as peças ([PR 448](https://github.com/healthfy-app/sipat-online/pull/448)) |
| 30 arquivos que iam para a pasta da área, como `BrandingPage.tsx`, `LearningPage.tsx`, `GamePlayer.tsx` e `telemetry.ts` | na pasta do assunto, com os testes ao lado. O que era grande já tinha sido dividido: `TenantLearningDashboardPage.tsx`, `TenantAppearancePage.tsx` e `CertificateTemplatePage.tsx` | as pastas novas são `dashboard/`, `appearance/` e `certificate/` ([PR 447](https://github.com/healthfy-app/sipat-online/pull/447)). Na raiz ficaram cinco, fora os testes do `App` ([PR 514](https://github.com/healthfy-app/sipat-online/pull/514)) |
| as telas com mais de 300 linhas | no mesmo lugar, com os ganchos e os componentes ao lado: `SipatBuilderPage.tsx` tinha 983 linhas e tem 251, `LearningTrackPage.tsx` tinha 837 e tem 297, `uploadQueue.ts` tinha 762 e tem 163, e `VideoLibraryPage.tsx` tinha 683 e tem 219 | [PR 445](https://github.com/healthfy-app/sipat-online/pull/445), [PR 447](https://github.com/healthfy-app/sipat-online/pull/447) e [PR 448](https://github.com/healthfy-app/sipat-online/pull/448) |
| `sipatBuilder/ThemeCards.tsx` | dividido em `ThemeTray.tsx`, `DayBox.tsx` e `DragPreview.tsx`, na mesma pasta | um arquivo por cartão ([PR 445](https://github.com/healthfy-app/sipat-online/pull/445)) |
| `AdminComponents.tsx` e `sipatBuilder/ImportDialog.tsx` | saíram | nenhuma tela usava ([PR 428](https://github.com/healthfy-app/sipat-online/pull/428)) |
| um componente exportado por arquivo | vale para peças sem relação. 64 arquivos têm uma família de peças pequenas, como as de `components/ui/card.tsx` | separar uma família em cinco arquivos de dez linhas não ajuda ninguém a achar nada |
| chamar a API só por `src/api/` | `telemetry.ts` e `vitals.ts` ainda chamam direto | mandam o aviso de erro e a medida da página, e não esperam resposta |

Peças do front que não estavam no mapa:

| Peça | Onde está | O que faz |
| --- | --- | --- |
| endereços de fora | `src/addresses.ts` no portal e `src/core/addresses.ts` no player | os endereços do YouTube, do Vimeo, do VLibras e do WhatsApp, num arquivo por aplicativo ([PR 465](https://github.com/healthfy-app/sipat-online/pull/465)) |
| cores | `ui/palette.css`, com o nome de cada cor. O que se desenha fora da página (folha impressa, gráfico, boneco 3D) lê de `ui/colors.ts` ou de um arquivo terminado em `Colors.ts` | nenhuma tela escreve cor ([PR 465](https://github.com/healthfy-app/sipat-online/pull/465)) |
| animações e curvas | `ui/motion.css`, com o nome de cada uma, e `ui/motion.ts`, com o movimento que várias telas usam (a chegada da página, a lista em cascata) | cada animação e cada curva tem um nome só ([PR 468](https://github.com/healthfy-app/sipat-online/pull/468)) |
| o que vale para o elemento | `ui/base.css` | letra, contorno de foco e "menos movimento" ([PR 468](https://github.com/healthfy-app/sipat-online/pull/468)) |
| de quem é a tela | o atributo `data-portal`, com `management` ou `learner` | tomou o lugar de duas classes ([PR 468](https://github.com/healthfy-app/sipat-online/pull/468)) |
| planos | `plans/planCatalog.ts` e `plans/offers.ts` no portal, e `plans.ts` no site | a tela diz o que está travado, e o plano, o metal e a frase saem daí ([PR 465](https://github.com/healthfy-app/sipat-online/pull/465)) |
| avisos | `components/ui/note.tsx` (`ErrorNote`, `DoneNote` e `WarningNote`) | uma peça no lugar de cerca de 116 cópias ([PR 469](https://github.com/healthfy-app/sipat-online/pull/469)) |
| listas em página | `lib/useServerPage.ts` | a lista que o servidor entrega por página ([PR 469](https://github.com/healthfy-app/sipat-online/pull/469)) |
| tela que falha | `components/ErrorBoundary.tsx`, no portal e no site | um aviso, com um botão que recarrega, no lugar da página em branco ([PR 456](https://github.com/healthfy-app/sipat-online/pull/456) no site e [PR 469](https://github.com/healthfy-app/sipat-online/pull/469) no portal) |
| limites dos campos | `lib/limits.ts`, no portal e no site | um nome para cada limite, que estava escrito à mão em 59 arquivos ([PR 470](https://github.com/healthfy-app/sipat-online/pull/470)) |
| contas iguais dos dois lados | `tests/shared/day-progress.json` e `tests/shared/game-points.json` | a porcentagem do dia e os pontos de um jogo, conferidos pela tela e pelo servidor com os mesmos exemplos ([PR 452](https://github.com/healthfy-app/sipat-online/pull/452)) |
| envio, busca, releitura e aviso | `lib/useSending.ts`, `lib/useDebounced.ts`, `lib/useLoaded.ts`, `lib/useWhileSeen.ts` e `lib/useBriefly.ts` | travar o botão e dizer a recusa, esperar a pessoa parar de digitar, ler ao abrir, reler enquanto a aba está na tela e o aviso que some ([PR 482](https://github.com/healthfy-app/sipat-online/pull/482)) |
| recusas em espanhol | `i18n/es.ts` | o servidor responde em português, e o portal traduz pelo dicionário. O [PR 467](https://github.com/healthfy-app/sipat-online/pull/467) acrescentou 655 frases de recusa |

### Travas novas

As que entraram desde o fim da Fase 3b. Todas rodam no CI, e uma violação reprova o PR.

| Trava | O que reprova | PR |
| --- | --- | --- |
| `ModuleWriteTests` | um módulo que grava a tabela de outro (P11) | [PR 464](https://github.com/healthfy-app/sipat-online/pull/464) |
| `ApiAddressTests` | endereço da API escrito fora da rota ou de um arquivo só dele (P10) | [PR 464](https://github.com/healthfy-app/sipat-online/pull/464) |
| `urls`, no placar | endereço de fora escrito no meio do código. A regra é da Fase 1; as últimas 14 exceções saíram aqui | [PR 465](https://github.com/healthfy-app/sipat-online/pull/465) |
| `colors`, no placar | cor escrita fora dos arquivos de cores. Desde o [PR 468](https://github.com/healthfy-app/sipat-online/pull/468), conta também a cor escrita por números e a que está em folha de estilo | [PR 465](https://github.com/healthfy-app/sipat-online/pull/465) |
| `plan-names-ts`, no placar, e `PlanTableTests` | nome de plano escrito numa tela, e tabela de planos diferente entre o servidor, o portal e o site | [PR 465](https://github.com/healthfy-app/sipat-online/pull/465) |
| `texts`, no placar | texto para as pessoas fora dos arquivos de texto, como os catálogos `*Errors`, `*Words` e `*Names` | [PR 467](https://github.com/healthfy-app/sipat-online/pull/467) |
| `SpanishRefusalsTests` | recusa do servidor que não está no dicionário de espanhol | [PR 467](https://github.com/healthfy-app/sipat-online/pull/467) |
| IDE0005, no compilador | `using` que o arquivo não usa | [PR 467](https://github.com/healthfy-app/sipat-online/pull/467) |
| `styled-classes`, no placar | classe com aparência escrita numa folha de estilo do portal ou do site | [PR 468](https://github.com/healthfy-app/sipat-online/pull/468) |
| `StyleVariableTests` | variável de estilo que ninguém define ou que ninguém lê | [PR 468](https://github.com/healthfy-app/sipat-online/pull/468) |
| `LimitsOnBothSidesTests` | limite do portal ou do site diferente do servidor | [PR 470](https://github.com/healthfy-app/sipat-online/pull/470) |
| `exports`, no placar | exportação do front que nenhum outro arquivo pede | [PR 471](https://github.com/healthfy-app/sipat-online/pull/471) |
| `file-lines` e `file-types` nos testes, e `ModulePatternTests` nos cinco módulos | teste com mais de 300 linhas ou dois tipos no arquivo, e módulo fora do padrão | [PR 477](https://github.com/healthfy-app/sipat-online/pull/477) |
| `i18n/screens.test.ts` | texto de tela que não está no dicionário de espanhol | [PR 479](https://github.com/healthfy-app/sipat-online/pull/479) |
| `TypeShapeTests` | objeto do domínio que alguém de fora muda por um `set` aberto | [PR 481](https://github.com/healthfy-app/sipat-online/pull/481) |
| `ApiDocsTests` | rota sem explicação, sem dizer o que responde ou sem lugar no menu da página da API, e dois tipos com o mesmo nome | [PR 478](https://github.com/healthfy-app/sipat-online/pull/478) e [PR 486](https://github.com/healthfy-app/sipat-online/pull/486) |
| `method-lines`, `method-parameters`, `method-decisions` e `method-depth`, no placar | método grande demais | [PR 487](https://github.com/healthfy-app/sipat-online/pull/487) |
| `folder-files`, no placar | pasta com mais de 45 arquivos | [PR 494](https://github.com/healthfy-app/sipat-online/pull/494) e [PR 514](https://github.com/healthfy-app/sipat-online/pull/514) |
| `DomainRuleTests` | regra no Application que só precisa do Domain (P12) | [PR 492](https://github.com/healthfy-app/sipat-online/pull/492) |
| ESLint do portal, do player e do site | função grande demais e gancho do React com dependência esquecida | [PR 514](https://github.com/healthfy-app/sipat-online/pull/514) |
| `PasswordHashingTests` | senhas de uma planilha criptografadas uma de cada vez | [PR 483](https://github.com/healthfy-app/sipat-online/pull/483) |

## Regras usadas para o destino

- **Domain e Application dos módulos, BuildingBlocks:** o tipo fica na mesma pasta, num arquivo só dele.
- **Rotas:** cada arquivo de rotas vira uma pasta em `Modules/<Módulo>/Endpoints/SipatOnline.<Módulo>.Endpoints/<Área>`; o que é comum a todos (planos, tradução de `Result` em HTTP) vai para `BuildingBlocks/Endpoints`. Telemetria e imagens ficam no host (`Api`). As partes da classe parcial `PlatformCourseCatalogEndpoints` viram classes com o nome do arquivo. `SipatPlanEndpoints` e `TrainingAudienceEndpoints` seguem os serviços que chamam (Learning); a fronteira entre Sipats e Learning é decidida na Fase 3a.
- **Infrastructure:** entidade e configuração do EF ficam no projeto comum de persistência, numa pasta por módulo (`Infrastructure/SipatOnline.Infrastructure/Persistence/<Módulo>`), junto do `PlatformDbContext` e das migrations; `Ef*` vai para `SipatOnline.<Módulo>.Infrastructure/Persistence`; R2, ffmpeg, PDF, legenda, dublagem e tradução vão para `SipatOnline.<Módulo>.Infrastructure/Adapters`; serviço que usa o banco e tem nome de consulta (Queries, Report, Ranking, Reach, People, Levels…) vira porta de leitura; os outros serviços que usam o banco têm regra: a regra vai para casos de uso no Application e o banco fica atrás de uma porta; `Development*` vai para o projeto `SipatOnline.DevelopmentData`.
- **Áreas sem módulo hoje:** Cadastro e Perfil entram em Identity; Chat, Comentários e Ajuda formam o módulo novo Engagement; Auditoria fica no comum.
- **Valores fixos (por arquivo, na linha do tipo principal):** `TimeSpan.From…(número)` e URLs fora de `*Options.cs`; nomes de plano entre aspas; texto com acento fora dos dados de demonstração; `Where(…TenantId/CompanyId…)`.
- **Front:** arquivo solto na raiz de `src` vai para a pasta da área; `api.ts` vira `api/<área>.ts` com reexport; `App.tsx` vira `app/`; i18n e notas de versão não entram no limite de linhas.

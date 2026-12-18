# Parceiros (revendedores): um gestor de várias empresas

Data: 2026-12-18 · Pedido do operador (sessão "Revendedor") · Branch da spec: `docs/parceiros`

## Por quê

A SIPAT Online abre um modelo de negócio novo: **parceiros**, que revendem a plataforma. No site de vendas aparecem como "revendedor"; no sistema, como **Parceiro**.

Nas palavras do operador (18/12/2026):
- o parceiro fica "um nível abaixo do ops e acima das empresas" e controla N empresas, como a OPS faz, mas com funcionalidades limitadas;
- paga uma mensalidade e paga também cada empresa que contrata;
- contrata pelo site de vendas, com o CNPJ da empresa revendedora, e configura o próprio portal "com a identidade que ele quer, bem bonitão";
- tem um painel próprio com as empresas dele: não uma tabela, mas widgets maiores, um por linha, com a logo e as informações de cada empresa;
- entra numa empresa como administrador para montar o treinamento;
- vê comentários, curtidas e chat só para leitura, e não vê o Monitor de Desempenho;
- a OPS entra no painel do parceiro e vê tudo como ele vê; para as empresas, a OPS usa o próprio caminho dela;
- as empresas do parceiro seguem como são: portal, marca e login delas não mudam;
- "o parceiro nada mais é que um gestor".
- Abordagem escolhida pelo operador: **A**, o parceiro é um tenant do tipo parceiro (ver Abordagens).

## Como é hoje (origin/dev em 18/12/2026)

- Não existe nada de parceiro, revendedor ou afiliado no código.
- Papéis (`PlatformRoles.cs`): `PlatformOperator`, `ClientAdmin`, `Participant`, `Coordinator` (calculado no login, `TenantClaimsPrincipalFactory`). Login por cookie do ASP.NET Identity, com o claim `sipat:tenant_id`. O operador é um usuário com `TenantId` nulo.
- Níveis: `CompanyLevel` (Collaborator < Coordinator < Administrator < Operation), alcance em `CompanyReach`/`EfCompanyReach`; sessão do front em `GetSession` com `can: {learn, manage, wholeCompany, delegate, operate}`.
- Pipeline (`Program.cs`): `TenantResolutionMiddleware` (host `<chave>.<BaseDomain>` → tenant; `/api/platform` fora da OPS = 404) → `PlatformCompanyContextMiddleware` → `TenantAuthorizationMiddleware` (claim do tenant = tenant do host).
- Isolamento: filtro global do EF "Tenant" em toda tabela com `TenantId`/`OwnerTenantId` (`CompanyFilter.cs`).
- **"Entrar no painel" da OPS** não troca a sessão: o front manda `X-Sipat-Company: <id>` (`api/http.ts`), aceito só no host da OPS, para operador sem tenant e empresa ativa. Banner "Modo operador · Administrando X" em `App.tsx`. A entrada não é auditada.
- Lista de empresas da OPS: `CompaniesPage`/`CompaniesTable` alimentadas por `GET /api/platform/dashboard` (`PlatformCompanyOverview`), sem contagem de treinamentos.
- Site de vendas (`src/Site`): `/contratar` → CNPJ pela BrasilAPI → `SiteOrder` (Pix, cartão, boleto no Asaas, cobrança avulsa) → `ActivateSiteOrder` → `SiteCompanyOpener` cria a empresa e o administrador. A OPS vê os pedidos em Pendentes (Entrada e Pagamento separados).
- Asaas: só cobrança avulsa. Não há assinatura (`/v3/subscriptions`), subconta nem split.
- Telas do administrador: Comentários (`/admin/comentarios`, com escrita: responder, silenciar, configurar), Curtidas (`/admin/curtidas`, só leitura), Chat (widget flutuante, `/api/chat`). O Monitor de Desempenho já é exclusivo da operação (`PlaybackQualityDashboardService`).
- Não existe "só leitura" por funcionalidade; existe a trava por plano (`RequirePlan`, `PlanDoor`).
- Em paralelo, o **prazo de uso da empresa (RAFA-0009)**, spec `2026-12-18-prazo-de-uso-da-empresa-design.md`, branch `feat/rafa-0009-prazo-da-empresa` (ainda local): cada empresa ganha `AccessUntil`; etapas na OPS Inativa → Aguardando liberação → Sem prazo → Encerrada → Vence em 7 dias → Aberta; só a OPS muda o prazo (`PUT /api/platform/companies/{id}/access`); empresa encerrada = só administradores, só leitura (`ClosedCompanyMiddleware`). **Esta spec depende dela** e usa os mesmos nomes.

## Objetivos

1. Um **parceiro** tem endereço próprio (`<chave>.sipatonline.com`), marca própria (logo, cores, capa) e tela de login própria.
2. As pessoas do parceiro (gestores) entram no **painel do parceiro**: as empresas dele em cartões largos, um por linha.
3. O gestor **entra numa empresa dele** como administrador, com o mesmo trilho da OPS, e faz só o que a lista do item 4 do desenho permite.
4. Um parceiro **nunca** vê, conta ou entra em empresa que não é dele.
5. A OPS **vê como o parceiro**: o mesmo painel, com a faixa "Vendo como {parceiro}", sem entrar nas empresas por ali.
6. O parceiro **contrata pelo site** (mensalidade) e **contrata empresas pelo painel** (cada uma paga).
7. As empresas do parceiro **seguem como são**: portal, marca, login, prazo de uso e regras iguais às de uma venda direta.

## Fora deste projeto

- Marca do parceiro dentro das empresas (portal, certificado, e-mail): decisão do operador, as empresas seguem como são.
- Split de pagamento ou repasse automático ao parceiro (o parceiro paga a SIPAT Online; o que ele cobra do cliente final é com ele).
- Parceiro de parceiro (subrevenda).
- Comissão, metas, ranking de parceiros.
- Monitor de Desempenho para o parceiro.
- E-mail de cobrança próprio da SIPAT Online (o Asaas já avisa vencimento e atraso).

## O que não pode acontecer

- Um parceiro ver qualquer dado de empresa de outro parceiro ou de venda direta. A cerca fica no servidor e é testada.
- Um tenant de parceiro aparecer como empresa: na lista de empresas da OPS, nos números, no financeiro, no mapa, nos Pendentes de empresa, no prazo de uso, no limite de pessoas.
- O tenant do parceiro ganhar treinamento, participante, chat ou vídeo próprio.
- O gestor escrever em comentário ou chat de uma empresa, nem por uma rota nova esquecida. A regra é por lista do que é permitido, não por lista do que é proibido.
- A OPS, ao "ver como o parceiro", alterar algo em nome dele.
- Uma empresa de venda direta mudar de comportamento.
- O navegador decidir o que o gestor pode: quem decide é o servidor.

## Abordagens consideradas

- **A. O parceiro é um tenant do tipo parceiro.** Escolhida pelo operador em 18/12/2026.
  - Reaproveita endereço, cache de host, marca, tela de login com capa, certificado coringa (`*.sipatonline.com`) e `TenantAuthorizationMiddleware`.
  - Entrar na empresa reaproveita o trilho `X-Sipat-Company` da OPS.
  - Custo: todas as consultas de "empresa" passam a filtrar `Kind = Company`, e uma trava impede conteúdo no tenant do parceiro.
- **B. Tabela própria `tenancy.partners`.** Domínio mais limpo, mas refaz endereço, marca, login e autorização para um segundo tipo de portal. Não escolhida.
- **C. Parceiro dentro da OPS (`ops.sipatonline.com/parceiro`).** Sem endereço nem identidade próprios, contra o pedido. Descartada.

## O desenho

### 1. Dado

- `tenancy.tenants` ganha:
  - `Kind` (`smallint`, não nulo, padrão 0): `Company = 0`, `Partner = 1`. Todas as linhas existentes ficam `Company`.
  - `PartnerId` (`uuid`, nulo, FK para `tenancy.tenants.id`): o parceiro da empresa. Só existe em `Kind = Company`, e só aponta para `Kind = Partner` (validado no domínio; índice em `PartnerId`).
  - `Cnpj` (`varchar(14)`, nulo): campo novo. Hoje o `Tenant` só tem `Key`, `Name`, `Branding`, `CreatedAt` e `IsActive`; o CNPJ só existe no pedido do site, no orçamento e no cliente do Asaas. Obrigatório no parceiro; na empresa, preenchido quando ela nasce de pedido (do site ou do parceiro).
- O tenant do parceiro usa o que todo tenant já tem: chave do endereço, nome, `IsActive`, marca (logo, cores, capa de login) e, quando o RAFA-0009 entrar, `AccessUntil`.
- **`AccessUntil` no parceiro = mensalidade em dia.** Cada mensalidade paga empurra a data (item 7). Parceiro "Encerrado" = mensalidade vencida além da tolerância. Mesma comparação de data, mesmo fuso, mesmas etapas de nome na OPS.
- **A trava de empresa encerrada do RAFA-0009 (`ClosedCompanyMiddleware`, "só administradores, só leitura") vale só para `Kind = Company`.** O parceiro encerrado tem regra própria (item 7): o gestor entra, o painel abre só para ler e as entradas nas empresas viram só leitura. Por isso a etapa 2 precisa do `AccessUntil` do RAFA-0009 na dev; a etapa 1, não.
- Usuário do parceiro: `PlatformIdentityUser.TenantId` = id do tenant do parceiro, papel novo **`PartnerManager`** (no texto da tela: "Gestor"). Não ganha `Participant`, porque o tenant do parceiro não tem treinamentos.
- Tabela nova `tenancy.partner_subscriptions`: `PartnerId`, `AsaasCustomerId`, `AsaasSubscriptionId`, `Value`, `Cycle` (mensal), `Status` (Active, Overdue, Cancelled), `NextDueDate`, `CreatedAt`. Uma por parceiro.
- `SiteOrder` ganha `PartnerId` (nulo): pedido de empresa feito pelo painel do parceiro. O resto do pedido (Plano, Pessoas, Valor, Método, Status, Entrada, `CompanyId`) não muda.
- **Um ponto só para "empresas"**: uma extensão `Companies()` sobre `Tenants` (`Kind == Company`) usada por todas as consultas da OPS e por `SiteCompanyOpener`; o EF não precisa de filtro global novo. Um teste de arquitetura recusa `Tenants` usado sem `Companies()` ou `Partners()` fora do módulo Tenancy.

### 2. Endereço, login e trava do tenant do parceiro

- O parceiro responde em `<chave>.sipatonline.com`. Chaves de empresa e de parceiro ficam no mesmo espaço (`KeyTaken` vale para os dois); "ops" continua reservada. O certificado coringa já cobre.
- `TenantHostCache` passa a guardar `Kind`. No host de um parceiro, o `TenantResolutionMiddleware` só deixa passar:
  - `/api/auth/*`, `/api/session`, `/api/tenant/branding` (a marca do próprio parceiro);
  - `/api/partner/*`;
  - as rotas de empresa **só com** `X-Sipat-Company` válido (item 3): as mesmas que o trilho da OPS aceita hoje (`/api/admin/*`, `/api/tenant/branding`, `/api/tenant/certificate-template`) mais a leitura do chat da empresa (item 4), que hoje a OPS faz por `/api/admin/chat`.
  - Todo o resto responde 404 (o mesmo comportamento de `/api/platform` fora da OPS).
- Login do parceiro: a tela de login de sempre, com a capa e a logo do parceiro, sem autocadastro.
- No front, `tenantKey`/sessão ganham `kind: 'partner'`; as rotas `/parceiro/*` exigem `PartnerManager`; `/learning/*` e `/admin/*` sem empresa escolhida não existem no host do parceiro.

### 3. Entrar numa empresa (o mesmo trilho da OPS)

- `PlatformCompanyContextMiddleware` vira `CompanyContextMiddleware` com dois casos aceitos:
  1. **Operação** (como hoje): host da OPS, `PlatformOperator`, sem claim de tenant, empresa ativa.
  2. **Parceiro**: host de um parceiro, papel `PartnerManager`, claim de tenant = tenant do host, empresa com `PartnerId` = esse parceiro, empresa `IsActive`, parceiro `IsActive`.
  - Caso 1 recusado: continua como hoje (403; 404 para empresa inexistente ou inativa), sem mexer nos testes da operação.
  - Caso 2 recusado (empresa de outro parceiro, de venda direta, inexistente ou inativa): sempre 404, para não confirmar que a empresa existe.
- Aceito o caso 2, a requisição passa a valer para a empresa (filtro EF, plano, prazo) e carrega o **ator Parceiro**. `CompanyReach` resolve o ator Parceiro como `CompanyLevel.Administrator` (vê a empresa inteira) mais a marca `ActingPartner`.
- `TenantAuthorizationMiddleware` aceita o caso 2 (o claim é do parceiro, a empresa é a do cabeçalho), da mesma forma que hoje aceita o operador.
- **Auditoria**: toda entrada (caso 1 e caso 2) grava `tenant.entered` em `audit.AuditEntries`, com quem, de onde (operação ou parceiro) e a empresa, no máximo uma por sessão e empresa a cada 8 h.
- No front, o mesmo modo "Entrar como administrador" da OPS (`sessionStorage`, `CompanyAdminNav`), com a faixa "Parceiro {nome} · Administrando {empresa} · Voltar ao painel" na cor do parceiro.

### 4. O que o gestor faz dentro da empresa

Regra no servidor por **lista do que é permitido**: cada grupo de rotas de `/api/admin/*` declara se aceita o ator Parceiro (`AllowPartner(read | write)`). O que não declara recusa o Parceiro com 404. Um teste lista todas as rotas de admin e falha quando aparece rota nova sem declaração.

- A declaração entra **nas próprias políticas**: hoje `ManageCompany` e `ManageUnits` (`InfrastructureServiceCollectionExtensions.cs`, ~linhas 170–183) exigem `ClientAdmin`, `PlatformOperator` ou `Coordinator`, e barrariam o `PartnerManager` antes de qualquer `AllowPartner`. As políticas passam a aceitar o ator Parceiro **só** quando o grupo de rotas declarou `AllowPartner`, e `read` aceita apenas GET.
- Rotas que hoje misturam leitura e escrita no mesmo grupo (Comentários, Chat) são partidas em leitura e escrita, para a declaração `read` valer.

| Área | Gestor |
| --- | --- |
| Treinamentos: criar, montar dias, vídeos e jogos, datas, publicar, duplicar, "Usar este treinamento" | escreve (dentro do prazo da empresa, como o administrador) |
| Conteúdos e vídeos da empresa, jogos | escreve |
| Visão geral, relatório Excel, Onde as pessoas estão | lê |
| Colaboradores, unidades, importação de planilha | escreve (decisão minha: montar a SIPAT inclui pôr as pessoas; ver Em aberto) |
| Certificados: ver, baixar, baixar todos | lê |
| Identidade visual e capa da empresa | escreve (decisão minha: faz parte de montar a SIPAT para o cliente) |
| Comentários | **só lê** (sem responder, silenciar ou configurar) |
| Curtidas | lê |
| Chat da empresa | **só lê** as conversas entre as pessoas da empresa; o widget não deixa enviar. **Não vê** o canal "Ajuda e suporte" (administrador com a SIPAT Online), nem para ler (decisão do operador, 18/12/2026) |
| Ranking | lê |
| Administradores da empresa | **convida** administradores (nome e e-mail, inclusive o primeiro, numa empresa aberta sem administrador); **não** rebaixa nem exclui (decisão do operador, 18/12/2026) |
| Plano, limite de pessoas, prazo de uso, inativar | não (só a OPS) |
| Monitor de Desempenho | não |

- No front, `session.can` ganha `partner: true` dentro da empresa; botões de escrita de Comentários e Chat somem (não aparecem travados, porque não são uma oferta de upgrade).
- **Empresa Encerrada** (RAFA-0009): o gestor cai na mesma trava do administrador, só leitura. Exceção e prazo continuam só com a OPS.

### 5. Painel do parceiro

Rota `/parceiro` no host do parceiro. Linguagem visual: a identidade do `/learning` e do ranking (cartões claros, cantos suaves, cor de destaque do parceiro), Tailwind no JSX, 100% da largura em telas grandes e uma coluna no celular.

```
┌─────────────────────────────────────────────────────────────────────────────┐
│ [logo do parceiro]  Segura Mais Treinamentos                 Gestor ▾        │
│                                                                             │
│  12 empresas     1.480 pessoas     4 SIPATs em andamento    2 vencem em 7d   │
│                                                         [+ Nova empresa]     │
├─────────────────────────────────────────────────────────────────────────────┤
│ ┌───────────────────────────────────────────────────────────────────────┐   │
│ │ [LOGO]  Dônima Ltda · donima.sipatonline.com          ● Aberta até 12/01│ │
│ │  64px   Ouro · 31 de 50 pessoas                                         │ │
│ │         SIPAT 2027  ▓▓▓▓▓▓▓░░░ 64% concluído · último acesso hoje       │ │
│ │                                                          [Entrar →]     │ │
│ └───────────────────────────────────────────────────────────────────────┘   │
│ ┌───────────────────────────────────────────────────────────────────────┐   │
│ │ [LOGO]  Triwatt · ...                                 ● Vence em 5 dias │ │
│ └───────────────────────────────────────────────────────────────────────┘   │
└─────────────────────────────────────────────────────────────────────────────┘
```

- Cada cartão: logo da empresa (ou iniciais em `CompanyAvatar`), nome, endereço, `PlanMedal`, pessoas e limite, o treinamento em andamento (ou o último) com a porcentagem de concluídos, a última atividade e a etapa do ciclo de vida (mesmos nomes da OPS no RAFA-0009). Botão "Entrar". Ordem: as que pedem atenção primeiro (vence em 7 dias, aguardando liberação), depois por nome.
- Filtro por etapa e busca por nome. Paginação de 100 quando passar de 100.
- Dados: `GET /api/partner/companies`, uma consulta agregada por métrica, agrupada por empresa (sem N+1), só das empresas com `PartnerId` do parceiro.
- Estado vazio: "Sua primeira empresa começa aqui" com o botão Nova empresa.
- Outras telas do parceiro: **Identidade** (`/parceiro/identidade`: logo, cores, capa, prévia ao vivo da tela de login e do painel), **Cobrança** (`/parceiro/cobranca`: mensalidade, situação, próximas faturas, link do Asaas), **Nova empresa** (item 6).

### 6. Site de vendas e contratação

**Parceiro (mensalidade)**
- Site: seção e link "Seja um revendedor" no menu e no rodapé → página `/revenda` (o que é, preço da mensalidade, preço por empresa) → `/revenda/contratar`.
- Passos, reaproveitando `src/Site/src/checkout/*`: CNPJ (BrasilAPI) → dados do gestor (nome, e-mail, telefone) → endereço desejado (`<chave>.sipatonline.com`, com a mesma checagem de chave livre) → criar senha → **pedido enviado** ("Recebemos seu pedido; a SIPAT Online libera em até 1 dia útil"). Ainda sem cobrança.
- Entrada (decisão do operador, 18/12/2026): o pedido aparece nos **Pendentes** da OPS com a marca "Parceiro". **A OPS libera primeiro; só depois o Asaas cobra**, para nunca precisar estornar um parceiro recusado.
  - Liberado: cria a assinatura no Asaas e manda ao gestor o e-mail com o link da primeira mensalidade (cartão recorrente, ou boleto/Pix mensal). O portal abre quando a primeira mensalidade é confirmada, e o gestor cai no assistente de Identidade.
  - Recusado: e-mail educado ao gestor, nenhuma cobrança criada.
  - A OPS pode abrir o portal antes do pagamento (como libera a entrada do boleto hoje).

**Empresa pelo painel do parceiro**
- **Decisão do operador (18/12/2026): para pôr uma empresa, o parceiro paga, pelo mesmo fluxo do site de vendas e o mesmo backend.** Nada de segundo caminho de compra: as mesmas telas do `/contratar` (abertas a partir do painel), o mesmo `SiteOrder`, a mesma cobrança no Asaas, o mesmo `ActivateSiteOrder`/`SiteCompanyOpener` e os mesmos Pendentes. O que muda é só o pedido levar o `PartnerId` (e o preço de parceiro): a empresa nasce ligada a ele. Até a etapa 3, quem liga empresa a parceiro é a OPS.
- "Nova empresa": CNPJ do cliente (BrasilAPI) → plano e faixa de pessoas (tabela de preço de parceiro) → endereço da empresa → administrador do cliente (nome e e-mail, opcional: sem ele, o gestor monta tudo e convida depois) → pagamento avulso no Asaas, no cliente Asaas do parceiro (Pix, cartão, boleto) → a empresa abre com `PartnerId` e, pelo RAFA-0009, `AccessUntil` = abertura + 30.
- "Fazer outra SIPAT" no cartão de uma empresa reabre a **mesma** empresa (renovação do RAFA-0009), com o preço de parceiro.
- Esses pedidos entram em Pendentes com a marca do parceiro; a regra de entrada é a mesma da venda direta.

### 7. Cobrança

- **Mensalidade**: assinatura do Asaas (`POST /v3/subscriptions`, ciclo mensal) no cliente Asaas do parceiro (CNPJ dele). O webhook atual (`/api/site/payments/asaas`) passa a tratar pagamentos com `subscription`:
  - pago: `AccessUntil` do parceiro = próximo vencimento + 7 dias de tolerância;
  - atrasado além da tolerância: o parceiro fica **Encerrado**: o painel abre só para ler, "Nova empresa" e "Fazer outra SIPAT" ficam travados com o aviso da mensalidade, e entrar numa empresa vira só leitura. As empresas dele **seguem até o prazo de cada uma** (o cliente final não é punido pelo atraso do parceiro).
  - `SettleWaitingOrders` ganha o equivalente para assinatura (conferir no Asaas os avisos perdidos).
- **Empresa**: cobrança avulsa, como o `SiteOrder` de hoje, com `PartnerId`.
- **Preços**: `PartnerPrices` (mensalidade e tabela por plano e faixa) no mesmo formato de `PlanPrices.cs`, espelhado no site. Valores: Em aberto.
- **Financeiro da operação**: ganha "Parceiros" (mensalidades e empresas vendidas por parceiro). Valor real de cliente nunca no repositório.
- **Saída do parceiro** (assinatura cancelada): o parceiro fica Encerrado como no atraso; as empresas seguem até o prazo; a OPS pode **desligar a empresa do parceiro** (`PartnerId = null`), e ela vira venda direta.

### 8. Na OPS

- Menu novo **Parceiros** (`/platform/parceiros`), em cartões no mesmo estilo do painel do parceiro: marca, CNPJ, mensalidade (em dia, atrasada, cancelada), empresas, pessoas, etapa (mesmos nomes).
- Ações de cada parceiro: Liberar entrada, **Ver como o parceiro**, Prazo (exceção de mensalidade, mesma regra auditada do RAFA-0009), Adicionar gestor, Inativar.
- **Ver como o parceiro**: abre o mesmo componente do painel, com a faixa "Vendo como {parceiro} · Voltar à plataforma". O front manda `X-Sipat-Partner: <id>` só para `GET /api/partner/*`, aceito só no host da OPS, para operador. Qualquer escrita com esse cabeçalho é recusada no servidor. Os cartões aparecem **sem o botão Entrar** (pedido do operador: para as empresas, a OPS usa o caminho dela).
- Lista de empresas da OPS: coluna e filtro **Parceiro**; no menu da empresa, "Ligar a um parceiro" e "Desligar do parceiro".
- Nova empresa pela OPS: campo opcional "Parceiro".

### 9. Segurança e testes

Testes de integração (Testcontainers), no padrão do `OpenDoorsTests`:
- Gestor do parceiro A com `X-Sipat-Company` de empresa do parceiro B, de venda direta ou inexistente: 404.
- Gestor no host de uma empresa (até da dele): login recusado (o claim não bate com o host).
- Gestor em `/api/platform/*`: 404. Operador no host do parceiro: 404 (a OPS vê o parceiro só pelo host da OPS).
- Gestor escrevendo em comentários, chat, administradores, plano, prazo: 404. Lendo comentários e curtidas: 200.
- Teste que lista todas as rotas de `/api/admin/*` e exige a declaração `AllowPartner` ou a recusa explícita.
- Tenant de parceiro ausente de `/api/platform/dashboard`, financeiro, mapa, Pendentes de empresa e prazo de uso.
- Host do parceiro sem cabeçalho em `/api/admin/*`, `/api/learning/*`, `/api/chat`: 404.
- `X-Sipat-Partner` com POST/PUT/DELETE: recusado.
- Teste de arquitetura de `Companies()`/`Partners()` (item 1) e o placar de arquitetura antes de cada PR.

### 10. Etapas (um PR e uma versão MINOR por etapa)

1. **Base**: `Kind`, `PartnerId`, papel `PartnerManager`, host e trava do parceiro, `Companies()`, OPS cria parceiro à mão (Parceiros + Adicionar gestor), painel do parceiro, Identidade, entrar na empresa com a lista do item 4, Ver como o parceiro, auditoria de entrada. Já dá para operar parceiros criados pela OPS, sem cobrança.
2. **Contratação pelo site**: `/revenda`, assinatura do Asaas, Pendentes com parceiros, Cobrança no painel, Encerrado por atraso.
3. **Empresa pelo painel**: Nova empresa, Fazer outra SIPAT, `PartnerPrices`, financeiro por parceiro.

Dependência: a etapa 1 mostra as etapas do ciclo de vida e a trava de Encerrada só depois que o RAFA-0009 estiver na dev. Se a etapa 1 subir antes, o cartão mostra só Ativa/Inativa.

## Decisões (minhas, aceitas pelo operador com "Segue as tuas" em 18/12/2026)

- Nome no sistema: **Parceiro**; papel **Gestor**; no site, "revendedor".
- O gestor cadastra colaboradores e unidades, e mexe na identidade visual da empresa; não mexe em plano, limite nem prazo.
- O gestor convida administradores da empresa, sem rebaixar nem excluir.
- O gestor não vê o canal "Ajuda e suporte".
- A OPS libera o parceiro antes da primeira cobrança.
- Mensalidade atrasada: 7 dias de tolerância; depois, parceiro só lê; as empresas seguem até o prazo delas.
- Na saída do parceiro, a OPS decide se desliga as empresas dele (viram venda direta).
- O prazo das empresas do parceiro e as exceções continuam só com a OPS.
- Mais de um gestor por parceiro: sim, mas na etapa 1 quem adiciona é a OPS.

## Em aberto (do operador)

- Valor da mensalidade e tabela de preço por empresa para parceiro. Não trava as etapas 1 e 2 (a OPS põe o valor da mensalidade ao liberar); trava a etapa 3.

## O que fica com quem construir

- Nomes de classes, rotas e componentes que não estão fixados acima.
- O formato exato das consultas agregadas do painel, desde que sem N+1.
- O desenho fino dos cartões dentro da linguagem do ranking/`/learning` (antes de tela, trocar para o Sonnet).

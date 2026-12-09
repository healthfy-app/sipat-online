# Fase 3b-3 — Login e sessão no padrão

> **Para quem executa:** superpowers:executing-plans. Plano curto: o roteiro e o mapa de classes já decidem o destino de cada tipo.

**Objetivo:** entrar, a sessão e sair seguem P1 a P9 nas duas portas, a da empresa e a da operação. As rotas ficam no `Identity.Endpoints` e chamam casos de uso. Banco, cookie, limite de tentativas, fila de cadastros e endereço dos vídeos ficam atrás de portas.

**Roteiro:** `docs/superpowers/specs/2026-12-09-refatoracao-solid-design.md` (seção 9) e `docs/superpowers/specs/2026-12-09-refatoracao-mapa-de-classes.md` (Fase 3b).

## Restrições

- Não mudam: as rotas, as políticas, os nomes das rotas, o limite por endereço e por login, as respostas e o status, título e texto de cada recusa.
- Nenhuma migração. O placar só desce.

## Foco da revisão

1. O limite por login é contado antes de qualquer outra coisa, nas duas portas. Quem passou do limite recebe 429 sem a senha ser tentada.
2. Quem espera liberação do cadastro só fica sabendo depois que a senha não abriu, e só com a senha certa do cadastro.
3. A sessão da empresa recusa conta inativa, conta de outra empresa e conta sem empresa. A da operação recusa conta de empresa, inativa ou sem o papel de operador.
4. Um nível dado ou tirado depois do login é escrito no cookie na primeira leitura da sessão.
5. As duas sessões continuam sem cache, e a recusa da sessão continua um 401 sem corpo.

## Tarefas

1. **Casos de uso:**
   - Criar `GetSession`, `GetOperatorSession` e `SignInOperator`, com as portas `ISessionQueries`, `ILoginThrottle`, `IPendingSignups` e `IVideoStorageOrigin`.
   - Levar `SignIn`, `SignOut` e `IUserSignInService` para `Sessions/`.
   - Levar as recusas do login para `IdentityErrors` e criar `ErrorKind.Unauthorized`, com teste antes.
2. **Infrastructure e rotas:**
   - Criar `EfSessionQueries`, o `LoginAttemptLimiter` com `LoginRateLimitOptions` e os adaptadores do cadastro e dos vídeos.
   - Levar `EfCompanyReach` e `TenantClaimsPrincipalFactory` para o módulo e apagar o `PlatformOperatorAuthenticationService`.
   - Criar `SessionEndpoints` e `OperatorSessionEndpoints`.
3. **Testes e documentação:** criar os testes de unidade da sessão, atualizar os `using` dos testes de integração, o placar, o roteiro e o mapa de classes.

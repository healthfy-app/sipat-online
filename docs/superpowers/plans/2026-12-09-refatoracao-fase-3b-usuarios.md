# Fase 3b-1 — Contas de usuário no padrão

> **Para quem executa:** superpowers:executing-plans. Plano curto: o roteiro e o mapa de classes já decidem o destino de cada tipo.

**Objetivo:** as contas de usuário (listas, conta nova, nome, acesso, login, senha, administradores, exclusão, entrar e sair) seguem P1 a P9. As rotas ficam no `Identity.Endpoints`, há um caso de uso por ação, o banco fica no `Identity.Infrastructure` atrás de portas e os erros ficam no catálogo.

**Arquitetura:** a mesma do Tenancy e do Sipats. A Fase 3b sai em PRs menores: 3b-1 contas, 3b-2 equipe e coordenação, 3b-3 login e sessão, 3b-4 perfil e importação, 3b-5 cadastro (autocadastro).

**Roteiro:** `docs/superpowers/specs/2026-12-09-refatoracao-solid-design.md` (seção 9) e `docs/superpowers/specs/2026-12-09-refatoracao-mapa-de-classes.md` (Fase 3b).

## Restrições

- Não mudam: as rotas, as respostas, os códigos de erro, as mensagens e o status HTTP de cada recusa. O contrato de rotas confere as rotas.
- Nenhuma migração.
- O placar só desce.

## Foco da revisão

1. O status de cada recusa deve ser o de antes: 403 para `identity.forbidden` e `identity.role.assignment_forbidden`, 404 para `user.not_found`, 409 para login repetido, último administrador, já administrador, a própria conta, conta inativa e limite de pessoas, e 400 para o resto.
2. A auditoria fica gravada junto com a mudança que ela descreve, e não fica nada pela metade quando a mudança falha (login repetido, senha fraca, papel recusado).
3. Ao perder o perfil de administrador, um administrador criado antes da regra, sem o perfil de participante, continua sendo encontrado e ganha o de participante.
4. O coordenador continua mudando só os colaboradores das unidades dele. Quem está fora do alcance dele não aparece nem na resposta da exclusão.
5. Uma conta nova recebe os treinamentos já no ar. Uma conta recusada não recebe nada.

## Tarefas

1. **Casos de uso:** criar o catálogo `IdentityErrors` e `UserAuditActions`. Criar os sete casos de uso das contas, com `UserAccess`, `ManagedUsers` e `UserJournal`. Criar os cinco casos de uso de credenciais e administradores, com `CompanyPeopleAccess` e as portas `ICompanyPeopleStore`, `ICredentialStore` e `ICompanyAccountStore`. Apagar `UserApplicationService`.
2. **Projetos novos:** `Identity.Infrastructure` (lojas, adaptadores e `IdentityModule`) e `Identity.Endpoints` (rotas das contas e respostas). Apagar os dois serviços da Infrastructure. Ligar no Api, na solução e no Dockerfile.
3. **Testes e documentação:** reescrever os testes de unidade das contas sobre os casos de uso e criar os de credenciais e administradores. As camadas do Identity entram nos testes de arquitetura. Tirar do placar as linhas que sumiram e atualizar o roteiro e o mapa de classes.

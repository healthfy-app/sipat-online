# Fase 3a — Sipats no padrão

> **Para quem executa:** superpowers:executing-plans. Plano curto: o roteiro e o mapa de classes já decidem o destino de cada tipo.

**Objetivo:** o módulo Sipats segue P1 a P9: rotas no `Sipats.Endpoints`, um caso de uso por ação, banco no `Sipats.Infrastructure`, erros nos catálogos e empresa pelo filtro global.

**Arquitetura:** a mesma do Tenancy (Fase 1). A fronteira com o Learning é decidida no ADR 0002.

**Roteiro:** `docs/superpowers/specs/2026-12-09-refatoracao-solid-design.md` (seção 9) e `docs/superpowers/specs/2026-12-09-refatoracao-mapa-de-classes.md` (Fase 3a).

## Restrições

- As rotas, as respostas e os códigos de erro não mudam. O contrato de rotas confere isso.
- Nenhuma migração: as entidades ficam onde o snapshot as conhece.
- O placar só desce.

## Foco da revisão

1. Uma requisição sem empresa (domínio da operação, sem `X-Sipat-Company`) não pode ler treinamentos: sem empresa, o filtro global fica desligado.
2. O status HTTP de cada recusa deve ser o mesmo de antes: 403 para `sipat.forbidden` e `sipat.audience.reach`, 404 para `sipat.not_found`, 409 para as trocas de estado e 400 para o resto.
3. Um público recusado não pode deixar treinamento, conteúdo nem auditoria pela metade.
4. O coordenador continua mudando só os treinamentos das unidades dele.
5. A rota do treinamento pronto (Learning) cria o registro pelo caso de uso e apaga tudo se o plano falhar.

## Tarefas

1. **Domínio:** criar o catálogo `SipatEventErrors` e tirar a repetição de `SipatEvent` (título, descrição e datas conferidos num lugar só, na mesma ordem).
2. **Casos de uso:** criar `SipatsErrors`, os sete casos de uso, `SipatEventAccess`, `SipatEventJournal` e `ManagedSipatEvents`; criar `ISipatEventStore` sem o parâmetro da empresa nas leituras; apagar o serviço antigo; reescrever os testes de unidade.
3. **Projetos novos:** `Sipats.Infrastructure` (com `EfSipatEventStore` e `SipatsModule`) e `Sipats.Endpoints` (rotas e respostas); ligar no Api, na solução e no Dockerfile.
4. **Testes de padrão e documentação:** os testes de padrão e de camadas passam a valer para o Sipats; tirar do placar as linhas que sumiram; atualizar o roteiro e o mapa de classes; escrever o ADR 0002.

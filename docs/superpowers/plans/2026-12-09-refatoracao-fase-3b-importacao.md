# Fase 3b-5 — Importação da planilha no padrão

> **Para quem executa:** superpowers:executing-plans. Plano curto: o roteiro e o mapa de classes já decidem o destino de cada tipo.

**Objetivo:** a importação da planilha do RH segue P1 a P9. A prévia e a gravação são um caso de uso do módulo, a rota fica no `Identity.Endpoints`, e o banco, as senhas e a entrega dos treinamentos ficam atrás de portas.

**Roteiro:** `docs/superpowers/specs/2026-12-09-refatoracao-solid-design.md` (seção 9) e `docs/superpowers/specs/2026-12-09-refatoracao-mapa-de-classes.md` (Fase 3b).

## Restrições

- Não mudam: a rota, a política, o nome da rota, o corpo do pedido, a resposta e o status, o código e o texto de cada recusa, da planilha inteira e de cada linha.
- A ordem das regras de cada linha não muda, porque ela decide qual recusa aparece quando há mais de um problema. Uma linha recusada por falta de vaga continua segurando o login e a matrícula para as linhas seguintes.
- A gravação continua numa transação só, na mesma ordem: vagas, histórico, gravação e confirmação. Depois vêm os setores das unidades, os treinamentos de quem chegou e os de quem mudou de lugar.
- As senhas continuam calculadas em paralelo, fora da transação. Nenhuma migração. O placar só desce.

## Foco da revisão

1. Uma pessoa de outra empresa nunca é lida nem mudada. A tabela de pessoas fica fora do filtro global, e o filtro escrito à mão no armazenamento é o único.
2. Se alguém mudar uma pessoa entre a leitura e a gravação, a planilha inteira falha ("Não foi possível gravar a carga") e nada fica gravado. O carimbo de concorrência é o da leitura.
3. Dois envios ao mesmo tempo (a tela manda a planilha em partes de 100 linhas) não passam do limite de pessoas: a contagem é refeita dentro da transação, com a empresa travada.
4. Uma unidade ou um setor reativado volta a ficar desativado se a gravação falhar, porque a reativação roda dentro da transação.
5. Uma planilha de centenas de pessoas cabe no tempo da requisição: as senhas são calculadas todas de uma vez, em paralelo.

## Tarefas

1. **Caso de uso:**
   - Em `Import/`: criar `ImportParticipants` e as classes de cada parte (ler a linha, o lugar na empresa, julgar, atualizar, criar, planejar, a resposta e gravar), com a porta `IParticipantImportStore`. As recusas vão para `ImportErrors` e `ImportLineErrors`.
   - Em `Passwords/`: criar a porta `IPasswordRules`, que aceita, guarda e compara senhas.
   - Dar a `IParticipantArrival` a forma para muitas pessoas, e a `UserAuditActions` a ação `Imported`.
2. **Infrastructure e rota:**
   - Criar `EfParticipantImportStore` e `IdentityPasswordRules`, e registrar tudo no `IdentityModule`.
   - Criar `ImportEndpoints` e `ImportRequest` no `Identity.Endpoints`.
   - Apagar o `UserManagementEndpoints` do Api e o `ParticipantImportService`, com os registros.
3. **Testes e documentação:**
   - Criar os testes de unidade da importação e quebrar regras de propósito, para ver o teste certo falhar.
   - Atualizar os `using` dos testes de integração, o placar, o roteiro e o mapa de classes.

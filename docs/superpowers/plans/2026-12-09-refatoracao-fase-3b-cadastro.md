# Fase 3b-6 — Cadastro público no padrão

> **Para quem executa:** superpowers:executing-plans. Plano curto: o roteiro e o mapa de classes já decidem o destino de cada tipo.

**Objetivo:** as quatro rotas públicas do cadastro (o que a tela de login oferece, abrir o formulário, mandar o formulário e a situação do pedido) seguem P1 a P9. São casos de uso do módulo, as rotas ficam no `Identity.Endpoints`, e o banco, as tentativas, as senhas e a entrega dos treinamentos ficam atrás de portas. A administração do cadastro (links, mesa e lista do RH) fica para a 3b-7.

**Roteiro:** `docs/superpowers/specs/2026-12-09-refatoracao-solid-design.md` (seção 9) e `docs/superpowers/specs/2026-12-09-refatoracao-mapa-de-classes.md` (Fase 3b).

## Restrições

- Não mudam: as rotas, as políticas de limite, o tamanho máximo do corpo, o `no-store`, o corpo do pedido, a resposta, o status, e o código e o texto de cada recusa.
- A ordem das checagens não muda, porque ela decide qual recusa aparece primeiro e quais recusas são contadas por endereço.
- A gravação continua numa transação só, na mesma ordem: a vaga no link, a fila da tela de login, o login, a conta, a linha da lista do RH, o pedido e o histórico. O login tirado do nome é sorteado com a linha do link travada.
- O hash da senha continua antes da transação, com o mesmo limite de processadores. Nenhuma migração. O placar só desce.

## Foco da revisão

1. Duas pessoas pelo mesmo link, no mesmo instante, nunca ficam com o mesmo login tirado do nome. Por outro link, ou com a planilha ao mesmo tempo, o login seguinte é tentado, até 9 vezes.
2. O mesmo aparelho mandando o formulário duas vezes, em sequência ou ao mesmo tempo, recebe a mesma resposta (o recibo).
3. A tela de login nunca deixa entrar sozinho quem está na lista do RH. Lá, só quem diz o nome do dono fica sabendo que o login existe.
4. Um endereço que passa de 30 recusas no minuto fica sem resposta até o minuto acabar. A tela de login aceita 300 formulários por minuto de cada endereço (no IPv6, de cada rede /64).
5. Se a entrega dos treinamentos falhar depois de a conta ser criada, a conta fica e a resposta é a mesma. Só o log avisa.

## Tarefas

1. **Caso de uso:**
   - Em `Signup/`: criar os casos de uso `GetSignupAvailability`, `OpenSignup`, `RegisterSignup` e `GetSignupStatus`, e o `PendingSignups` do login.
   - Criar as classes de cada parte (achar o link, contar recusas, ler o formulário, conferir a pessoa, conferir com a lista, gravar, tentar de novo e responder pelo recibo), com as portas `ISignupLinks`, `ISignupDirectory`, `ISignupRequestQueries`, `ISignupEntryStore` e `ISignupArrival`.
   - Mover as regras e os enums do cadastro para o Application. As recusas vão para `SignupErrors`.
   - Levar o `ILoginAttemptCounter` para `Sessions/`, e o hash de uma senha para `IPasswordRules`.
2. **Infrastructure e rotas:**
   - Criar os armazenamentos `Ef*`, o `LearningSignupArrival` e o `SignupOptions`, mover o `EfLoginAttemptCounter` e registrar tudo no `IdentityModule`.
   - Criar `PublicSignupEndpoints` e os corpos das rotas no `Identity.Endpoints`.
   - Apagar o `SignupService`, o `SignupRules.cs` e o `SignupWaitingList`, e tirar as quatro rotas do `SignupEndpoints` do Api.
3. **Testes e documentação:**
   - Criar os testes de unidade do cadastro e quebrar regras de propósito, para ver o teste certo falhar.
   - Atualizar os `using` dos testes de integração, o placar, o roteiro e o mapa de classes.

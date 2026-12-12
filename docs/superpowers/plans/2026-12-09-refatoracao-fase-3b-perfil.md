# Fase 3b-4 — Ficha das pessoas e perfil no padrão

> **Para quem executa:** superpowers:executing-plans. Plano curto: o roteiro e o mapa de classes já decidem o destino de cada tipo.

**Objetivo:** a ficha das pessoas e o perfil de cada um seguem P1 a P9.
- A ficha: a lista, mudar a ficha de uma pessoa e pôr muitas numa unidade ou num setor.
- O perfil: meu perfil, a foto, o avatar e os meus dados, com o PDF.

As rotas ficam no `Identity.Endpoints` e chamam casos de uso. O banco, a entrega dos treinamentos, o limite de trocas e o PDF ficam atrás de portas.

**Roteiro:** `docs/superpowers/specs/2026-12-09-refatoracao-solid-design.md` (seção 9) e `docs/superpowers/specs/2026-12-09-refatoracao-mapa-de-classes.md` (Fase 3b).

## Restrições

- Não mudam: as rotas, as políticas, os nomes das rotas, o corpo dos pedidos, as respostas e o status, o código e o texto de cada recusa. O JSON dos meus dados continua com os nomes em português.
- Os cabeçalhos da foto não mudam. Sem `nosniff`, `same-origin` e a política de conteúdo, uma foto poderia ser aberta como página. Com versão no endereço, a foto fica um ano no cache.
- Nenhuma migração. O placar só desce.

## Foco da revisão

1. Uma pessoa de outra empresa nunca é lida nem mudada: a ficha, a mudança em lote e a foto vêm da empresa de quem pede. Só a operação lê a foto de qualquer empresa.
2. O coordenador só vê e muda pessoas das suas unidades, e não põe ninguém numa unidade que não é dele. O administrador vê também quem está sem unidade.
3. Depois de mudar a unidade ou o setor, os treinamentos são entregues de novo. Os coordenadores que perderam a unidade aparecem na resposta; mudar só o setor não mostra ninguém.
4. A foto guardada não leva o que a câmera escreve junto (local, data, aparelho). Quem troca a foto ou o avatar rápido demais recebe 429 antes de qualquer gravação.
5. Ler os meus dados fica na auditoria, e o PDF é feito dos mesmos dados.

## Tarefas

1. **Casos de uso:**
   - Em `Participants/`: criar `ListParticipantProfiles`, `ChangeParticipantProfile` e `ChangeParticipantsPlacement`, com as portas `IParticipantRecordStore`, `IParticipantProfileQueries` e `IPlacementSync`. As recusas vão para `ParticipantErrors`.
   - Em `Profile/`: criar `GetMyProfile`, `ReadProfilePicture`, `SaveProfilePicture`, `RemoveProfilePicture`, `SaveProfileAvatar`, `GetPersonalData` e `GetPersonalDataDocument`, com as portas `IProfileQueries`, `IProfileStore`, `IPersonalDataQueries`, `IPersonalDataDocument` e `IChangePace`. As recusas vão para `ProfileErrors`.
   - Levar para o Application a limpeza da foto (`JpegPicture`), a lista de personagens (`AvatarLooks`) e o endereço da foto (`PictureAddress`).
2. **Infrastructure e rotas:**
   - Criar `EfParticipantRecordStore`, `EfParticipantProfileQueries`, `EfProfileStore`, `EfProfileQueries`, `EfPersonalDataQueries` e os adaptadores `LearningPlacementSync` e `ChatPulseChangePace`. Levar o `PersonalDataPdf` para o módulo.
   - Criar `ParticipantProfileEndpoints` e `ProfileEndpoints` no `Identity.Endpoints`.
   - Apagar o `ProfileEndpoints` do Api, as três rotas da ficha no `UserManagementEndpoints`, o `ParticipantProfileService` e o `ProfileServices`.
3. **Testes e documentação:**
   - Criar os testes de unidade da ficha e do perfil e quebrar regras de propósito, para ver o teste certo falhar.
   - Atualizar os `using` dos testes de integração, o placar, o roteiro e o mapa de classes.

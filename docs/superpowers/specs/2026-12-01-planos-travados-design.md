# Planos travados: tudo aparece, o que é de outro plano convida ao upgrade

Data: 2026-12-01

## O que o usuário decidiu

- O **Bronze é o plano básico e barato**: bem travado e cutucando o tempo todo. Tudo o que o administrador quiser mudar mostra que precisa de upgrade.
- O que é de outro plano **aparece, bloqueado**, com um banner bonito: "Este conteúdo está disponível no plano Diamante" (chat, comentários "e essas coisas").
- O botão "Quero o Prata" é prata, o do Ouro é ouro e o do Diamante é diamante. Tudo o que vende um plano segue o mesmo padrão.
- **Deixar entrar e futucar**: a pessoa abre a tela, mexe e vê como é, mas está bloqueado.
- **Os treinamentos do Bronze são os criados exclusivamente pela operação** (super admin). A empresa entra, vê a grade e não edita nada.
- Os outros planos foram revisados por `sipatonline.com.br/plans.html`.

## Quem tem o quê

| | Bronze | Prata | Ouro | Diamante |
|---|---|---|---|---|
| Treinamentos da operação: ver a grade, usar um pronto, acompanhar | ✓ | ✓ | ✓ | ✓ |
| Colaboradores, relatórios, certificado padrão, autocadastro, curtidas, pedido de ajuda | ✓ | ✓ | ✓ | ✓ |
| Montar o próprio treinamento, datas, publicar e encerrar, capa, para quem é, duplicar | | ✓ | ✓ | ✓ |
| Logo, cores, capa do login e certificado da empresa | | | ✓ | ✓ |
| Jogos, quiz e ranking | | | | ✓ |
| Vídeos da empresa | | | | ✓ |
| Comentários e chat entre colegas | | | | ✓ |

Um lugar só diz quem tem o quê: `PlanFeatures` (`CompanyPlan.cs`) no servidor e `offers` (`plans/offers.ts`) na tela.

## O treinamento no Bronze

1. A operação monta em **Conteúdos** e publica (o modelo fica disponível para as empresas), ou monta direto dentro da empresa. Dentro de uma empresa Bronze a operação monta **livremente**, como em qualquer plano.
2. A empresa vê, em Conteúdos:
   - **os treinamentos dela**, feitos pela operação. Um que ainda não foi publicado aparece como **Em preparação**;
   - **Treinamentos prontos da SIPAT Online**: os modelos marcados "Disponível como SIPAT pronta" ou, enquanto nenhum estiver marcado, todos os publicados que o plano pode usar.
3. Abrir qualquer um mostra a **grade**, dia a dia, só para ver. Nome, datas, vídeos, dias, capa, para quem é, publicar, encerrar, reativar, excluir e duplicar estão lá, com cadeado.
4. Num pronto, **Usar este treinamento** pergunta só quando começa (e, se quiser, a data limite e só dias úteis), publica na hora e entrega aos participantes. É a linha "Escolher dentre os módulos prontos" do site.
5. **Novo treinamento** abre a montagem como demonstração.

## Como trava

- **No servidor, sempre** (`PlanGate`): a recusa é 403 `sipat.plan_required` com o plano e o que foi pedido. A tela que não sabia do cadeado abre a janela de upgrade com essa resposta. A operação passa por todas as portas: é ela que vende o plano e acerta as coisas.
- **Na tela**, três formas:
  - **cadeado** no botão, no menu ou no lugar da coisa, no metal do plano; o clique abre a janela de upgrade;
  - **demonstração** (`TasteBanner`): a tela abre inteira, com o banner em cima, e nada fica salvo. Vale para montar a grade, editor de vídeos, identidade visual, certificado, vídeos da empresa, comentários, chat e ranking (com dados de exemplo). Para jogos, a janela deixa jogar um exemplo;
  - **faixa do próximo plano** (`PlanStrip`) no alto das páginas e **Planos** (`/admin/plano`), com a comparação.
- Todo botão de upgrade leva à conversa de vendas do site (WhatsApp), já dizendo o plano e a empresa.
- Plano desconhecido (a consulta falhou) não trava nada na tela: quem decide é o servidor.

## O que mudou nos outros planos

Revisando pelo site, isto chegava a planos que não o têm, e agora não chega mais: jogos no meio do vídeo, ranking, comentários e os jogos de um treinamento feito quando a empresa tinha um plano maior. Nada é apagado: os jogos ficam guardados e voltam com o upgrade. Um treinamento publicado que a empresa montou antes de descer de plano continua no ar; quem passa a mudá-lo é a operação.

## O que foi decidido por quem constrói (pode mudar)

- "Usar este treinamento" publica sozinho, sem passar pela operação: um plano barato não pode depender de alguém publicar cada um.
- Depois de publicado, data errada só a operação acerta.
- Autocadastro, colaboradores, unidades, curtidas e pedido de ajuda ficam em todos os planos.

## Onde está

- Servidor: `CompanyPlan.cs` (`PlanFeatures`), `PlanGate.cs`, `SipatPlanService` (`ReadyDaysAsync`, `TakeReadyAsync`), `POST /api/admin/sipats/from-ready`; portas em `SipatEventEndpoints`, `SipatPlanEndpoints`, `TrainingEditorEndpoints`, `TrainingAudienceEndpoints`, `CommentEndpoints`, `GameRankingEndpoints`, `LearningEndpoints`. Sem migração.
- Telas: `src/plans` (ofertas, metais, janela, banner, faixa, página de planos), `sipatBuilder/ReadyShelf`, `UseReadyDialog` e `readyModel`.
- Testes: `CompanyPlanApiTests`, `VideoCommentApiTests`, `SipatBuilderPage.test`.

## Fora

Cobrança e upgrade feito pela própria empresa (o upgrade é a conversa de vendas; quem muda o plano é a operação), e mudar a página de planos do site.

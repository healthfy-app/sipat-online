# Comentários nos vídeos e Meu perfil

Data: 2026-11-29

## O que o usuário decidiu

- Uma sessão de comentários embaixo do vídeo, como no print do EDUCASIPAT (campo, contador até 1000, publicar, lista com nome e data, responder).
- Para que serve, nas palavras do sócio: dar feedback e compartilhar experiência; perguntas, poucas vezes.
- A configuração da pessoa (a foto) não pode depender do chat: é separada dele.

## O que foi decidido por quem constrói (pode mudar)

- **Nasce ligado** em toda empresa e em todos os planos. A administração da empresa (ou a operação dentro dela) liga e desliga.
- O comentário é do **vídeo dentro do treinamento** (`SipatEventId` + a referência do vídeo), não da aula: publicar o dia de novo troca ou move as aulas, e os comentários ficam. O mesmo vídeo em dois treinamentos tem os comentários separados.
- Lê e escreve quem é da empresa e tem aquele treinamento. Ninguém de outra empresa, nem colega sem o treinamento.
- Respostas têm um nível só. Apagar ou remover um comentário tira as respostas da tela junto.
- O autor apaga o seu. Quem modera (administração da empresa ou operação) remove o de qualquer um.
- Valem as regras do chat: limpeza do texto, recusa de link e e-mail, palavras bloqueadas, ritmo por pessoa e a **mesma lista de silenciados**.
- Denúncia de racismo, assédio ou ameaça esconde na hora e guarda como prova. Quem denuncia não aparece para ninguém. Quem foi denunciado não decide sobre a própria denúncia. Só a operação encerra a guarda.
- Um comentário com "?" que ninguém da administração respondeu aparece em "Perguntas sem resposta", e um número no menu avisa. Não se promete resposta ao participante: a área é de comentários, não de atendimento.
- 180 dias, como o chat. A conversa inteira sai com o comentário, menos onde há prova guardada.
- A tela pede os comentários só quando a pessoa chega perto deles; nada fica consultando em segundo plano.
- Quem está escrevendo não é levado para o próximo vídeo: a contagem para, ou nem começa.
- Sem anexo. O chat também é só texto: arquivo e foto de colegas à vista de todos são o maior risco de dor de cabeça, e nenhum comentário do print tinha anexo.

## Meu perfil

- Página `/perfil`, no menu de cada pessoa: foto, cadastro (só leitura), baixar os próprios dados. Não depende do chat nem dos comentários.
- No código, saiu da pasta do chat: `Infrastructure/Profile`, `ProfileEndpoints`, `src/profile`. Os endereços e o banco não mudaram.
- Quem modera os comentários pode remover uma foto imprópria. A operação vê as fotos, porque modera todas as empresas.

## Onde está

- Banco: `comments.Comments`, `comments.CommentReports`, `Tenants.CommentsDisabled`.
- Servidor: `Infrastructure/Comments` (`CommentRules`, `CommentService`, `CommentModerationService`), `CommentEndpoints`.
- Telas: `src/comments/VideoComments.tsx` (participante) e `CommentsPage.tsx` (empresa e operação).
- Testes: `VideoCommentApiTests`.

## Fora

Anexo, curtir, aviso de resposta, fórum, exportação para Excel e comentários na prévia do treinamento.

# Pedidos de ajuda e suporte dentro do chat, e perguntas frequentes

Data: 2026-11-30

## O que o usuário decidiu

- O chat continua como conversa geral da empresa, e ganha **um canal específico para pedir suporte, no próprio chat** ("temos que usar o próprio chat"). Não há tela nem menu novo.
- **O participante pede ajuda ao administrador da empresa dele. O administrador pede suporte à SIPAT Online.** Palavras do sócio: "Pro admin da empresa. O admin da empresa pede suporte pra gente."
- Os pedidos formam uma base, e dela sai uma FAQ.

## O que foi decidido por quem constrói (pode mudar)

- **No chat da empresa** (a bolinha verde), acima dos grupos:
  - participante e supervisão: **Pedir ajuda**, que vai para a administração da empresa;
  - administração: **Pedidos de ajuda** (os das pessoas, para responder) e **Suporte SIPAT Online** (os dela, para nós);
  - a operação dentro da empresa vê os dois, e escreve como "Equipe SIPAT Online".
- **No Chat da operação:** a aba **Suporte** (o que as empresas pediram e, só para ler, o que as pessoas delas pediram) e a aba **Perguntas frequentes**. O item Chat do menu mostra quantos esperam.
- **O canal existe em toda empresa e em todo plano**, mesmo onde os grupos do chat estão desligados: a bolinha aparece só com ele. A operação desliga os pedidos dos participantes empresa por empresa, em Empresas e unidades. O suporte do administrador fica sempre ligado.
- O canal não é um grupo: cada problema é um **pedido**, com assunto, conversa e situação. É o que permite saber o que está parado, medir o que mais pedem e virar FAQ. Situações: **Esperando** (a vez é de quem responde), **Respondido** (a vez é de quem pediu) e **Encerrado**. Escrever num encerrado reabre. Respondido e parado há 10 dias encerra sozinho.
- O suporte é da empresa, não de quem escreveu: qualquer administrador dela lê e continua.
- De um pedido de participante, o administrador pede suporte com um toque. Nasce **outro** pedido, ligado ao primeiro; a resposta chega ao administrador, que responde à pessoa. A SIPAT Online não fala direto com o participante.
- Assuntos prontos, com ícone, diferentes para o participante e para a administração. Vai junto com o pedido, e a tela diz que vai: onde a pessoa estava (treinamento e dia, quando dá para saber) e o aparelho.
- **FAQ** escrita pela operação, do zero ou a partir de um pedido (um toque, com aviso de tirar nomes). Cada pergunta tem assunto e para quem é: todos, participantes ou administração. Aparece no canal e, por assunto, **antes** de a pessoa escrever. Sem pergunta publicada, não aparece nada.
- O aviso que se confirma antes de usar o chat vale só para os grupos: pedir ajuda não espera por ele, e quem está silenciado continua podendo pedir.
- O que se aproveita do chat: a bolinha, o painel, o som, o número de novidades, a mesma consulta de estado (nenhuma consulta nova em segundo plano), a limpeza do texto e o ritmo de 12 mensagens por minuto. Não há filtro de palavras nem recusa de link: só quem pediu e quem responde leem.
- Limites: 5 pedidos esperando por pessoa (20 por empresa no suporte), 2.000 caracteres. O mesmo texto enviado duas vezes em seguida é um só.
- Guardado por **12 meses** depois da última mensagem; depois é apagado. A FAQ fica.
- Auditoria: quem abriu, respondeu, encerrou, pediu suporte, ligou ou desligou, e mexeu na FAQ. Nunca o que foi escrito.

## Abordagens

- **Um canal no chat, com pedidos por dentro (escolhida).** Usa o chat que já existe e continua dando uma base de pedidos.
- Um grupo "Suporte" comum no chat: os problemas de todos se misturam numa conversa só, todo mundo lê o de todo mundo, e não vira base de FAQ.
- Uma tela de Ajuda separada do chat: foi a primeira leitura do pedido; o usuário corrigiu.

## Onde está

- Banco: `help.HelpRequests`, `help.HelpMessages`, `help.HelpArticles` e `Tenants.HelpDisabled` (migração `20261226100000_AddHelp`).
- Servidor: `Infrastructure/Help`, `HelpEndpoints`: `/api/help` (a pessoa), `/api/admin/help` (a administração, ou a operação dentro da empresa) e `/api/platform/help` (a operação). O estado do chat (`/api/chat/state`) traz o canal em `help`.
- Telas: `src/chat/help`, dentro de `ChatWidget` e de `ChatOperationPage`.
- Também: "Meus dados", aviso legal, `delete-company.sql`, notas de versão (1.13.0).
- Testes: `HelpApiTests`, `src/chat/help/*.test.tsx`.

## Fora

Anexo e print (o mesmo motivo do chat e dos comentários), aviso por e-mail ou WhatsApp, FAQ própria de cada empresa, nota de satisfação, e pedido de ajuda de quem não consegue entrar (na tela de login continua "fale com o administrador").

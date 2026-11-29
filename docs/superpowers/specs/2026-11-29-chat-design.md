# Chat da empresa, com auditoria e LGPD

Data: 2026-11-29

## O que o usuário decidiu

- Chat entre colaboradores, no plano Diamante, fechado por empresa. Só grupos: um geral e um por unidade.
- Foto de perfil e foto na mensagem. Auditoria.
- A operação entra nos chats de todas as empresas, por unidade. O administrador entra nos da empresa dele, por unidade.
- A operação liga e desliga por empresa e por unidade, e mantém a lista de palavras bloqueadas.
- Na tela: bolinha verde no canto direito com ícone de chat, que abre o chat.
- Rodapé com um aviso legal pequeno, que abre uma página de texto simples sobre LGPD.

## O que foi decidido por quem constrói (pode mudar)

- **Nasce desligado** em toda empresa, inclusive Diamante. Ligada a empresa, todas as unidades ativas entram, e a operação desliga uma a uma.
- O participante e o supervisor veem o geral e a própria unidade. O administrador e a operação veem todos. Quem modera é o administrador ou a operação.
- A operação aparece como "Equipe SIPAT Online". Entrar num grupo que se modera fica na auditoria.
- Antes do primeiro uso a pessoa lê um aviso (quem vê, por quanto tempo, como denunciar) e confirma; guarda-se a versão e a hora.
- Mensagem com palavra bloqueada não é enviada. A comparação ignora acento, caixa, letra repetida, número no lugar de letra e separador dentro da palavra. A auditoria guarda a tentativa, nunca o texto.
- Remover esconde do grupo; quem modera ainda vê o conteúdo até o fim do prazo. Denunciar e silenciar entram junto.
- Mensagens, fotos e denúncias são apagadas depois de 180 dias, por rotina diária. A auditoria fica, sem conteúdo.
- Fotos: só JPEG, até 400 KB, guardadas no banco. O servidor retira os metadados (local e aparelho). 10 fotos por pessoa por dia, 12 mensagens por minuto.
- A pessoa baixa os próprios dados ("Meus dados").
- O aviso legal descreve só o que o sistema faz de fato. Não afirma conformidade total.

## Abordagens

- **Consulta curta com cache por grupo (escolhida).** O chat aberto pergunta a cada 4 s, o fechado a cada 60 s. O último número de cada grupo fica na memória, então a pergunta sem novidade custa quase nada. Nenhuma peça nova na VM.
- Conexão permanente (SignalR/SSE): mais imediato, mas uma conexão por pessoa no nginx e na API, com milhares ao mesmo tempo na semana da empresa.
- Serviço de chat de terceiros: custo mensal e dados pessoais fora de casa.

## Plano

1. Banco: `chat.Messages`, `Pictures`, `Reports`, `Mutes`, `Acceptances`, `BlockedWords`, `identity.UserPictures`, e as marcas na empresa e na unidade.
2. Servidor: `ChatService`, filtro de palavras, limpeza de JPEG, rotina de retenção, `/api/chat` (empresa), `/api/admin/chat` (operação dentro da empresa), `/api/platform/chat` (liga/desliga e palavras), `/api/privacy/my-data`.
3. `delete-company.sql` apaga também o chat.
4. Telas: bolinha e painel, moderação, liga/desliga e palavras na operação, aviso legal, notas de versão (1.6.0).

## Fora

Conversa particular, conversa entre empresas, anonimizar uma pessoa (depende de decidir o que acontece com os certificados) e bloquear o portal inteiro de uma unidade.

# Dias por data: cada dia abre na sua data

Data: 2026-12-01

## O que o usuário pediu

Algumas empresas querem que o treinamento fique bloqueado para o dia exato em que acontece: no dia 1 ninguém vê o dia 2; no dia 3 de 5, a pessoa vê o 1, o 2 e o 3. O futuro não se vê, o passado sim. Pediu o desenho da tela de edição e da configuração do treinamento, e aprovou os dois ("Aprovo, pode fazer").

## O que foi aprovado

Uma escolha por treinamento, **Liberação dos dias**:

- **Tudo de uma vez** (o padrão): como sempre foi. Nada muda nos treinamentos que já existem.
- **Cada dia na sua data**: o dia abre à meia-noite da data dele, no horário de Brasília, e não fecha mais. Os anteriores continuam abertos até a data limite.

| Tela | Como aparece |
|---|---|
| Configuração (treinamento novo) | "Como os dias abrem para os participantes?", dois cartões com miniatura, e a frase com as datas reais |
| Edição (a grade) | dois botões ao lado de Início e Data limite; em cada coluna, "Aberto", "Aberto hoje", "Abre amanhã" ou "Abre 10/12" |
| Usar um pronto (Bronze) | a chave "Cada dia abre na sua data", abaixo de "Só dias úteis" |
| Duplicar | a cópia leva a escolha do original, e dá para mudar |
| Visão do participante | quem edita vê tudo; os dias que ainda não abriram têm cadeado |

Para o participante:

- O dia que ainda não abriu aparece com nome, cadeado e "Abre amanhã" ou "Abre qui, 10/12". Não entra.
- No fim do dia, se o próximo ainda não abriu, o botão Próximo diz quando ele abre.
- A trava é só a data: quem perdeu o dia 1 entra direto no 3.

## Regras

- **Vale no servidor.** Um dia que ainda não abriu vai para a tela sem os vídeos; vídeo, arquivo do vídeo, imagem, jogos, progresso, curtida e comentário dele são recusados, também pelo link direto.
- O que a pessoa já fez fica guardado se a trava for ligada depois. Certificado e relatórios contam como antes.
- Com a opção ligada, todo dia precisa de data. O rascunho salva sem ela (a grade ainda está sendo montada); a tela não deixa salvar à mão nem publicar, e o servidor recusa publicar, também pela lista e pelo editor de vídeos.
- A empresa muda a partir do Prata, como as datas. No Bronze ela escolhe só ao usar um treinamento pronto; depois de publicado, só a operação muda.
- A escolha chega aos participantes junto com o resto, no "Salvar e atualizar participantes".

## Caminhos considerados

- **Uma escolha por treinamento** (escolhido): um clique, usa as datas que já existem.
- Um cadeado em cada coluna: dá para abrir um dia antes, mas são cinco cliques e é fácil esquecer um.
- Opção fixa na empresa: trancaria também a integração, que precisa ficar toda aberta.

## Como ficou por dentro

- `PlatformCourses.OpensByDay`: a escolha, no conteúdo do treinamento, ao lado da data limite. Um template também tem a sua; quem usa ou copia começa com ela.
- `LearningTracks.OpensOn`: a data em que o dia entregue abre; nula quando abre logo. É escrita na entrega, para que cada consulta do participante saiba se o dia está aberto sem ir atrás do treinamento.
- `DayOpening`: um lugar só diz que dia é hoje em Brasília e se um dia já abriu.
- Na tela, o servidor diz o que está fechado (`isLocked`). A página aberta durante a virada, ou deixada aberta de um dia para o outro no celular, pergunta de novo sozinha.

## Escolhas de quem construiu (podem mudar)

- A contagem do treinamento ("5 dias · 24 vídeos") inclui os dias que ainda não abriram.
- Com todos os dias abertos já vistos, a caixa do treinamento diz quando abre o próximo, e a bola de assistir vira um cadeado.

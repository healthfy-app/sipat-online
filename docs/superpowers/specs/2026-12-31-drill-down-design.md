# Drill down: todo número abre quem ou o que está nele

Data: 2026-12-31 · Pedido: do usuário, no chat · Branch: `feat/drill-down`

## Por quê

Do usuário: "quero drill down em todo o app que se pode ter", e depois: "mapea e faz".

O levantamento achou perto de 90 números em umas 25 telas. Menos de um terço reage a um clique, e cada um de um jeito: um filtra a lista de baixo, outro abre um diálogo, outro troca de página. "3 pendentes" quase sempre deixa a pergunta seguinte sem resposta: quem são?

## A regra

**Número que soma registros abre os registros.** Do número para a lista, da lista para a pessoa, da pessoa para o dia e o vídeo.

1. **A lista sai da mesma conta que o número.** Quem conta guarda *quem*, e o número é o tamanho. No servidor, a contagem e a lista usam a mesma consulta. Número e lista não têm como discordar.
2. **Um caminho só no app inteiro:** um painel ao lado, por cima da página. A página fica onde estava. Voltar desfaz um passo e acha a lista como ela ficou: a busca, a ordem, a rolagem e a linha.
3. **Quando a lista do número já está logo abaixo dele, o número filtra essa lista** (Colaboradores, Pendentes, Empresas). Abrir um painel com a mesma tabela que já está na tela seria repetir.
4. **Quem vê a lista é quem já via o número.** Nada novo é exposto a ninguém: coordenador só alcança as unidades dele, parceiro só lê, e o nome de quem denuncia não aparece em lugar nenhum.
5. **Zero não abre.** Um número sem registro atrás (estimativa do IBGE, contador de tentativas) também não.

6. **Quando outra página já é aquela lista, o número leva a ela**, na aba e no filtro certos: comentários de uma empresa, pessoas de um parceiro, treinamentos de uma categoria.
7. **Painel aberto de uma escolha que só existe na tela** (o treinamento e o dia da Qualidade, um sorteio ainda não feito) não vai para o endereço: recarregar perderia a escolha e mostraria outra conta. Para esses há o `useHeldDrill`.

## Caminhos considerados

**A. Painel ao lado, com o caminho no endereço (escolhido).** Cada passo é uma entrada do histórico: o Voltar do celular fecha um passo de cada vez, recarregar mantém o que estava aberto e o endereço pode ser mandado para alguém. Uma peça só, usada por todas as telas.

**B. Cada número leva à página de lista, com um filtro no endereço.** Menos código novo, mas perde o lugar, e metade dos números não tem página que os liste (quem fez o Dia 2, quem assistiu ontem, quem jogou). Seriam filtros novos em telas que não foram feitas para eles.

**C. Cada tela abre a linha para baixo.** Já existe em curtidas e no financeiro, e continua onde está. Não serve de regra: um cartão no alto da página não tem para onde crescer.

## As peças (`src/drill/`)

| Peça | O que faz |
| --- | --- |
| `drillSteps.ts` | lê e escreve o caminho no endereço: `?detalhe=pendentes.pessoa_<id>`; não toca no resto do endereço |
| `useDrill.ts` | abrir, voltar um passo, fechar tudo |
| `DrillPanel.tsx` | o painel; cada tela registra, por nome, o que cada passo mostra. Passo desconhecido encerra o caminho ali |
| `DrillNumber.tsx` | um número que abre o que conta |
| `RecordTable`, `RecordList`, `ServerRecordList` | a lista: busca, ordem por coluna e 100 por página, como as outras do app |
| `collaborators/person/` | o detalhe de uma pessoa, último passo de quase todo caminho: treinamentos, dias, vídeos, jogos, certificados e o relatório |

## O mapa

"Navegador": os registros já estavam na tela, faltava mostrá-los. "Servidor": a rota passou a mandar a lista, ou nasceu uma.

### Empresa

| Tela | Número | Abre | De onde |
| --- | --- | --- | --- |
| Visão geral | cartões, "Como estão as pessoas", etapas, presença por dia, unidades, colunas dos gráficos, recebem, não recebem, horas assistidas | as pessoas, com o que aquele número sabe de cada uma | navegador |
| Colaboradores | cartões | filtra a lista de baixo | navegador |
| Colaboradores, Certificados | nome, "Ver andamento" | a pessoa | navegador |
| Cadastros, Administração | pessoas por unidade e por setor | as pessoas | navegador |
| Autocadastro | esperando, na lista do RH, já entraram, vagas usadas de um link, esperando de um link | os pedidos e os nomes | servidor |
| Curtidas | curtidas, pessoas que curtiram, feedbacks, curtidas do dia, quem assistiu a um vídeo | as pessoas e o que disseram | servidor |
| Ranking | jogaram, ainda sem pontos, pessoas de um setor ou unidade | as pessoas | servidor |
| Ranking, Jogos | quem jogou, acertos de uma pergunta | as pessoas, com pontos e estrelas | servidor |
| Sorteio | na urna, já estariam na urna hoje | as pessoas, com as chances de cada uma | servidor |
| Quem recebe (publicar) | vão receber, não vão receber | as pessoas, antes de publicar | servidor |
| Vídeos | usado em n treinamentos | os treinamentos | navegador |

### Operação

| Tela | Número | Abre | De onde |
| --- | --- | --- | --- |
| Empresas | ativas, de demonstração, inativas | filtra a lista de baixo | navegador |
| Empresas | participantes; participantes de uma empresa | as empresas e, em cada uma, as pessoas | navegador e rota que já existia |
| Colaboradores de uma empresa | a pessoa | o mesmo detalhe que a empresa vê | rota que já existia |
| Pendentes | esperando você, a receber, em atraso, em dia | filtra a lista de baixo | servidor |
| Financeiro | recebido, a receber, vendas, por mês, em atraso, renovações, pessoas nas vendas | as vendas | navegador |
| Pedidos de orçamento | nos últimos 7 dias | os pedidos | servidor |
| Mapa | empresas, cidades, estados | as empresas | navegador |
| Qualidade | vídeos assistidos, não começaram, com travamento, por conexão, aparelho, qualidade, Dia, caminho, hora, vídeo | as pessoas, com as sessões de cada uma | servidor |
| Calendário | empresas e treinamentos do ano, empresas ainda com treinamento aberto, cada dia da linha do tempo | as empresas e os treinamentos; o dia | servidor |
| Parceiros | empresas, pessoas, gestores | as empresas, as pessoas e os gestores | servidor |
| Catálogo | usado n vezes, treinamentos de uma categoria, quem jogou | os treinamentos; as pessoas, de todas as empresas | servidor |
| Chat, o que mais pedem | pedidos de um assunto | os pedidos e, de cada um, a conversa | servidor |

### Parceiro

Empresas, pessoas e treinamentos em andamento abrem as empresas dele. "Concluíram n de m" abre quem concluiu.

### Sem registro atrás, então não abre

- "n tentativas" de um link de autocadastro: é um contador, ninguém é guardado.
- "Empresas precisam fazer SIPAT", no mapa: estimativa do IBGE.
- Quem denunciou um comentário: por regra, não aparece para ninguém.
- Médias ("tempo médio para começar"): não são a conta de ninguém.
- Quem gostou de um jogo e que alternativa cada pessoa marcou: ficam só como número. Mostrar com nome pede mudança no texto de privacidade.
- As árvores de escolha de unidades: o clique ali já marca a unidade.
- Totais de conteúdo que já estão em cima da própria lista (dias e vídeos de um treinamento, jogos de um dia).

## O que muda no que já existia

Na Visão geral, clicar em "Pendentes", numa situação ou numa etapa filtrava a tabela no fim da página. Passa a abrir o painel, como todos os outros números. A tabela do fim da página continua, com todo mundo, e o nome abre a pessoa.

## Desempenho

Uma empresa pode ter 5.000 pessoas. As listas só são montadas quando abertas, mostram 100 por página, e as que vêm do servidor vêm em páginas.

## Testes

- O caminho no endereço, o painel (voltar acha a lista como estava, o foco volta para a linha) e as contas de cada tela: Vitest.
- Quem pode ver o quê e a conta igual à lista: testes de unidade dos casos de uso; os que precisam de banco rodam no CI.

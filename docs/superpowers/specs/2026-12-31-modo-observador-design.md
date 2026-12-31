# Modo observador: a operação vê os treinamentos como um colaborador, sem deixar rastro

Data: 2026-12-31 · Pedido: do usuário, no chat · Branch: `feat/ver-como-colaborador`

## Por quê

Do usuário: "entrando numa empresa como administrador desde o OPS, eu quero ver a trilha de vídeos como um colaborador vê, mas sem impactar nada, pra saber como está a coisa". E, logo depois: "não é necessariamente readonly, é como um modo observador".

Hoje a operação entra na empresa (`/admin/*`) e vê números, mas não vê a tela que as pessoas usam. Para ver, teria de criar uma conta de colaborador, e essa conta entraria nas contas da empresa.

## Objetivos

1. Dentro de uma empresa, a operação abre **os treinamentos como um colaborador os vê agora**: a lista, a página do treinamento, o dia, o vídeo, os jogos, as curtidas e os comentários.
2. Ela pode **usar** a tela: tocar o vídeo, jogar, curtir. A tela reage como reagiria para o colaborador.
3. **Nada fica registrado**: nem progresso, nem sessão de reprodução, resultado de jogo, curtida, comentário, ranking, certificado, distribuição de dia ou medida de qualidade. O que continua anotado é a entrada da operação na empresa, uma vez por dia e por pessoa, como em qualquer tela da administração.
4. A tela diz o tempo todo que é o modo observador, e a saída está à vista.

## Fora deste projeto

- Ver como uma **pessoa específica**, com o progresso dela: isso é o relatório da pessoa.
- Abrir o modo para o administrador da empresa ou para o gestor do parceiro. O administrador já é colaborador e tem a área dele.
- Certificados, ranking, sorteio e perfil dentro do modo: são de uma pessoa, e o observador não é uma. O ranking como as pessoas veem já existe em `/admin/ranking`.

## O que não pode acontecer

- Uma visita da operação mudar um número da empresa.
- O modo mostrar o que os colaboradores não veem mais, como um treinamento que terminou numa empresa com prazo.
- A tela do colaborador mudar por causa do modo.

## Caminhos considerados

**A. Rotas próprias, que só leem (escolhido).** A operação lê por `/api/admin/observation/*`, com o mesmo formato de `/api/learning/*`. Os casos de uso não recebem nenhuma porta que escreve. A tela é a mesma, e quem a abre injeta de onde vêm os dados.
- Seguro por construção: esquecer alguma coisa dá um dado a menos na tela, nunca um dado gravado.
- Custo: rotas e casos de uso novos, todos curtos.

**B. A operação passa pelas rotas do colaborador com um cabeçalho "observador", e as gravações viram nada.** Menos código novo, mas falha do lado errado: uma rota nova que esqueça o cabeçalho grava na empresa. Também mistura duas pessoas em todo caso de uso.

**C. Uma conta fantasma de colaborador por empresa.** Sem código na tela, mas a conta entra em relatório, ranking, vagas do plano e sorteio, que é o que o pedido quer evitar.

## Como fica

### Domínio e aplicação (Learning)

- `Observation/` reúne os casos de uso: a home, o dia, os jogos do dia e o vídeo. `ObservedCompany` guarda a regra comum: quem pergunta é a operação dentro de uma empresa, e os dias são os dos treinamentos **publicados** da empresa que os colaboradores têm agora.
- "Agora" é regra de quem já a tem: `ITrainingWindow` ganha `ParticipantsFreezeAsync`, o que a lista dos colaboradores deixa de fora, seja quem for que pergunte. `FreezeAsync` continua dispensando a operação e passa a usar o mesmo cálculo.
- Um dia que ainda não abriu aparece fechado, sem os vídeos, como para o colaborador. Os jogos seguem o plano da empresa.
- O dia observado é o mesmo `DeliveredDay`, sem o progresso de ninguém. O que a tela recebe é o mesmo `LearningExperience`.

### A porta dos arquivos (Strategy)

O colaborador abre capa, foto e vídeo pelo dia dele; a operação abre os mesmos arquivos pelo catálogo, por rotas `ManagePlatform` que já existem e só leem. `IDayDoor` diz por onde cada um entra:
- `ParticipantDoor` dá os endereços de `/api/learning/*`;
- `OperationDoor` dá os de `/api/platform/catalog/*`.

Os endereços dos arquivos de um vídeo ficam num lugar só (`VideoFileAddresses`), para as duas portas.

### O vídeo sem a sessão

Hoje abrir um vídeo faz duas coisas: acha os arquivos e abre a sessão que prova o que foi assistido. `IVideoMediaProvider` passa a fazer a primeira, sem gravar. O colaborador soma a sessão (`ParticipantPlayback`); o observador fica só com a primeira. Em desenvolvimento muda só quem acha os arquivos.

### Curtidas e comentários (Engagement)

As mesmas leituras, por um observador que não é ninguém ali: nada é "meu", nada está curtido por ele, e ele não modera. O vídeo é achado pelo dia (`IOpenVideos`), sem precisar da distribuição, e quem diz que o treinamento está publicado é o módulo dos treinamentos (`IPublishedTrainings`). A leitura das curtidas sai da porta que grava.

### Tela

- `LearnerDoor` (contexto, como o `CompanyDoor`) diz à área do colaborador de onde vêm os dados, para onde vai o que é feito, onde as páginas moram e quais regras o player segue. O padrão é o colaborador, então nada muda para ele.
- O observador tem a porta dele: lê pelas rotas novas e guarda **na memória da aba** o que ele faz, para a tela reagir. Ao sair do modo, acaba.
- Uma trava de lint impede tela de treinamento de falar com o servidor sem passar pela porta. É o que mantém o "nada fica registrado" quando alguém mexer nessas telas depois.
- O vídeo anda livre para a frente: quem confere não precisa assistir tudo. Chegar ao fim conclui o vídeo na visita, e aparece o que vem depois dele.
- As páginas moram em `/admin/observador`. O menu da empresa ganha "Ver como colaborador", só para a operação, e a faixa do topo passa de "Modo operador · Administrando X" para "Modo observador · Vendo X", com "Voltar ao painel".
- O seletor de unidade some nessas páginas: os treinamentos observados são os da empresa inteira. A unidade escolhida volta ao sair.
- Comentários: dá para ler. Escrever, denunciar e curtir comentário ficam fora.

## Rotas

Todas `GET`, todas `ManagePlatform`, com a empresa no cabeçalho de sempre:

| Rota | Espelha |
| --- | --- |
| `/api/admin/observation/home` | `/api/learning/home` |
| `/api/admin/observation/tracks/{trackId}` | `/api/learning/tracks/{trackId}` |
| `/api/admin/observation/tracks/{trackId}/activities` | o mesmo, no colaborador |
| `/api/admin/observation/tracks/{trackId}/lessons/{lessonId}/playback` | o `POST` do colaborador, sem a sessão |
| `/api/admin/observation/tracks/{trackId}/lessons/{lessonId}/like` | o mesmo, no colaborador |
| `/api/admin/observation/tracks/{trackId}/lessons/{lessonId}/comments` | o mesmo, no colaborador |
| `/api/admin/observation/comments/{commentId}/replies` | o mesmo, no colaborador |

## Como se confere

- Teste de API: a operação percorre todas as rotas do modo e **nenhuma tabela do banco muda de tamanho nem de conteúdo**. Os colaboradores e a administração recebem 403.
- Testes de unidade: o que a lista deixa de fora, o dia fechado, o plano sem jogos, os endereços de cada porta.
- Tela: testes da porta do observador e da faixa, e a passagem pelo navegador num ambiente local.

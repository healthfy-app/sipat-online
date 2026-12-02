# Administradores, coordenadores e colaboradores

Data: 2026-12-01 · Situação: aprovado pelo usuário em 01/12/2026 ("Pode construir") · É o projeto que `2026-11-25-treinamentos-por-unidade-design.md` deixou de fora ("gestor que só enxerga a sua unidade")

## O que o usuário decidiu

- Refatorar o sistema dos administradores em níveis: **operação (super admin)**; na empresa, **administrador** e **coordenadores (por unidades)**.
- **Todo usuário da empresa é considerado também um colaborador.**
- O **administrador da empresa está acima do coordenador** e **pode delegar coordenadores**.
- O **coordenador acessa os treinamentos da própria unidade, e não os de outras**.
- O **administrador da empresa vê tudo**.
- **Está errado** a Visão geral mostrar um colaborador sem unidade para todas as unidades.
- Explorar o sistema inteiro e escrever os melhores fluxos.

## A regra em uma página

| Nível | Quem é | Até onde alcança | Quem dá o nível |
|---|---|---|---|
| **Operação** (super admin) | SIPAT Online | todas as empresas | configuração do servidor |
| **Administrador** | da empresa | a empresa inteira, inclusive quem está sem unidade | a operação |
| **Coordenador** | da empresa | só as unidades que lhe deram, uma ou mais | um administrador, ou a operação |
| **Colaborador** | todos da empresa, inclusive os dois de cima | só o que é dele | cadastro, planilha ou autocadastro |

1. **O nível é um crachá em cima do colaborador, nunca outro tipo de conta.** Mesmo login, mesma senha, mesmo andamento. Administrador e coordenador aparecem na lista, têm unidade e setor, recebem treinamento, contam nos números e no limite de acessos.
2. **O servidor decide, a tela só mostra.** Coordenador que digita o endereço, abre um link antigo ou chama a API recebe "não encontrado" para tudo o que é de outra unidade.
3. **Uma pessoa é da unidade que está no cadastro dela agora. Um treinamento é das unidades que estão no "Para quem" agora.** Comentário, mensagem, pedido de ajuda e certificado seguem a pessoa: quem mudou de unidade passa inteiro para o outro coordenador. O coordenador cuida do treinamento que é **só** das unidades dele; o que também alcança outras (empresa inteira, várias unidades, um setor de todas) ele vê e acompanha, e não muda.
4. **Quem está sem unidade não é de unidade nenhuma.** Tem um lugar só dele, "Sem unidade", que só o administrador e a operação veem.
5. **Os números de um treinamento contam só quem o recebe.**
6. **Ninguém mexe em conta do próprio nível nem de cima, e ninguém muda o próprio nível.** A empresa nunca fica sem um administrador ativo.
7. **Todo nível dado, mudado ou retirado fica registrado:** quem, quando, de qual unidade.

## Como está hoje (o que a exploração achou)

Lido na `origin/dev` de 01/12/2026 (1.16.2): 141 rotas em `/api/admin`, os serviços por trás delas e as telas.

### Níveis

- Existem cinco papéis no código: `PlatformOperator`, `SuperAdmin` (da empresa), `ClientAdmin`, `Supervisor` e `Participant`. **Não existe coordenador.**
- A regra de cada papel está espalhada em 65 lugares de 34 arquivos do servidor (`IsInRole(...)`), e repetida na tela (`App.tsx`).
- **Nenhuma das 141 rotas confere a unidade de quem pede.** O seletor de unidade é filtro de tela: quem manda outro `unitId`, ou nenhum, recebe a empresa inteira.
- Toda empresa criada pela operação nasce com um administrador `ClientAdmin` (`EfInitialClientAdminProvisioner.cs:81`), e só `SuperAdmin` e a operação nomeiam alguém (`CompanyAccountService.cs:135`). Por isso **nenhum administrador de cliente consegue delegar nada hoje**.
- `SuperAdmin` de empresa só nasce na empresa semeada pela configuração (desenvolvimento e testes); nenhuma tela cria. `Supervisor` só se cria pela tela `/platform/users`, que não tem link em lugar nenhum.

### "Todo mundo é colaborador" está pela metade

- O administrador já tem o papel de participante e recebe treinamento, mas `WithoutAdmins` o tira da lista, do limite de acessos, da planilha do RH, do cadastro (não dá para lhe dar unidade) e da troca de senha.
- **Ninguém troca a senha de um administrador**: nem outro administrador, nem a operação (`EmployeeCredentialService.cs:100`). É preciso tirá-lo da administração, trocar a senha e devolver.
- **Um administrador comum inativa ou renomeia qualquer conta da empresa**, inclusive a de outro administrador e a própria: `RenameAsync` e `ChangeActiveStatusAsync` (`UserApplicationService.cs:163` e `:200`) não olham de quem é a conta, nem se a empresa ficaria sem administrador. *É uma falha de segurança, anterior a este projeto.*

### A Visão geral e quem está sem unidade

O erro que o usuário viu tem mais de uma causa. As três primeiras foram reproduzidas executando as funções da própria tela:

1. **Os números contam todo mundo, não quem recebe o treinamento** (`participantProgress.ts:132`). Empresa com Vila Velha, Serra e uma pessoa sem unidade; a SIPAT de Vila Velha entregue só a Vila Velha, onde a única pessoa concluiu: a tela diz **3 pessoas e 33%**, com as linhas "Serra 0%" e "Sem unidade 0%". O certo é 1 pessoa e 100%. Por isso a pessoa sem unidade aparece no treinamento de todas as unidades.
2. **Inativos entram no percentual.** Três ativos, os três concluíram, dois inativos: a tela diz 60%.
3. **Os gráficos somam o administrador e os totais não** (`TenantLearningDashboardPage.tsx:219`, `:271`, `:277`): os dois números da mesma tela não batem.
4. **O treinamento nasce para a empresa inteira sem ninguém escolher.** Sem alvo, `TrainingAudience.Includes` diz sim para qualquer um, inclusive quem não tem unidade. E é fácil nascer assim: criado com "Todas as unidades" no topo; **duplicado** (a cópia perde o "Para quem", `SipatsPage.tsx:119`); ou quando a segunda chamada que grava o público falha, porque o erro é engolido (`SipatBuilderPage.tsx:100`).
5. **O cartão não mostra "Empresa inteira"** (`SipatsPage.tsx:220` só mostra o público quando há alvo), então ninguém percebe.
6. **"Todas as unidades" quer dizer "sem filtro"**, e quem não tem unidade aparece ali como se fosse de todas.
7. **Na operação, Participantes ignora a unidade escolhida no menu** (`CompanyPage.tsx:105`): qualquer unidade mostra a mesma lista.

De onde vem a pessoa sem unidade: o formulário "Um colaborador" e a planilha aceitam unidade em branco sem avisar; o administrador criado com a empresa nasce sem e não dá para lhe dar uma. No autocadastro a unidade já é pedida.

## Quem pode o quê

✓ pode · **unidade** pode, só no que é das unidades dele · ver só consulta · — não vê

| | Operação | Administrador | Coordenador | Colaborador |
|---|---|---|---|---|
| **Níveis** | | | | |
| Dar e tirar o nível de administrador | ✓ | — | — | — |
| Delegar e retirar coordenação | ✓ | ✓ | — | — |
| Ver quem administra e o histórico | ✓ | ✓ | — | — |
| **Pessoas** | | | | |
| Ver colaboradores e andamento | ✓ | ✓ | unidade | — |
| Adicionar, importar planilha | ✓ | ✓ | unidade | — |
| Mudar de unidade | ✓ | ✓ | só entre as dele | — |
| Ver e colocar quem está sem unidade | ✓ | ✓ | — | — |
| Login, senha, inativar, excluir | ✓ | coordenador e colaborador | colaborador da unidade | — |
| Criar, renomear, desativar unidade | ✓ | ✓ | — | — |
| Setores da unidade | ✓ | ✓ | unidade | — |
| **Treinamentos** | | | | |
| Só da unidade: montar, publicar, encerrar, duplicar | ✓ | ✓ | unidade | — |
| Da empresa ou de várias unidades | ✓ | ✓ | ver (e duplicar para a unidade dele) | — |
| De outra unidade | ✓ | ✓ | — | — |
| Escolher "Empresa inteira" no Para quem | ✓ | ✓ | — | — |
| Usar um treinamento pronto (Bronze, vale para a empresa) | ✓ | ✓ | — | — |
| Fazer os próprios treinamentos, certificado, ranking | | ✓ | ✓ | ✓ |
| **Acompanhar** | | | | |
| Visão geral, Excel, CSV, certificados | ✓ | ✓ | unidade | — |
| **Entrada de gente** | | | | |
| Fila do autocadastro | ✓ | ✓ | unidade | — |
| Links de autocadastro | ✓ | ✓ | presos à unidade, sempre com liberação | — |
| Tela de login, lista do RH, entrar na hora | ✓ | ✓ | — | — |
| **Conversa** | | | | |
| Comentários: responder, remover, silenciar | ✓ | ✓ | unidade | — |
| Chat: moderar | ✓ | ✓ | grupo da unidade | — |
| Pedidos de ajuda: responder | ✓ | ✓ | unidade | — |
| Suporte SIPAT Online: pedir | | ✓ | — (pede ajuda ao administrador) | — |
| **Empresa** | | | | |
| Identidade visual, certificado, vídeos, plano, ligar e desligar comentários, regras do ranking | ✓ | ✓ | — | — |

### Quem mexe em quem

"Cadastro" é nome, matrícula, contato, unidade e setor. "Conta" é login, senha, acesso, exclusão e nível.

| Quem age | Em colaborador | Em coordenador | Em administrador | Em si mesmo |
|---|---|---|---|---|
| Operação | cadastro e conta | cadastro e conta | cadastro e conta | — |
| Administrador | cadastro e conta | cadastro e conta | só cadastro | só cadastro |
| Coordenador | cadastro e conta, na unidade | só vê | só vê | só vê |

## Os fluxos

### 1. A operação abre a empresa e nomeia quem administra

1. **Nova empresa** continua como é: nome, plano, limite e o primeiro administrador. Ele já nasce colaborador e ocupa um acesso.
2. Em **Empresa › Administração** (hoje "Administradores"), a operação vê os administradores e os coordenadores de cada unidade, e dá o nível de administrador de dois jeitos: **escolher um colaborador** (mesma conta) ou **criar uma conta nova**.
3. **Remover da administração** devolve a pessoa a colaborador, e ela pode virar coordenadora. O último administrador ativo não sai.
4. A operação **troca a senha e o login** do administrador ali mesmo (hoje ninguém consegue).

### 2. O administrador delega a coordenação

Três portas, o mesmo diálogo:

- **Colaboradores** → menu da linha, ou vários marcados → **Delegar coordenação**.
- **Unidades e setores** → em cada unidade, **Coordenadores: Maria · João · + escolher**.
- **Administração** → cada unidade com os seus coordenadores; a que não tem mostra **Sem coordenador · Escolher**.

```
Delegar coordenação                                              ✕
Maria Souza · trabalha em Vila Velha

Quais unidades ela vai coordenar?
 [x] Vila Velha    300 pessoas    a unidade da pessoa
 [ ] Serra         250 pessoas    já coordena: Ana Costa
 [ ] Cariacica     149 pessoas    sem coordenador

 Passa a                               Não vê
 ✓ acompanhar a unidade                ✕ as outras unidades
 ✓ cadastrar e liberar pessoas         ✕ quem está sem unidade
 ✓ montar e publicar treinamentos      ✕ identidade visual, plano e lista do RH
   da unidade

 O login, a senha e os treinamentos da pessoa continuam os mesmos.
                                   [Cancelar]  [Delegar coordenação]
```

- A unidade da pessoa já vem marcada. Uma pessoa coordena quantas unidades for preciso, e uma unidade tem quantos coordenadores quiser.
- Com **várias pessoas marcadas**, a primeira opção é **Cada uma coordena a própria unidade** (um clique para a empresa inteira); a segunda, **Todas nestas unidades**. Quem está sem unidade fica de fora da primeira, e o diálogo diz quem.
- Só conta ativa. Quem já é administrador não aparece: alcança tudo. Em grupo, quem não puder fica de fora com o motivo, e os outros vão (como já é em Excluir).
- Vale no servidor **na hora**. O menu de gestão aparece para a pessoa no próximo acesso, ou em até 5 minutos se ela já estava dentro; o aviso diz isso.
- Empresa **sem unidades** não tem coordenador: o diálogo cria a primeira unidade ali mesmo. Nela nada mais muda: não há seletor com "Sem unidade", nem pergunta de "Para quem", nem coluna nova.

### 3. Mudar e retirar a coordenação

1. O mesmo diálogo, aberto por **Mudar**: desmarcar uma unidade tira só aquela; desmarcar todas retira a coordenação. "A pessoa deixa de ver Vila Velha agora. O que ela montou continua da unidade."
2. **Retira sozinho** quando a pessoa é inativada ou excluída (reativada, volta como colaborador), quando vira administrador, ou quando a unidade é apagada. Unidade só **desativada**, com gente dentro, continua com o seu coordenador.
3. **Não muda sozinho** quando o coordenador troca de unidade como colaborador. A mensagem pergunta: "A pessoa agora trabalha em Serra e coordena Vila Velha. [Manter] [Passar a coordenação para Serra] [Retirar]".
4. A sessão aberta de quem perdeu o nível não alcança mais nada no pedido seguinte, e termina em até 5 minutos.

### 4. O primeiro acesso do coordenador

1. Entra com o login de sempre e cai na **Visão geral da unidade**. Na primeira vez, um cartão diz o que mudou ("Agora você coordena Vila Velha"), com os três caminhos: ver quem falta, cuidar das pessoas, montar um treinamento.
2. O menu é o do administrador sem o que não é dele, e o título diz de quem é a tela:

```
 ADMINISTRADOR                          COORDENADOR DE UMA UNIDADE
 ┌ VENDO ─────────────────┐             ┌ SUA UNIDADE ───────────┐
 │ Empresa inteira      ⌄ │             │ Vila Velha             │  fixo, sem lista
 └────────────────────────┘             └────────────────────────┘
   Empresa inteira     700
   Vila Velha          300              COORDENADOR DE DUAS OU MAIS
   Serra               250              ┌ SUAS UNIDADES ─────────┐
   Cariacica           149              │ As minhas unidades   ⌄ │
   ─────────────────────                └────────────────────────┘
   ⚠ Sem unidade         1

 APRENDIZAGEM                           APRENDIZAGEM
 Meus treinamentos                      Meus treinamentos
 GESTÃO DA EMPRESA                      GESTÃO DA UNIDADE
 Visão geral                            Visão geral
 Conteúdos                              Conteúdos
 Vídeos da empresa                      Colaboradores
 Identidade visual                      Autocadastro
 Colaboradores                          Comentários
 Administração            ← novo        Ranking dos jogos
 Autocadastro
 Comentários
 Ranking dos jogos
```

3. Endereço de outra unidade, ou tela que não é dele: "Esta página é de outra unidade" ou "é do administrador da empresa", com o botão de voltar. Nunca uma tela vazia ou um erro solto.
4. **Meu perfil** passa a dizer "Coordena: Vila Velha".

### 5. As pessoas da unidade

1. **Colaboradores** mostra todos da unidade, com o papel em um selo (Administrador, Coordenador) e, para o administrador, um filtro de papel.
2. **Adicionar um:** o coordenador vê a unidade já preenchida e fixa (com duas ou mais, escolhe entre as dele). O administrador **escolhe** a unidade; o campo começa em "Escolha a unidade", e "Definir depois" é uma escolha, não o silêncio.
3. **Planilha:** a prévia separa as linhas sem unidade: "12 linhas sem unidade: [escolher uma] [deixar para depois]". Do coordenador, linha sem unidade entra na dele (com duas ou mais, na escolhida no topo); linha de outra unidade é recusada, e a planilha não cria unidade. Um login que já é de alguém de fora do alcance dele, inclusive de quem está sem unidade, recebe sempre a mesma resposta: "Esse login já está em uso na empresa. Peça ao administrador para trazer a pessoa para a sua unidade." Ela não diz de quem é nem de onde.
4. **Editar, trocar senha, inativar, excluir:** pela tabela "quem mexe em quem". Botão que a pessoa não pode usar não aparece.
5. **Mudar de unidade:** o administrador muda para qualquer uma, e os treinamentos vão junto, como hoje. O coordenador só entre as unidades dele. Quem sai da unidade sai da tela dele na hora.
6. **Limite de acessos** é da empresa, e o número contratado só o administrador vê. Cheio, o coordenador lê: "A empresa chegou ao limite. Fale com o administrador."

### 6. Os treinamentos

**O administrador cria**

1. Em empresa com unidades, o começo do treinamento pergunta **Para quem?**: Empresa inteira ou escolher unidades e setores. Com uma unidade no topo, ela já vem marcada; com "Empresa inteira" no topo, **nada vem marcado** e é preciso escolher.
2. O público é gravado **junto** com o treinamento, na mesma transação. Não existe mais o instante em que ele é de todos.
3. O quadro, o cartão em Conteúdos, a Visão geral e Colaboradores mostram o "Para quem" sempre, inclusive "Empresa inteira".
4. **Publicar** confirma com nome e número: "Publicar para Vila Velha: 300 pessoas recebem agora."
5. **Duplicar** leva o "Para quem" do original e abre o diálogo para trocar.

**O coordenador**

| O treinamento é para | O coordenador de Vila Velha |
|---|---|
| Vila Velha, ou setores de Vila Velha | monta, publica, encerra, duplica, troca o setor |
| Vila Velha e Serra | vê e acompanha os dele, depois de publicado; duplica para Vila Velha |
| Empresa inteira, ou um setor de todas as unidades | o mesmo, depois de publicado |
| Serra | não vê, nem pelo link |

1. Criar já nasce para a unidade dele. No "Para quem" só aparecem as unidades dele e os setores delas; "Empresa inteira" e "Em todas as unidades" não existem para ele. O servidor recusa público vazio vindo de um coordenador: vazio é a empresa inteira.
2. No que é só para ver, o cartão diz **Da empresa**, o quadro abre para consulta e não há botão que mude nada. Há **Fazer um igual para a minha unidade**: um rascunho novo, dele, com os mesmos dias. Rascunho que não é só das unidades dele ele não vê.
3. Se o administrador ampliar o público de um treinamento da unidade, ele vira só consulta para o coordenador; se restringir de volta, o coordenador recupera. Quem manda é o "Para quem", não quem criou.
4. O plano continua valendo: no Bronze ninguém da empresa monta, então o coordenador acompanha.
5. Jogo: o coordenador usa os da empresa, cria e duplica; muda ou apaga só o que ele criou e que não esteja em treinamento fora das unidades dele. Vídeo: envia pelo quadro (se o administrador já aceitou o termo); renomear, capa e excluir são do administrador.

### 7. Acompanhar

1. **Com um treinamento escolhido, contam só os que o recebem.** Os cartões dizem "300 recebem · 120 concluíram · 40%". Inativos ficam fora do percentual. Gráficos, totais, tabela, Excel e CSV usam as mesmas pessoas.
2. **"Todas as unidades" vira "Empresa inteira".** Quem está sem unidade aparece só ali e em "Sem unidade", com o selo, e nunca sob uma unidade.
3. **Por unidade** ganha a coluna Coordenador e mostra só as unidades que recebem aquele treinamento. A linha **Sem unidade** vem separada, com "Colocar em uma unidade".
4. O coordenador vê a mesma tela com a unidade dele; com duas ou mais, o quadro Por unidade só com as dele.
5. Colaboradores abre em "Todos os treinamentos" (é a lista de gente). Escolhido um, mostra quem recebe e "mais 12 não recebem · mostrar".
6. Na operação, a lista da empresa segue a unidade do menu, ganha as colunas Unidade e Papel, e passa a se chamar **Colaboradores**, como no portal.

### 8. Quem está sem unidade

1. Só existe em empresa com unidades. Aparece no seletor ("Sem unidade · 1"), numa faixa no alto da Visão geral e de Colaboradores, e some quando não há ninguém. Administrador sem unidade conta como qualquer um (é colaborador), e pode se colocar na sua.
2. Um clique abre a lista; **Colocar em uma unidade** usa o diálogo que já existe, para uma ou para todas.
3. Enquanto isso, a pessoa recebe só o que é da empresa inteira, como hoje; nenhum coordenador a vê; os pedidos de ajuda e o autocadastro dela vão para o administrador.

```
⚠ 1 pessoa sem unidade. Ela não aparece para nenhum coordenador e não recebe
  treinamento de unidade.                         [Colocar em uma unidade]
```

### 9. Autocadastro

1. Quem se cadastra dizendo "Vila Velha" cai na fila do coordenador de Vila Velha **e** na do administrador; quem decidir primeiro decidiu. O número no menu de cada um conta só o que é dele.
2. O coordenador libera, recusa e corrige o nome, a matrícula e o setor. Se a pessoa não é da unidade, **Não é da minha unidade** tira a unidade do pedido e o deixa só com o administrador.
3. Links: o coordenador cria, edita e encerra os da unidade dele, sempre com a unidade fixa e sempre com liberação. Entrar na hora, a tela de login e a lista do RH são do administrador.

### 10. Comentários, chat, ajuda e ranking

1. **Comentários:** o coordenador lê, responde, remove, decide denúncia e silencia o que é de gente da unidade dele. A resposta sai com o nome e a marca "Administração". Ligar e desligar é do administrador.
2. **Chat:** está no Geral e nos grupos das unidades que coordena; modera o grupo delas e, no Geral, o que é de gente da unidade. A auditoria do chat é do administrador.
3. **Ajuda:** o pedido de um colaborador chega ao coordenador da unidade e ao administrador. O coordenador também **pede** ajuda, e o pedido dele só o administrador vê. Suporte à SIPAT Online continua sendo do administrador.
4. **Ranking:** todos veem como participante. As regras e o prêmio são do administrador.

### 11. A operação dentro da empresa

Continua como é: "Entrar como administrador", com a faixa do modo operador, e alcança tudo. O que ela dá ou tira de nível entra no histórico da empresa como "Equipe SIPAT Online".

### 12. Administração: a tela que junta tudo

`/admin/administracao` (administrador) e `/platform/companies/:id/administracao` (operação; o endereço antigo `administradores` redireciona).

```
Administração                                      [+ Delegar coordenação]
Quem cuida da empresa e de cada unidade.

ADMINISTRADORES · alcançam a empresa inteira
 (RP)  R. P.            login        Vila Velha       quem muda é a SIPAT Online
COORDENADORES · alcançam só a unidade
 Vila Velha   300 pessoas   Maria S. · João L.                        [Mudar]
 Serra        250 pessoas   Ana C.                                    [Mudar]
 Cariacica    149 pessoas   ⚠ Sem coordenador                       [Escolher]
HISTÓRICO
 01/12 14:20  R. P. delegou Vila Velha a Maria S.
 01/12 09:02  Equipe SIPAT Online deu a administração a R. P.
```

## Como o servidor garante

- **Um lugar só responde "quem é e até onde alcança"**: `CompanyReach` (uma por pedido), com o nível e as unidades (`null` = todas). Os `IsInRole` espalhados pelos serviços saem e passam a perguntar a ele:
  - `Narrow(unidade pedida)`: a unidade da tela ∩ o alcance. Nenhuma consulta de pessoas roda sem isso.
  - `Covers(unidade)`: esta pessoa é dele?
  - `Sees(alvos)` e `Owns(alvos)`: vê o treinamento? pode mudar o treinamento (todo alvo é unidade dele)?
  - `Commands(nível da outra conta)`: pode mexer na conta?
- O administrador e a operação não pagam nada por isso. O coordenador paga **uma consulta por pedido** (por chave), e por isso a retirada vale na hora, sem depender do cookie. O cookie só diz que a pessoa é coordenadora (para abrir a porta da rota); as unidades nunca estão nele.
- **As portas ficam explícitas.** Cada rota de `/api/admin` e `/api/tenant` é de um destes: da empresa (administrador e operação), da unidade (entra o coordenador, com o alcance aplicado), ou só da operação. Rota nova sem isso não passa no teste.
- **O que é de outra unidade responde 404**, como se não existisse. Rota que não é do nível responde 403 com o motivo.
- **`CoordinatorDoorsTests`**, no molde do `OpenDoorsTests`: uma empresa com Vila Velha e Serra, um coordenador de Vila Velha, e um teste que chama **todas** as rotas de leitura e falha se qualquer resposta trouxer uma pessoa, um treinamento, um pedido ou um comentário de Serra; e todas as de escrita, com alvos de Serra, e falha se alguma aceitar.
- **A tela recebe do servidor o que pode** (`can`), na sessão, em vez de repetir a regra dos papéis. `App.tsx` deixa de comparar nomes de papel.
- Onze rotas que nenhuma tela usa (`GET` e `POST /users`, `/learning/tracks…`, `/sipats/{id}/tracks`, `/sipats/{id}/publish`, `/registry/rules`) ficam só para administrador e operação.

### Onde muda

| Área | Arquivos | A regra |
|---|---|---|
| Pessoas | `UserApplicationService`, `EfUserAccountStore`, `ParticipantProfileService`, `EmployeeCredentialService`, `CompanyAccountService`, `ParticipantImportService` | some `WithoutAdmins`; `Narrow` nas listas; `Commands` em conta; cadastro pela tabela; último administrador protegido em **todos** os caminhos |
| Limite | `PeopleLimit` | contam todos os ativos da empresa |
| Unidades | `CompanyRegistryService` | o coordenador recebe só as dele, com os setores delas; cria e tira setor nelas |
| Treinamentos | `SipatEventApplicationService`, `SipatPlanService`, `TrainingAudienceService`, `TrainingEditorEndpoints`, `CompanyVideoEndpoints` | `Sees` para ler, `Owns` para mudar; público gravado na criação; `CopyAsync` leva o público |
| Acompanhar | `LearningService`, `EfLearningStore`, `LearningEngagementEndpoints`, `FindCertificateAsync` | `Narrow` nas pessoas e `Sees` nos treinamentos das linhas |
| Autocadastro | `SignupDeskService`, `SignupLinkService`, `SignupRosterService` | fila, foto e links por unidade; porta e lista fechadas ao coordenador |
| Conversa | `CommentRules`, `CommentModerationService`, `ChatService`, `HelpRules`, `HelpDeskService` | modera e responde o que é de gente da unidade |
| Entrada | `TenantClaimsPrincipalFactory`, `IdentityEndpoints` | sessão com nível, unidades e `can` |
| Operação | `EfPlatformUserDirectoryStore`, `CompanyPage` | unidade, papel e a tela Administração |
| Tela | `App.tsx`, `trainings/unitScope`, `TenantLearningDashboardPage`, `participantProgress`, `collaborators/*`, `sipatBuilder/*`, `registry/*`, `signup/*`, `comments/*`, `chat/*` | os fluxos acima |
| Fora do código | aviso legal ("a administração" inclui o coordenador da sua unidade), manual, notas de versão, `delete-company.sql` | |

## Banco e migração

- Tabela nova `identity."UnitCoordinators"`: `UserId`, `UnitId` (chave), `TenantId`, `CreatedAt`, `CreatedBy`; some junto com a pessoa ou com a unidade. **É coordenador quem tem pelo menos uma linha**: não há um segundo lugar para ficar em desacordo. O papel no cookie é derivado dela.
- `GameModules."CreatedBy"`, para o coordenador mudar o jogo que ele fez.
- `SuperAdmin` de empresa vira `ClientAdmin` (a migração troca, a semente passa a criar `ClientAdmin`). Dar o nível de administrador fica só com a operação.
- `Supervisor` deixa de existir: a conta vira colaborador. Antes do deploy, contar quantas há em produção (uma consulta de leitura, com a permissão do usuário); se houver, o administrador decide quem vira coordenador antes de subir. A tela órfã `/platform/users` sai.
- **Nenhuma migração mexe em "Para quem", em entrega, em andamento ou em certificado.** Ninguém ganha nem perde treinamento por causa do deploy.

## Ordem de entrega

**O usuário pediu um PR só (01/12/2026): as três partes saem juntas, na 1.17.0.** A lista abaixo é a ordem em que foram construídas; os números 1.18.0 e 1.19.0 não existem como versões.

1. **1.17.0 · Números certos, "Para quem" à vista e a trava entre administradores.** Corrige o que o usuário viu: seções 6 (parte do administrador), 7 e 8, sem papel novo (a coluna Coordenador do quadro Por unidade vem na 1.19.0). E fecha a falha de segurança que já está no ar: inativar e renomear passam a olhar de quem é a conta, e o último administrador fica protegido. *Servidor pequeno, o resto é tela.*
2. **1.18.0 · Todo mundo é colaborador.** Administrador na lista, com unidade e no limite; a tabela "quem mexe em quem" inteira; operação troca a senha do administrador; `SuperAdmin` de empresa e `Supervisor` saem. No dia do deploy, os administradores que nunca puderam ter unidade aparecem em "Sem unidade", com o selo do papel, para serem colocados. *Quase tudo servidor.*
3. **1.19.0 · Coordenadores.** `CompanyReach`, todas as rotas, `CoordinatorDoorsTests`, e então as telas: Administração, delegar, menu do coordenador, autocadastro, conversa. *Servidor primeiro; servidor e tela sobem juntos, para não existir coordenador sem cerca.*

Antes de cada parte de tela, avisar o usuário para trocar para o Sonnet.

## Abordagens

- **A. Um alcance no servidor, por pessoa e unidade. ← recomendada.** Uma tabela, um serviço, todas as consultas passam por ele, e um teste anda por todas as rotas. Mexe em muito lugar, uma vez só, e deixa a regra em um lugar.
- **B. Papel "Coordenador" e filtro na tela.** Uma semana a menos. Descartada: quem abre o endereço ou chama a API vê as outras unidades, que é exatamente o que o usuário pediu para não acontecer.
- **C. Cada unidade vira uma empresa.** A separação já pronta entre empresas resolveria o acesso. Descartada: pessoa, treinamento, marca, limite, chat e relatório se partem, e mudar alguém de unidade vira mudar de empresa.
- **D. Filtro automático no banco.** Descartada: esconde linhas também de quem precisa ver a empresa toda para decidir certo (login único, limite, lista do RH, entrega), e o erro aparece como dado errado, não como falha.

## O que foi decidido por quem constrói (pode mudar)

1. **O coordenador monta e publica** os treinamentos da unidade dele, e não só acompanha. "Acessar" foi lido assim porque "delegar" passa responsabilidade.
2. **Só a operação dá o nível de administrador**, como já é na prática. O administrador delega coordenadores.
3. **Administrador e coordenador contam no limite de acessos.** Uma pessoa, um acesso. Quem já estiver no limite não perde ninguém; só não adiciona até abrir vaga.
4. **"Empresa inteira" mostra também quem está sem unidade**, com o selo. Tirá-lo do total esconderia gente que fez o treinamento da empresa.
5. **Quem está sem unidade continua recebendo o que é da empresa inteira.** Mudar isso agora tiraria treinamento de gente no meio da SIPAT.
6. Unidade **não vira obrigatória**: quem cadastra escolhe uma ou escolhe "Definir depois".
7. Coordenação em **todos os planos**; o que o plano não tem continua travado, e o botão de upgrade fica só para o administrador.
8. Inativar retira a coordenação; reativar não devolve.
9. O coordenador adiciona, inativa e exclui colaborador da unidade dele, gastando o limite da empresa.

## O que não pode acontecer

- Um coordenador ler um nome, um número ou um título de outra unidade, por qualquer caminho.
- Um treinamento mudar de público, ou alguém perder ou ganhar treinamento, por causa do deploy.
- A empresa ficar sem administrador ativo.
- Um treinamento ser de todos por um instante, ou por engano.
- Existir em produção coordenador sem a cerca do servidor.

## Fora

Coordenador por setor, coordenação com prazo (férias), coordenador que delega outro, permissões ligadas e desligadas pessoa a pessoa, regional (grupo de unidades), a operação "ver como o coordenador", aviso por e-mail, e o quadro Por setor.

## Fica com quem constrói

- A forma das rotas novas (`GET /api/admin/team`, `PUT /api/admin/users/{id}/coordination`), o nome dos `can` e como "Sem unidade" viaja no filtro.
- Onde a faixa "sem unidade" entra em cada tela, e o celular.
- Os testes: no mínimo `CoordinatorDoorsTests`; a tabela "quem mexe em quem", célula por célula; o último administrador por todos os caminhos; criar, duplicar e publicar com público; os números da Visão geral com unidade, sem unidade, inativo e administrador; planilha e autocadastro do coordenador. Os testes que hoje dependem de `SuperAdmin`, `Supervisor` e "Esse login é de um administrador" mudam com a regra.

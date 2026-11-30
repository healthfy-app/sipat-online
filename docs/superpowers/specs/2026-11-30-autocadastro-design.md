# Autocadastro pelo link da empresa

Data: 2026-11-30

## O que o usuário decidiu

- A pessoa se cadastra sozinha no endereço da empresa, com uma chave de acesso que nós disponibilizamos. A chave já vem dentro do link.
- A tela tem de ser linda e elegante, e já deixa a pessoa pôr a foto.
- Serve para **muita gente ao mesmo tempo**.
- **Não pode dar brecha** para entrar quem não deve.
- Pesquisar na internet como os outros fazem.
- Amou o desenho do crachá. **O fundo é o verde da SIPAT; crachá, formulário, cartaz e o crachá vazio da fila usam a cor e a logo da empresa; os cards de link ficam verdes.**
- O melhor de animações e texturas, condizentes com o crachá. Elegância e qualidade máximas.
- **Segurança máxima**, e quem entra sem ser convidado não pode ver nenhuma imagem sensível.
- No formulário a palavra é **Login** (não "Matrícula").
- A fila "Esperando" se atualiza sozinha.
- A lista do RH é em **campos**, uma linha por pessoa, e não em texto livre (nomes compostos).
- **Na tela de login de cada empresa** a pessoa também se cadastra, pelo mesmo fluxo, e entra em Esperando. **Sem chave de acesso, ela fica na lista de espera** (pedido de 30/11/2026, 1.11.0).

## O que a pesquisa mostrou

| Produto | O que serviu para nós |
|---|---|
| Senior Konviva (o mais parecido, brasileiro) | link geral ou por unidade; com aprovação a conta nasce inativa; matrícula repetida manda entrar ou falar com o administrador |
| Slack | um link para até 400 pessoas, com validade; desligar o link não mexe em quem já entrou |
| SuccessFactors, Moodle | chave com data de fim e número de usos |
| W3C, *Capability URLs* | chave impossível de adivinhar, com validade, revogável, várias por empresa; nada de terceiros na página; 410 quando acabou |
| OWASP | foto refeita e sem metadados; limite de tamanho; limite de tentativas; nunca guardar senha aberta |
| GOV.UK | uma coisa por tela, Voltar no alto, guardar o que já foi digitado, dizer o que acontece depois |

## A regra

**Ninguém entra só com o link.** O link deixa pedir. Quem põe para dentro é **uma pessoa da empresa**, que vê a foto e os dados e libera. Se a empresa quiser, ela liga por link a entrada na hora de **quem está na lista do RH** (nome e login batem); nasce desligada, porque nome e matrícula de colega não são segredo. Não existe entrada de quem só tem o link, nem como opção: assim não há como deixar a porta aberta por engano. Pela tela de login, sem chave, ninguém entra na hora: nem quem está na lista do RH.

## O que foi decidido por quem constrói (pode mudar)

### O link
- 15 caracteres sorteados (75 bits), sem letras que se confundem, em três grupos: `7K2M9-QXD4T-RB8WH`. Guardada como resumo (SHA-256) para procurar e cifrada para mostrar de novo.
- Fica depois do `#`: `https://empresa.sipatonline.com/cadastro#7K2M9-QXD4T-RB8WH`. O que vem depois do `#` não sai do navegador: não aparece no registro do servidor nem em link de terceiros. Quem só tem a chave (num cartaz) digita em `/cadastro`.
- Um link serve para muita gente. A empresa pode ter vários (um por unidade, por turno), e desligar um não atinge os outros.
- Sempre tem **prazo** (nasce com 15 dias, até 1 ano) e **vagas**. "Trocar a chave" mata o link vazado na hora; quem já entrou fica.
- Só funciona no endereço da empresa dele.
- O link pode já fixar a unidade e o setor; aí a pessoa nem vê a pergunta.
- Por link se escolhe o que pedir: matrícula, e-mail, telefone e foto (não pedir, opcional, obrigatória).
- **Quem pode pedir:** quem tiver o link (padrão) ou só quem está na lista do RH. **Quem entra:** ninguém sem ser liberado (padrão), ou quem está na lista entra na hora.

### A porta da tela de login
- Toda empresa tem uma, **ligada desde o começo**, sem ninguém criar nada. O botão "Fazer meu cadastro" fica embaixo de "Entrar no portal" e abre o formulário direto. A empresa desliga e liga na aba Links; desligada, só se cadastra quem tiver um link.
- É uma linha de `SignupLinks` (`AtLogin`), uma por empresa, criada no primeiro uso ou na primeira mudança. Não tem chave, prazo nem vagas, e não passa pelos endereços dos links (não dá para trocar a chave, editar ou excluir).
- **Sempre espera.** O servidor não deixa entrar na hora mesmo que alguém marque isso no banco.
- **Não conta quem existe.** Pelo link, um login repetido responde "já existe um acesso". Na tela de login, que fica na frente de qualquer um, só ouve isso quem disser também o nome do dono do login; para os outros é um pedido como qualquer outro, e a empresa vê o alerta "Já existe um acesso com esse login" (liberar não faz nada).
- **Contra enxurrada:** 300 formulários por minuto de cada rede (o aparelho reenvia sozinho; um auditório inteiro passa), e a fila dela tem tamanho: o número de pessoas contratadas, entre 200 e 3.000 (sem limite contratado, 1.000). Cheia, ninguém mais pede por ali até alguém decidir. A empresa recusa todos os que vieram por ela de uma vez.
- **O que mostra a quem abre:** nome e logo da empresa e, para a pessoa escolher, o nome das unidades e dos setores. "Perguntar a unidade e o setor" desliga isso; aí quem libera preenche.
- Também dá para aceitar só quem está na lista do RH (que espera do mesmo jeito) e escolher o que pedir.
- Onde se pergunta a chave, e quando um link não vale mais, há "Continuar sem chave", que leva à lista de espera.

### O pedido (quarentena)
- Quem não está na lista vira um **pedido**, fora da tabela de pessoas: não aparece em Colaboradores, não ocupa acesso contratado, não entra, ninguém vê a foto além de quem decide.
- Liberar cria a conta com a senha que a pessoa já escolheu. Recusar apaga os dados na hora e devolve a vaga do link.
- "Liberar todos sem alerta" só existe quando há lista do RH para conferir, e não pega quem tem alerta: matrícula fora da lista, matrícula da lista com outro nome, login que já é de alguém, nome igual ao de um colaborador.
- Quem espera, quem foi recusado e quem só tem o link não veem imagem nenhuma além da logo da empresa e da capa do login. Um teste pede, sem sessão, todos os endereços da API e falha se algum responder (OpenDoorsTests).
- Formulário largado no meio se apaga em 15 minutos, com a foto: o próximo no aparelho não vê nada de quem estava antes.
- Pedido esquecido some em 60 dias.

### A lista do RH
- Matrícula e nome (unidade e setor, se tiver), por planilha ou colada do Excel. O nome, a unidade e o setor que valem são os da lista: o certificado sai certo mesmo que a pessoa digite "maria silva".
- Bate quando a matrícula é igual e o primeiro e o último nome também. Cada linha vale uma vez.
- Alguém esperando com a matrícula de um colega não segura o colega que está na lista.

### Contra quem tenta adivinhar
- Uma rede com 30 recusas num minuto não é mais respondida naquele minuto, nem quando acerta.
- Cada link aguenta um número de palpites errados (um quarto das vagas, de 40 a 200). Passou disso, a lista não põe mais ninguém para dentro por ele: todos esperam, a empresa vê o aviso e decide trocar a chave ou dizer que são pessoas dela.

### Muita gente junta
- O limite por rede é alto (a fábrica inteira sai por um endereço só) e conta separado do login.
- Vaga do link e acesso contratado são contados com a linha travada: duas pessoas nunca pegam a mesma última vaga.
- Mandar de novo (internet caiu no meio) não cria duas contas: o recibo que o aparelho sorteia identifica o pedido.
- O mesmo aparelho serve a várias pessoas: "Cadastrar outra pessoa" limpa tudo, e a tela final volta ao início sozinha depois de um tempo parada.
- A senha é embaralhada antes de travar qualquer linha, com um teto de quantas ao mesmo tempo.

### A conta
- Sempre participante, o que quer que venha no pedido.
- Login: a matrícula; sem matrícula, um gerado do nome (`maria.souza`). Mostrado grande no fim.
- Senha: a regra da plataforma, 6 caracteres e nenhuma outra exigência, só não pode ser igual ao login (pedido de 30/11/2026, "libera a senha mais fácil"; antes eram 8 e as fáceis de adivinhar eram recusadas). O que segura quem tenta adivinhar é o bloqueio por tentativas do login.
- Quem tentar entrar antes da liberação, com a senha certa, lê que está aguardando; com a senha errada, lê o mesmo "Login ou senha inválidos" de sempre.

### A tela
- A pessoa monta o próprio **crachá**: nome, unidade e foto aparecem nele enquanto ela preenche. No fim ele recebe o selo (aguardando ou liberado), e a tela avisa sozinha quando a empresa libera.
- Uma coisa por tela: quem é, onde trabalha, foto, senha. Voltar do navegador funciona e nada se perde.
- A foto é da câmera ou da galeria, com enquadramento por arrastar e aproximar, refeita no aparelho (512 px, sem local nem dados do celular).

### Quem administra
- "Autocadastro" no menu da empresa e no da operação dentro da empresa, com o número de quem espera. Três abas: Aguardando, Links, Lista do RH.
- Cada link copia o endereço, mostra o QR e imprime um cartaz A4.
- Administrador da empresa e operação. Supervisor só consulta: não vê.

## Onde está

- Banco: esquema `signup` (`SignupLinks`, `SignupRequests`, `SignupRoster`).
- Servidor: `Infrastructure/Signup`, `SignupEndpoints`.
- Telas: `src/signup`.
- Testes: `SignupApiTests` e os da tela.

## Fora

Confirmação por e-mail ou SMS, reconhecimento facial, CAPTCHA, convite individual, aprovação por supervisor, campos livres.

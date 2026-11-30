# Autocadastro pelo link da empresa

Data: 2026-11-30

## O que o usuário decidiu

- A pessoa se cadastra sozinha no endereço da empresa, com uma chave de acesso que nós disponibilizamos. A chave já vem dentro do link.
- A tela tem de ser linda e elegante, e já deixa a pessoa pôr a foto.
- Serve para **muita gente ao mesmo tempo**.
- **Não pode dar brecha** para entrar quem não deve.
- Pesquisar na internet como os outros fazem.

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

**Ninguém entra só com o link.** O link deixa pedir. Quem põe para dentro é a **lista do RH** (nome e matrícula batem: entra na hora) ou **uma pessoa da empresa** (vê a foto e os dados e libera). Não existe "entrada direta", nem como opção: assim não há como deixar a porta aberta por engano.

## O que foi decidido por quem constrói (pode mudar)

### O link
- 15 caracteres sorteados (75 bits), sem letras que se confundem, em três grupos: `7K2M9-QXD4T-RB8WH`. Guardada como resumo (SHA-256) para procurar e cifrada para mostrar de novo.
- Fica depois do `#`: `https://empresa.sipatonline.com/cadastro#7K2M9-QXD4T-RB8WH`. O que vem depois do `#` não sai do navegador: não aparece no registro do servidor nem em link de terceiros. Quem só tem a chave (num cartaz) digita em `/cadastro`.
- Um link serve para muita gente. A empresa pode ter vários (um por unidade, por turno), e desligar um não atinge os outros.
- Sempre tem **prazo** (30 dias, até 1 ano) e **vagas**. "Trocar a chave" mata o link vazado na hora; quem já entrou fica.
- Só funciona no endereço da empresa dele.
- O link pode já fixar a unidade e o setor; aí a pessoa nem vê a pergunta.
- Por link se escolhe o que pedir: matrícula, e-mail, telefone e foto (não pedir, opcional, obrigatória).
- **Quem pode:** "quem está na lista entra na hora, os outros esperam" (padrão) ou "só quem está na lista".

### O pedido (quarentena)
- Quem não está na lista vira um **pedido**, fora da tabela de pessoas: não aparece em Colaboradores, não ocupa acesso contratado, não entra, ninguém vê a foto além de quem decide.
- Liberar cria a conta com a senha que a pessoa já escolheu. Recusar apaga os dados na hora e devolve a vaga do link.
- "Liberar todos sem alerta" não pega quem tem alerta: matrícula fora da lista, matrícula da lista com outro nome, nome igual ao de um colaborador.
- Pedido esquecido some em 60 dias.

### A lista do RH
- Matrícula e nome (unidade e setor, se tiver), por planilha ou colada do Excel. O nome, a unidade e o setor que valem são os da lista: o certificado sai certo mesmo que a pessoa digite "maria silva".
- Bate quando a matrícula é igual e o primeiro e o último nome também. Cada linha vale uma vez.

### Muita gente junta
- O limite por rede é alto (a fábrica inteira sai por um endereço só) e conta separado do login.
- Vaga do link e acesso contratado são contados com a linha travada: duas pessoas nunca pegam a mesma última vaga.
- Mandar de novo (internet caiu no meio) não cria duas contas: o recibo que o aparelho sorteia identifica o pedido.
- O mesmo aparelho serve a várias pessoas: "Cadastrar outra pessoa" limpa tudo, e a tela final volta ao início sozinha depois de um tempo parada.
- A senha é embaralhada antes de travar qualquer linha, com um teto de quantas ao mesmo tempo.

### A conta
- Sempre participante, o que quer que venha no pedido.
- Login: a matrícula; sem matrícula, um gerado do nome (`maria.souza`). Mostrado grande no fim.
- Senha: os 6 caracteres de sempre, mas aqui a própria pessoa escolhe, então recusamos as fáceis de adivinhar (123456, a própria matrícula, o nome, a mesma tecla repetida). Login é matrícula: com senha 123456 qualquer um entraria no lugar dela.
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

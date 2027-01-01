/** What one line of a release is: something new, something that got better, or something fixed. */
export type ChangeKind = 'novo' | 'melhoria' | 'correcao';

export interface Release {
  /** MAJOR.MINOR.PATCH, as the login screen shows it. */
  version: string;
  /** The day it went to production, dd/mm/aaaa. */
  date: string;
  title: string;
  changes: { kind: ChangeKind; text: string }[];
}

/**
 * Every version that went to production, the newest first. A release gets its entry here in the same change that
 * makes it: a new functionality raises the middle number (the VERSION file), a fix raises the last one by itself.
 */
export const releases: Release[] = [
  {
    version: '1.84.0', date: '01/01/2027', title: 'Os números abrem quem está neles',
    changes: [
      { kind: 'novo', text: 'Clique em um número e um painel ao lado mostra quem ou o que está nele, com busca, ordem por coluna e 100 por página. Do número se chega à pessoa e, dela, a cada dia, vídeo, jogo e certificado. Voltar desfaz um passo de cada vez, e a página fica onde estava.' },
      { kind: 'novo', text: 'Na empresa: Visão geral, Colaboradores, Cadastros, Autocadastro, Curtidas e comentários, Ranking, Jogos, Sorteio, Certificados, vídeos e quem recebe um treinamento.' },
      { kind: 'novo', text: 'Na operação: Empresas, Pendentes, Gestor financeiro, Parceiros, Calendário, Conteúdos, perguntas frequentes do chat e Monitor de Desempenho. O gestor parceiro abre as empresas, as pessoas e quem concluiu.' },
      { kind: 'melhoria', text: 'Na Visão geral, clicar em "Pendentes" ou em uma etapa agora abre o painel, em vez de filtrar a tabela do fim da página.' },
      { kind: 'correcao', text: 'O sorteio só entre quem está sem unidade não põe mais na urna a empresa inteira.' },
      { kind: 'correcao', text: 'O aviso de vendas em atraso do Gestor financeiro conta também as de outros anos.' },
    ],
  },
  {
    version: '1.83.0', date: '31/12/2026', title: 'Modo observador: ver como o colaborador',
    changes: [
      { kind: 'novo', text: 'Dentro de uma empresa, a operação ganhou no menu "Ver como colaborador": os treinamentos, os dias, os vídeos, os jogos e os comentários aparecem como o colaborador vê. Dá para assistir, pular para a frente, jogar e curtir, e nada fica registrado na empresa.' },
      { kind: 'correcao', text: 'O próximo vídeo volta a começar sozinho também para quem tocou na caixinha da curtida enquanto ela sumia da tela.' },
      { kind: 'melhoria', text: 'No celular, o botão da faixa escura do topo, que leva de volta à plataforma ou ao painel, ficou mais fácil de tocar.' },
    ],
  },
  {
    version: '1.82.4', date: '30/12/2026', title: 'Vídeo toca em celular com a hora errada',
    changes: [
      { kind: 'correcao', text: 'Em celular com a data ou a hora adiantada, o vídeo parava ao tocar em play e dizia que a sessão tinha expirado. Agora toca normalmente.' },
      { kind: 'correcao', text: 'No celular, o botão grande de play não some mais antes de o vídeo começar.' },
      { kind: 'melhoria', text: 'No celular, o vídeo ocupa a tela de ponta a ponta, com o nome logo abaixo, botões menores e menos espaço vazio. O botão do chat não cobre mais o “Próximo” ao abrir o vídeo.' },
      { kind: 'correcao', text: 'No celular, o botão "Tentar novamente" aparece inteiro quando o vídeo não abre.' },
    ],
  },
  {
    version: '1.82.0', date: '30/12/2026', title: 'Tabelas que ordenam por qualquer coluna',
    changes: [
      { kind: 'novo', text: 'A lista de colaboradores, na operação e na empresa, abre por quem concluiu mais, e um clique no título de qualquer coluna (nome, login, unidade, papel, conclusão, status) põe a lista inteira naquela ordem, não só a página.' },
      { kind: 'melhoria', text: 'As outras tabelas seguem o mesmo padrão de título clicável: comentários por empresa, quadro por unidade da Visão geral, ranking por unidade e por setor, treinamentos do parceiro, vídeos que mais travam, superusuários e a tabela mês a mês do Financeiro.' },
      { kind: 'melhoria', text: 'Pedidos de orçamento, pessoas das empresas do parceiro, certificados por colaborador e ranking de pessoas também ordenam pelo título da coluna, na lista inteira.' },
    ],
  },
  {
    version: '1.81.4', date: '30/12/2026', title: 'Programação sem coluna vazia',
    changes: [
      { kind: 'melhoria', text: 'Na aba Programação do relatório em Excel, a coluna "Tema do dia" só aparece quando algum dia tem tema.' },
    ],
  },
  {
    version: '1.81.3', date: '30/12/2026', title: 'Calendário abre no mês',
    changes: [
      { kind: 'melhoria', text: 'O Calendário da operação volta a abrir no mês, com os dias em semanas. A linha do tempo das empresas continua a um clique, no botão ao lado de “Mês”.' },
    ],
  },
  {
    version: '1.81.2', date: '30/12/2026', title: 'Programação do relatório mais clara',
    changes: [
      { kind: 'melhoria', text: 'Na aba Programação do relatório em Excel, o período mostra do primeiro ao último dia do treinamento, e não mais a data limite.' },
      { kind: 'melhoria', text: 'Os vídeos aparecem só com o título, sem o código do acervo na frente, e os títulos longos cabem na coluna.' },
      { kind: 'correcao', text: 'A coluna "Tema do dia" mostra o assunto do dia; um dia que só tem o número no nome fica sem tema, em vez de repetir "Dia 1".' },
    ],
  },
  {
    version: '1.81.0', date: '30/12/2026', title: 'Calendário com o período de cada empresa',
    changes: [
      { kind: 'novo', text: 'O Calendário da operação abre numa linha do tempo do mês: uma linha por empresa, forte nos dias de treinamento e clara enquanto a empresa continua aberta, com a data final na ponta.' },
      { kind: 'novo', text: 'No mês, com até 5 empresas, cada uma aparece como uma linha sobre as semanas, com a cor dela na legenda. Com mais empresas, o mês continua mostrando a quantidade por dia.' },
      { kind: 'novo', text: 'Na linha do tempo, a busca deixa só as empresas do mês com aquele nome, e um clique numa linha mostra os treinamentos da empresa, um por linha.' },
      { kind: 'correcao', text: 'Ao escolher uma empresa pela busca, o mês não fica mais vazio por um instante.' },
      { kind: 'correcao', text: 'Os filtros de rascunho e de demonstração passam a valer também na busca e na lista do Calendário.' },
      { kind: 'correcao', text: 'No celular, com uma empresa escolhida, os botões do Calendário não saem mais da caixa.' },
    ],
  },
  {
    version: '1.80.0', date: '29/12/2026', title: 'Jogos novos, e alguns com a câmera',
    changes: [
      { kind: 'novo', text: 'Cinco jogos novos, feitos com o conteúdo do treinamento: Corta o risco, Separa certo, Complete a frase, Caça-palavras e Palavra secreta.' },
      { kind: 'novo', text: 'Quatro jogos também podem ser jogados com a câmera: inclinando a cabeça em "Seguro ou arriscado?", mostrando os dedos no Quiz e no Simulador de cenários e cortando o ar com a mão em "Corta o risco". Antes de pedir a câmera, o jogo mostra o gesto desenhado e explica como se joga. A imagem não sai do aparelho, e quem joga tocando na tela ganha os mesmos pontos.' },
      { kind: 'novo', text: 'No jogo da memória, um par pode juntar uma foto com o texto dela. Quem cria o jogo envia a foto de cada par.' },
      { kind: 'novo', text: 'No fim de um jogo, "Vale rever" mostra o que a pessoa errou, com a resposta certa.' },
      { kind: 'novo', text: 'Na biblioteca de jogos, o conteúdo de um jogo pode virar outro: os pares da memória viram um caça-palavras, por exemplo. As listas de pares e de frases podem ser coladas de uma planilha.' },
      { kind: 'melhoria', text: 'O quebra-cabeça tem peças que se encaixam, arrastadas até o lugar, e cada partida corta a imagem de um jeito.' },
      { kind: 'melhoria', text: 'No jogo da memória, cada carta mostra o desenho do assunto, e os pares achados ficam numerados.' },
      { kind: 'melhoria', text: 'Os jogos têm som, com um botão para desligar. O aparelho guarda a escolha.' },
      { kind: 'melhoria', text: 'Os jogos ficaram mais simples de jogar no celular: a tela não muda de tamanho entre uma pergunta e outra, o botão de avançar fica sempre embaixo, as letras são maiores e as instruções usam palavras do dia a dia.' },
      { kind: 'melhoria', text: 'Na tela de personalizar, o boneco passou a se chamar avatar.' },
    ],
  },
  {
    version: '1.79.0', date: '29/12/2026', title: 'Calendário mais limpo na operação',
    changes: [
      { kind: 'melhoria', text: 'No Calendário da operação, cada dia mostra quantas empresas estão em treinamento, com um verde mais forte nos dias mais cheios. A tela continua limpa com muitas empresas.' },
      { kind: 'novo', text: 'Ao lado do calendário aparece quem começa, quem termina e quem está no meio do treinamento no dia escolhido. Cada empresa aparece uma vez, mesmo com vários treinamentos.' },
      { kind: 'novo', text: 'Uma faixa com os 12 meses mostra os meses mais cheios do ano e leva direto a cada um.' },
      { kind: 'novo', text: 'A busca encontra uma empresa e deixa só ela no calendário: os dias de treinamento, até quando ele fica aberto e o último dia da empresa.' },
      { kind: 'melhoria', text: 'O calendário cabe inteiro na janela, também em notebook, e no celular o mês aparece na primeira tela. Ao trocar de dia ou de mês nada pisca: o que estava na tela fica até o novo chegar.' },
      { kind: 'novo', text: 'No painel do dia, duas setas levam ao dia anterior e ao seguinte que têm treinamento. A empresa escolhida aparece na própria busca, e a tecla Enter escolhe a primeira empresa encontrada.' },
    ],
  },
  {
    version: '1.78.0', date: '29/12/2026', title: 'A programação da SIPAT no relatório Excel',
    changes: [
      { kind: 'novo', text: 'O relatório Excel da Visão geral ganhou a aba "Programação": cada dia do treinamento com a sua data, o tema, os vídeos e os jogos na ordem, e quantas pessoas receberam, iniciaram e concluíram. Serve de evidência de que a SIPAT foi realizada.' },
    ],
  },
  {
    version: '1.75.2', date: '29/12/2026', title: 'Certificados no mesmo padrão',
    changes: [
      { kind: 'melhoria', text: 'Em "Meus certificados", todos os cartões seguem o mesmo padrão: título, dias, situação e botão ficam na mesma linha de um cartão para o outro.' },
    ],
  },
  {
    version: '1.75.1', date: '29/12/2026', title: 'A logo da empresa no lugar, também no celular estreito',
    changes: [
      { kind: 'correcao', text: 'No celular de tela estreita, a logo da empresa não encosta mais na borda no ranking dos jogos e na tela de montar o avatar.' },
    ],
  },
  {
    version: '1.75.0', date: '29/12/2026', title: 'Personagens novos, com a marca da empresa',
    changes: [
      { kind: 'novo', text: 'Cada pessoa tem um avatar em 3D. São 12 prontos para escolher com um toque, e depois dá para mudar pele, cabelo, rosto, barba, óculos e roupa, com a foto de cada opção.' },
      { kind: 'novo', text: '"Sortear um avatar" escolhe um na hora, e "Desfazer" volta o que mudou.' },
      { kind: 'melhoria', text: 'A tela de montar o avatar ficou simples: fotos grandes, poucas palavras e um botão para salvar, no celular e no computador. As escolhas funcionam também pelo teclado, com as setas.' },
      { kind: 'melhoria', text: 'O uniforme vem nas cores da empresa, com a logo no capacete, no peito, nas costas e no crachá.' },
      { kind: 'melhoria', text: 'Pele, cabelo e roupa ficaram mais naturais. Em um aparelho mais simples, o avatar usa uma versão leve.' },
      { kind: 'melhoria', text: 'O pódio do ranking dos jogos e o Meu perfil mostram os avatares novos, mais nítidos.' },
      { kind: 'melhoria', text: 'Quem já tinha escolhido um avatar fica com o novo mais parecido e pode mudar quando quiser.' },
      { kind: 'melhoria', text: 'O site mostra os personagens novos no ranking, no sorteio e em uma parte só deles.' },
    ],
  },
  {
    version: '1.74.0', date: '29/12/2026', title: 'Calendário de treinamentos na operação',
    changes: [
      { kind: 'novo', text: 'A operação ganhou a tela Calendário: os dias de treinamento de cada empresa aparecem pintados mês a mês, cada empresa com a sua cor. Dá para ver um mês, três, seis ou o ano inteiro.' },
      { kind: 'novo', text: 'Um anel na cor da empresa marca o último dia em que ela fica aberta. Ao escolher uma empresa, o calendário pinta os dias até esse prazo.' },
      { kind: 'novo', text: 'Clicar num dia mostra os treinamentos daquele dia e as empresas que ainda estão abertas, com o caminho para a empresa e para o treinamento. O mesmo calendário também pode ser lido em lista.' },
    ],
  },
  {
    version: '1.73.0', date: '29/12/2026', title: 'Natal e Ano Novo no site e na operação',
    changes: [
      { kind: 'novo', text: 'No Natal, a marca do site e da operação ganha um gorrinho e algumas luzes. No Ano Novo, um pequeno placar mostra o ano virando. O tema entra e sai sozinho, e o portal das empresas não muda.' },
    ],
  },
  {
    version: '1.72.1', date: '25/12/2026', title: 'Cópia de segurança conferida todo dia',
    changes: [
      { kind: 'correcao', text: 'A cópia de segurança diária dos dados passa a ser conferida no destino e deixa de aparecer como falha quando deu certo.' },
    ],
  },
  {
    version: '1.72.0', date: '25/12/2026', title: 'O progresso não se perde quando a internet cai',
    changes: [
      { kind: 'novo', text: 'Se a internet cair no meio do vídeo, o trecho já assistido fica guardado no aparelho e é enviado quando a conexão voltar. "Tentar de novo" continua de onde a pessoa parou.' },
      { kind: 'novo', text: 'Quando a rede da empresa bloqueia o YouTube ou o Vimeo, a tela avisa que o progresso não está sendo registrado.' },
      { kind: 'novo', text: 'Quando a sessão expira, a tela diz isso e leva de volta à entrada.' },
      { kind: 'novo', text: 'A equipe do parceiro que cuida da empresa lê o chat e os comentários, sem moderar e sem ver o que foi removido. O aviso do chat e a página de privacidade agora dizem isso, e cada pessoa confirma o aviso de novo.' },
      { kind: 'melhoria', text: 'A dublagem em espanhol tem um segundo caminho quando a rede bloqueia o primeiro. Se nenhum funcionar, o vídeo segue com o som original e avisa.' },
      { kind: 'melhoria', text: 'A lista do RH aceita até 20.000 linhas, e o sorteio, até 100 unidades.' },
      { kind: 'melhoria', text: 'O arquivo "Meus dados" traz também o avatar, as respostas dos jogos, os sorteios e as medições de vídeo.' },
      { kind: 'melhoria', text: 'Uma fábrica inteira pode abrir o link do treinamento no mesmo minuto, e importar uma planilha grande não atrasa mais a entrada das outras pessoas.' },
      { kind: 'correcao', text: 'O treinamento começa e termina à meia-noite de Brasília. Antes ele podia encerrar três horas mais cedo.' },
      { kind: 'correcao', text: 'No editor de treinamento, o que se muda enquanto o "Salvar" anterior está indo não se perde mais.' },
      { kind: 'correcao', text: 'Mudar a ordem das perguntas ou das opções de um jogo não troca mais as respostas já dadas nem a resposta certa.' },
      { kind: 'correcao', text: 'Quem está na lista do RH entra com o nome, a unidade e o setor da lista.' },
      { kind: 'correcao', text: 'Um administrador não muda mais o e-mail de outro administrador.' },
      { kind: 'correcao', text: 'No chat, uma frase bloqueada com mais de uma palavra passa a ser bloqueada de verdade.' },
      { kind: 'correcao', text: 'Treinamento terminado não recebe mais comentário nem curtida.' },
      { kind: 'correcao', text: 'Logo e capa grandes podem ser enviadas juntas.' },
      { kind: 'correcao', text: 'Nas planilhas baixadas, um texto que começa com "=", "+", "-" ou "@" sai como texto, e não como fórmula. Os certificados baixados juntos abrem no Windows com qualquer nome.' },
      { kind: 'correcao', text: 'Quando a tela de sorteios, a do parceiro ou a de funcionalidades falha, dá para tentar de novo sem sair dela.' },
      { kind: 'correcao', text: 'No site, o celular colado com +55 é entendido certo, e o endereço com "www" abre.' },
      { kind: 'correcao', text: 'A empresa comprada no site e liberada depois de um bloqueio recebe os 30 dias dela, a partir da liberação.' },
    ],
  },
  {
    version: '1.71.1', date: '24/12/2026', title: 'As telas abrem mais rápido',
    changes: [
      { kind: 'melhoria', text: 'A primeira visita abre mais rápido, principalmente no celular: a tela de entrada e a lista de treinamentos baixam só o que aquela pessoa vai usar.' },
      { kind: 'melhoria', text: 'A tela não pula mais enquanto termina de carregar: os textos, a posição no ranking e os sorteios já aparecem no lugar.' },
      { kind: 'melhoria', text: 'Quando muita gente entra ao mesmo tempo, quem já está dentro continua navegando sem esperar.' },
      { kind: 'melhoria', text: 'Os números de empresas com muita gente chegam mais rápido e gastam menos internet na Visão geral, em Colaboradores e nos relatórios.' },
      { kind: 'correcao', text: 'Baixar a planilha simples (CSV) de uma empresa grande não trava mais a página.' },
    ],
  },
  {
    version: '1.71.0', date: '24/12/2026', title: 'Espanhol em todas as telas e uma voz para cada pessoa',
    changes: [
      { kind: 'novo', text: 'O portal inteiro em espanhol: as telas de quem faz o treinamento, da empresa, do parceiro e da operação, e também os avisos do sistema, que antes apareciam em português no meio da tela.' },
      { kind: 'novo', text: 'Na dublagem em espanhol, cada pessoa do vídeo ganha a sua voz. Se uma sair trocada, a operação corrige só a dela, no menu do vídeo.' },
      { kind: 'novo', text: 'Um jogo pode abrir o dia: em qualquer dia do treinamento, ele pode ficar antes do primeiro vídeo.' },
      { kind: 'novo', text: 'Quando uma tela falha, aparece um aviso com o botão "Tentar de novo", no lugar da página em branco.' },
      { kind: 'novo', text: 'Na operação, o espaço de vídeos de cada empresa se muda na tela, em Funcionalidades, e a equipe técnica ganhou uma página com tudo o que o sistema oferece a outros programas.' },
      { kind: 'melhoria', text: 'Empresas pendentes, Orçamentos e Vendas vêm em páginas de 100. A busca de Pendentes e de Orçamentos olha a lista inteira, e Vendas pode ser ordenada por data, empresa, pessoas e valor.' },
      { kind: 'melhoria', text: 'Empresas com mais de 100 treinamentos veem todos na lista. Antes só apareciam os 100 primeiros.' },
      { kind: 'melhoria', text: 'Quem é administrador ou coordenador vê as telas do treinamento iguais às de quem só participa.' },
      { kind: 'melhoria', text: 'Nas buscas da gestão, escrever sem acento encontra o nome com acento, e as datas saem sempre no horário de Brasília, também nas planilhas.' },
      { kind: 'melhoria', text: 'O aviso de pedido de suporte no Chat da operação aparece em até 30 segundos. Antes podia levar um minuto.' },
      { kind: 'correcao', text: 'O que a pessoa já assistiu não se perde mais quando o vídeo falha no meio, ou quando ela troca de dia pelo botão Voltar do celular.' },
      { kind: 'correcao', text: 'Num vídeo do YouTube ou do Vimeo, arrastar a barra até o fim não conclui mais o vídeo: ele volta para onde a pessoa parou.' },
      { kind: 'correcao', text: 'Quando o som dublado não chega, o vídeo volta para o som original. Antes ele seguia mudo.' },
      { kind: 'correcao', text: 'Se os dias de um treinamento novo não puderem ser salvos, a próxima tentativa continua o mesmo rascunho. Antes cada tentativa criava outro.' },
      { kind: 'correcao', text: 'Duas pessoas mexendo no mesmo treinamento ao mesmo tempo não desfazem mais o trabalho uma da outra: cada mudança espera a sua vez.' },
      { kind: 'correcao', text: 'Publicar um treinamento entrega todos os dias junto. Se um dia não puder ser entregue, nada fica pela metade.' },
      { kind: 'correcao', text: 'Quem está com o dia aberto quando a empresa troca um vídeo não perde mais o que já assistiu nos outros.' },
      { kind: 'correcao', text: 'Quem é cadastrado pela operação, reativado ou liberado no autocadastro recebe na hora os treinamentos que estão no ar.' },
      { kind: 'correcao', text: 'Um sorteio programado que era interrompido no meio ficava "em andamento" para sempre. Agora ele é tentado de novo.' },
      { kind: 'correcao', text: 'Copiar um treinamento num plano sem jogos não perde mais nenhum jogo: eles ficam guardados e voltam se a empresa subir de plano.' },
      { kind: 'correcao', text: 'A capa nova da empresa aparece na hora, mesmo quando o arquivo tem o tamanho do antigo.' },
      { kind: 'correcao', text: 'O cartaz do autocadastro sai com a mesma logo e a mesma cor que o portal da empresa mostra no plano dela.' },
      { kind: 'correcao', text: 'O e-mail "Parceria aprovada" passa a sair, e uma parceria recusada libera o endereço que tinha escolhido.' },
      { kind: 'correcao', text: 'No site, o número de pessoas escrito com ponto, como 1.500, é entendido certo, e o pedido de orçamento chega à equipe mesmo quando o e-mail não sai.' },
      { kind: 'correcao', text: 'No sorteio, "Não está presente" só vale para o nome que está na tela, e quem mudou de unidade continua vendo o prêmio que ganhou.' },
      { kind: 'correcao', text: 'No ranking dos jogos, "Já jogaram" conta também quem errou tudo. O número pode subir um pouco.' },
      { kind: 'correcao', text: 'Um vídeo da empresa recusado por falta de espaço mostra o motivo. Antes ficava em "Enviando".' },
      { kind: 'correcao', text: 'Créditos como "Legendado por…" não aparecem mais nas legendas dos vídeos.' },
    ],
  },
  {
    version: '1.70.1', date: '22/12/2026', title: 'Vídeo na internet fraca: ajustes',
    changes: [
      { kind: 'correcao', text: 'Quando a internet cai bem na hora em que o vídeo muda de qualidade, o trecho já assistido não se perde: ele é salvo assim que a conexão volta.' },
      { kind: 'melhoria', text: 'A versão leve dos vídeos do acervo é feita só de madrugada, um vídeo por vez, e um vídeo novo enviado pela operação passa na frente.' },
    ],
  },
  {
    version: '1.70.0', date: '22/12/2026', title: 'Vídeo que não trava na internet fraca',
    changes: [
      { kind: 'novo', text: 'Todo vídeo volta a ter uma versão leve, em 480p, para a internet fraca. Os vídeos novos já saem com ela, e os que estão no acervo ganham a deles sozinhos, de madrugada.' },
      { kind: 'melhoria', text: 'Quando o vídeo para por alguns segundos, o player passa sozinho para uma versão mais leve, do mesmo ponto, e os próximos vídeos já começam nela por um tempo. Quem escolhe a qualidade no menu continua com a que escolheu.' },
      { kind: 'melhoria', text: 'No celular, a qualidade "Automática" começa em 720p e gasta cerca de metade dos dados. Quem quer 1080p escolhe no menu do vídeo.' },
      { kind: 'melhoria', text: 'As letras das telas agora vêm da própria plataforma: em redes de empresa que bloqueiam outros endereços, a página não fica mais em branco esperando.' },
    ],
  },
  {
    version: '1.69.0', date: '22/12/2026', title: 'As conquistas do participante ganham destaque',
    changes: [
      { kind: 'novo', text: 'Quando a pessoa conclui o dia, o aviso aparece em destaque, no verde da marca, com a engrenagem da SIPAT Online e uma linha amarela. Quem volta a um dia já concluído vê o aviso de sempre.' },
      { kind: 'novo', text: 'O certificado novo chega em destaque na tela "Meus certificados", também quando é emitido sozinho, e o treinamento concluído ganhou o atalho "Ver meu certificado".' },
      { kind: 'novo', text: 'O selo do ranking dos jogos avisa quando a pessoa subiu de posição desde a última visita.' },
      { kind: 'melhoria', text: 'Ao terminar um vídeo, uma linha amarela marca o "Concluído" na hora.' },
      { kind: 'correcao', text: 'Com um treinamento só, a caixa dele em "Meus treinamentos" não ocupa mais a tela inteira de ponta a ponta.' },
    ],
  },
  {
    version: '1.68.1', date: '22/12/2026', title: 'Entrada da marca no login da operação',
    changes: [
      { kind: 'melhoria', text: 'Na tela de entrada da equipe da SIPAT Online, a marca ganhou uma entrada curta: a engrenagem abre, uma linha amarela se estende sob o nome e o texto sobe. O formulário já está pronto para uso desde o primeiro instante, e a tela de entrada das empresas não mudou.' },
    ],
  },
  {
    version: '1.68.0', date: '21/12/2026', title: 'Mais rápido e mais seguro por dentro',
    changes: [
      { kind: 'melhoria', text: 'A tela inicial do participante, o chat, os sorteios, o catálogo de vídeos, a importação da planilha e os relatórios de participação abrem mais rápido: o sistema faz bem menos consultas ao banco em cada tela.' },
      { kind: 'melhoria', text: 'O "Baixar todos" dos certificados prepara o arquivo em partes, sem pesar o sistema em empresas grandes, e a lista de certificados mostra 100 por página.' },
      { kind: 'correcao', text: 'Quando a mesma pessoa salva o progresso do vídeo em duas abas ao mesmo tempo, nenhum trecho assistido se perde e um vídeo concluído não volta a ficar pendente.' },
      { kind: 'correcao', text: 'Duas pessoas mudando a configuração da empresa ou o mesmo treinamento ao mesmo tempo não desfazem mais a mudança uma da outra.' },
      { kind: 'correcao', text: 'Criar uma empresa, usar um treinamento pronto e importar a planilha agora acontecem por inteiro ou não acontecem: uma falha no meio não deixa nada pela metade.' },
      { kind: 'correcao', text: 'Nos jogos de pergunta, os pontos agora são conferidos com as respostas certas, então o ranking mostra só pontuação de verdade.' },
      { kind: 'correcao', text: 'O vídeo que a empresa envia fica só com ela, e o envio só pode ser concluído pela empresa que o começou e dentro do espaço do plano.' },
      { kind: 'correcao', text: 'Um sorteio agendado que dá erro não atrasa nem impede os outros.' },
      { kind: 'correcao', text: 'Quando a equipe da SIPAT Online abre a tela de curtidas dentro de uma empresa, as capas dos vídeos voltaram a aparecer.' },
    ],
  },
  {
    version: '1.67.1', date: '21/12/2026', title: 'Capas dos vídeos nas curtidas',
    changes: [
      { kind: 'correcao', text: 'Quando a equipe da SIPAT Online abre a tela de curtidas dentro de uma empresa, as capas dos vídeos voltaram a aparecer.' },
    ],
  },
  {
    version: '1.67.0', date: '20/12/2026', title: 'Tela de entrada integrada à capa da empresa',
    changes: [
      { kind: 'melhoria', text: 'A tela de entrada ficou mais simples: a logo, "Entre no seu treinamento", login, senha e o botão Entrar. "Esqueci minha senha" fica ao lado do campo da senha, e tudo cabe na tela sem rolar, também em notebook.' },
      { kind: 'melhoria', text: 'A capa da empresa agora faz parte da tela inteira: o fundo assume a cor da própria capa e o formulário fica numa folha branca sobre ela. No celular a capa ocupa a largura toda, sem perder texto nem desenho.' },
      { kind: 'correcao', text: 'A faixa de outra cor que aparecia em volta da capa na tela de entrada não aparece mais.' },
    ],
  },
  {
    version: '1.66.1', date: '20/12/2026', title: 'Portal do parceiro: endereço da empresa, ranking e telas',
    changes: [
      { kind: 'correcao', text: 'Quando o gestor do parceiro está dentro de uma empresa, o QR Code, o cartaz, os links de cadastro e de treinamento e o arquivo de acessos levam ao endereço da empresa, e não ao do parceiro. Quem baixou ou imprimiu antes precisa gerar de novo.' },
      { kind: 'correcao', text: 'O gestor do parceiro abre o ranking dos jogos das empresas dele e vê a logo e a capa de cada uma.' },
      { kind: 'correcao', text: 'A faixa "Parceiro · Administrando" não cobre mais os botões do editor do treinamento nem o menu do celular.' },
      { kind: 'melhoria', text: 'Ajustes de tamanho no portal do parceiro: medalha do plano, colunas dos cartões, botão Abrir e filtro no celular, e a barra de rolagem que aparecia em tela vazia.' },
    ],
  },
  {
    version: '1.66.0', date: '20/12/2026', title: 'Libras: boneco no ritmo, todas as frases sinalizadas',
    changes: [
      { kind: 'novo', text: 'Com a Libras ligada, o vídeo espera o boneco terminar cada frase: todas as frases são sinalizadas, e o primeiro sinal de cada uma sai junto com a primeira palavra. O vídeo demora mais para terminar; quem preferir o vídeo sem paradas desliga a espera no botão da ampulheta, na caixa do boneco.' },
      { kind: 'melhoria', text: 'O boneco da Libras sinaliza em uma velocidade só, do começo ao fim do vídeo. Antes ele acelerava no meio da fala para alcançar o áudio e juntava várias frases de uma vez.' },
      { kind: 'correcao', text: 'No vídeo, a legenda, o boneco da Libras e os botões do player não ficam mais um por cima do outro, no computador e no celular.' },
      { kind: 'correcao', text: 'O quadrado branco que piscava sobre o vídeo quando o boneco da Libras entrava não aparece mais.' },
      { kind: 'correcao', text: 'Em aparelho que não consegue desenhar o boneco, a caixa da Libras avisa isso no lugar do alerta do navegador sobre a tela inteira.' },
    ],
  },
  {
    version: '1.65.1', date: '19/12/2026', title: 'Pedido de senha chega ao gestor do parceiro',
    changes: [
      { kind: 'correcao', text: 'Quem esquece a senha e não tem e-mail pede ajuda pela tela de login. Nas empresas de um parceiro, o gestor agora vê esses pedidos no chat da empresa, em "Pedidos de ajuda", dá a senha nova em Colaboradores e encerra o pedido. O suporte da SIPAT Online continua só para o administrador da empresa.' },
    ],
  },
  {
    version: '1.65.0', date: '19/12/2026', title: 'Sorteios: vários por treinamento, tela ao vivo para todos',
    changes: [
      { kind: 'novo', text: 'Em Sorteios, cada treinamento tem um botão só: "Novo sorteio". Em três passos (prêmios, quem participa e quando) você cria quantos sorteios quiser no mesmo treinamento.' },
      { kind: 'novo', text: 'O sorteio pode ser criado sem dia e guardado. Em Conteúdos, ao lado de Vídeos e Jogos, a aba Sorteios mostra os sorteios criados: arraste cada um para o dia do treinamento.' },
      { kind: 'novo', text: 'A tela do sorteio agora é para todos: o participante entra pelo selo do sorteio ou pelo QR Code do telão e vê o cronômetro. A hora vem do servidor, então todas as telas contam o mesmo segundo e mostram os ganhadores no mesmo instante.' },
      { kind: 'melhoria', text: 'O sorteio programado sai no segundo da hora marcada, e a lista de Sorteios mostra o dia de cada um, o que falta e os botões Telão, Editar e Ver ganhadores.' },
      { kind: 'melhoria', text: 'Todo vídeo com legenda em português ganha Libras sozinho, sem precisar pedir vídeo por vídeo. Os vídeos já legendados entram na fila, e o painel de legendas mostra quantos já têm Libras.' },
      { kind: 'correcao', text: 'Em Conteúdos, "Novo sorteio" e o cartão do sorteio abrem mesmo quando o treinamento ainda não tem dias, e o sorteio sem dia não aparece mais repetido nos dias que ainda não foram salvos.' },
    ],
  },
  {
    version: '1.64.0', date: '19/12/2026', title: 'Seja parceiro revendedor pelo site',
    changes: [
      { kind: 'novo', text: 'Quando a SIPAT da empresa termina, cada pessoa continua entrando com o mesmo login e senha para ver e baixar os próprios certificados. Os treinamentos e o resto do portal seguem fechados para ela.' },
      { kind: 'novo', text: 'No site, quem organiza SIPATs para outras empresas pede para ser parceiro revendedor: pela seção "Parceiros revendedores" ou pelo botão dentro do orçamento. Não custa nada: o portal do parceiro é criado na hora e abre quando a SIPAT Online aprova o pedido.' },
      { kind: 'novo', text: 'Esqueci minha senha: na tela de login de cada empresa, a pessoa escreve o login e recebe por e-mail um link para criar uma senha nova. O link vale por 30 minutos e só funciona uma vez. Quem não tem e-mail no cadastro vira um pedido na Ajuda do administrador, que dá a senha nova em Colaboradores.' },
      { kind: 'novo', text: 'Na SIPAT Online, o menu Parceiros mostra os pedidos de parceria esperando aprovação, com quem pediu e o contato, e os botões Aprovar e Recusar. A operação recebe um e-mail a cada pedido, e o parceiro aprovado é avisado por e-mail.' },
      { kind: 'novo', text: 'O parceiro tem a tabela de revenda no painel: para cada tamanho de empresa, quanto ele paga em cada plano, quanto custa no site e quanto fica com ele. As empresas do parceiro pagam por essa tabela ao renovar ou subir de plano.' },
      { kind: 'novo', text: 'Nova empresa: no painel, o parceiro contrata a SIPAT de cada cliente pelo botão "Nova empresa", que abre o pagamento do site com a tabela de revenda. Paga, a empresa já aparece no painel dele.' },
      { kind: 'melhoria', text: 'Colaboradores do parceiro mostra uma empresa de cada vez: primeiro as empresas, com quantas pessoas cada uma tem, e depois as pessoas da empresa escolhida.' },
      { kind: 'melhoria', text: 'Em Parceiros, "Ligar empresa" passou a se chamar "Vincular empresa".' },
      { kind: 'novo', text: 'Empresa de demonstração: o parceiro abre uma empresa dele, sem custo, no plano Diamante e com 20 pessoas, para mostrar a plataforma antes de vender.' },
      { kind: 'melhoria', text: 'O painel do parceiro ganhou um topo novo, com a logo, o nome de quem entrou e o selo "Parceiro SIPAT Online", e os cartões das empresas ficaram mais leves.' },
      { kind: 'novo', text: 'O site apresenta o sorteio de prêmios: sorteios programados nos dias do treinamento, com o telão, a contagem regressiva e o ganhador.' },
      { kind: 'melhoria', text: 'Na SIPAT Online, a página Ciclo de vida de cada empresa ocupa a tela inteira: o caminho da empresa ficou maior e mais fácil de ler, com as renovações e o histórico do prazo ao lado.' },
    ],
  },
  {
    version: '1.63.0', date: '18/12/2026', title: 'Parceiros: revendedores com painel próprio',
    changes: [
      { kind: 'novo', text: 'Parceiros (revendedores) da SIPAT Online: cada parceiro tem endereço e marca próprios e um painel com as empresas que cuida, uma por linha, com a logo, o plano, quantas pessoas de quantas, o treinamento e em que pé ele está.' },
      { kind: 'novo', text: 'O gestor do parceiro entra em cada empresa dele para montar os treinamentos, cuidar das pessoas e da marca. Comentários, curtidas e chat ficam só para leitura, e o Ajuda e suporte e o Monitor de Desempenho não aparecem para ele. As empresas continuam como são, com a marca e o login delas.' },
      { kind: 'novo', text: 'Na SIPAT Online, o menu Parceiros cria parceiros, adiciona gestores, liga e desliga empresas e mostra o painel de cada parceiro como os gestores dele veem. A lista de empresas mostra de qual parceiro cada uma é.' },
      { kind: 'novo', text: 'O portal do parceiro tem barra lateral: Empresas, Conteúdos, Colaboradores, Curtidas e comentários, Chat e Identidade visual. Cada tela junta todas as empresas dele, com filtro por empresa, e é a mesma tela que a SIPAT Online usa. Numa empresa com o prazo de uso vencido, o gestor só lê, como o administrador.' },
      { kind: 'novo', text: 'O parceiro sobe as empresas dele para o Diamante: cada empresa fora do Diamante tem o botão Diamante no painel, e dentro dela o "Quero o Diamante" abre o pagamento do site para essa empresa, com o plano já escolhido. Pago, a empresa vira Diamante e a venda aparece em Pendentes, como toda venda do site.' },
    ],
  },
  {
    version: '1.62.1', date: '18/12/2026', title: 'Tela de Sorteios mais clara',
    changes: [
      { kind: 'melhoria', text: 'Em Sorteios, cada sorteio tem a sua linha, com os seus botões: Ver ganhadores, Telão ou Continuar. Com vários sorteios no mesmo treinamento, fica claro qual é qual.' },
      { kind: 'melhoria', text: '"Programar sorteio" fica sempre à mão em cada treinamento, e o sorteio programado mostra quanto falta ("em 6 min"). Quando chega a hora, a lista se atualiza sozinha.' },
      { kind: 'correcao', text: 'O dia e a hora dos sorteios aparecem sempre no horário de Brasília, também para o participante, e o período do treinamento é o mesmo de Conteúdos.' },
    ],
  },
  {
    version: '1.62.0', date: '18/12/2026', title: 'Prazo de uso da empresa e "Fazer outra SIPAT"',
    changes: [
      { kind: 'novo', text: 'A empresa pode ter um prazo de uso, a data "Aberta até". Até esse dia, tudo funciona como sempre. Quando a empresa tem prazo de uso, o administrador vê um aviso com a data nos últimos 7 dias. Empresa sem prazo de uso continua como sempre.' },
      { kind: 'novo', text: 'Quando a empresa tem prazo de uso, depois dele só os administradores entram, e só para ler e baixar: relatórios, números e certificados continuam guardados na plataforma. Os colaboradores e coordenadores não entram mais.' },
      { kind: 'novo', text: 'Quando a empresa tem prazo de uso, o treinamento fica congelado à meia-noite depois do último dia: ninguém da empresa muda nome, datas, dias ou vídeos, e o participante não assiste mais nem soma progresso. Assim, o resultado de uma SIPAT antiga não muda. Para usar de novo, é só duplicar.' },
      { kind: 'novo', text: 'Quando a empresa tem prazo de uso, "Fazer outra SIPAT" leva o administrador à compra de mais uma SIPAT para a mesma empresa. Com o pagamento confirmado, a empresa abre de novo, com as mesmas pessoas, o mesmo endereço e todo o histórico.' },
      { kind: 'novo', text: 'Na SIPAT Online, cada empresa ganhou a tela Ciclo de vida, que mostra em que ponto ela está, e a lista de empresas ganhou a coluna "Aberta até". O botão "Prazo de uso" muda a data, e "Juntar à empresa" leva um pedido do site para uma empresa que já existe.' },
    ],
  },
  {
    version: '1.61.0', date: '18/12/2026', title: 'Sorteios programados nos dias e sorteio no telão',
    changes: [
      { kind: 'novo', text: 'Os sorteios agora são programados nos dias do treinamento, em Conteúdos: cada dia tem "+ Sorteio", com nome, dia, hora, quem participa, chances, unidades e prêmios com foto. Um treinamento pode ter vários sorteios.' },
      { kind: 'novo', text: 'Na hora marcada, a plataforma sorteia sozinha e publica os ganhadores para todos. "Quem concluiu" conta os dias até o dia do sorteio.' },
      { kind: 'novo', text: 'Sorteio no telão: contagem regressiva até a hora, e depois as fotos das pessoas da urna passam até parar em quem ganhou, com a foto, o nome, a unidade, o prêmio e confete. Aberto antes da hora, ele roda sozinho, prêmio por prêmio.' },
      { kind: 'melhoria', text: 'O participante vê o nome, o dia e a hora de cada sorteio, e a foto de quem ganhou no resultado.' },
    ],
  },
  {
    version: '1.60.1', date: '18/12/2026', title: 'Ranking visto pela SIPAT Online e escolhas do sorteio mais claras',
    changes: [
      { kind: 'melhoria', text: 'A SIPAT Online, ao entrar como administrador de uma empresa, vê o Ranking dos jogos como as pessoas da empresa veem: pódio, lista, setores e unidades. Os números de cada jogo continuam a um clique, na página da empresa.' },
      { kind: 'melhoria', text: 'Ao preparar o sorteio, as escolhas de como separar, quem participa e as chances ganharam ícones, um marcador de escolha e a cor da empresa na opção marcada.' },
    ],
  },
  {
    version: '1.60.0', date: '18/12/2026', title: 'Sorteio de encerramento, Funcionalidades por empresa e Libras mais rápida',
    changes: [
      { kind: 'novo', text: 'Sorteio de encerramento: no fim de cada treinamento, o administrador (ou o coordenador, nas suas unidades) sorteia prêmios entre quem participou, na empresa inteira ou separado por unidade. Ele escolhe quem entra (quem concluiu, quem fez metade ou todos), se cada dia concluído vale uma chance a mais e quais são os prêmios, cada um com nome e foto. Quem ganha não concorre de novo, e quem não está presente dá a vez a outro sorteado.' },
      { kind: 'novo', text: 'O participante vê o sorteio ao lado do ranking, com as suas chances, e a etiqueta "Vale sorteio" no treinamento. Quando o resultado é publicado, ele abre sozinho uma vez: quem ganhou vê o prêmio, e todos veem os ganhadores da sua urna. Antes do sorteio, ele já vê os prêmios com as fotos.' },
      { kind: 'novo', text: 'Cada sorteio tem a sua ata, para imprimir ou salvar em PDF: quem começou e quando, a urna inteira como ficou guardada, cada rodada na ordem (com o bilhete sorteado e quem apertou o botão) e o código da urna, que muda se alguém for posto ou tirado depois do começo. O participante vê o mesmo código no resultado.' },
      { kind: 'novo', text: 'Na SIPAT Online, cada empresa ganhou a tela Funcionalidades: plano, limite de pessoas e tudo o que se liga ou desliga (sorteio, ranking, comentários, chat, pedidos de ajuda, personagem 3D, cadastro na tela de login e demonstração), num lugar só. O sorteio começa desligado e é ligado ali.' },
      { kind: 'correcao', text: 'Os sinais de Libras ficam guardados no navegador depois da primeira vez. Antes, o boneco pedia cada sinal de novo ao governo, mais de um segundo por sinal, e ficava para trás do vídeo.' },
      { kind: 'melhoria', text: 'O boneco sinaliza cada frase na velocidade que cabe no tempo dela, aprende o ritmo do próprio aparelho e acompanha a velocidade do vídeo. Ele não corta mais frases nem fica muito atrás da fala.' },
      { kind: 'melhoria', text: 'O boneco de Libras aparece sem o quadro branco, direto sobre o vídeo, embaixo e à direita. A legenda abre espaço para ele, e o botão do quadro leva o boneco para a esquerda.' },
    ],
  },
  {
    version: '1.59.6', date: '18/12/2026', title: 'Nova tabela de preços no site',
    changes: [
      { kind: 'melhoria', text: 'O site passa a mostrar e cobrar a nova tabela de preços para o cliente final, em todos os planos e faixas de pessoas, de 50 a 2.000. Pedidos, orçamentos em PDF e o Gestor financeiro usam os mesmos valores.' },
    ],
  },
  {
    version: '1.59.5', date: '17/12/2026', title: 'Libras sem atraso e sem frases cortadas',
    changes: [
      { kind: 'correcao', text: 'O boneco de Libras deixou de esperar cada sinal chegar do governo no meio da frase: o player já baixa os sinais dos próximos 45 segundos enquanto o vídeo toca, e o boneco os encontra prontos no navegador.' },
      { kind: 'correcao', text: 'Uma frase nova não corta mais a que o boneco ainda está sinalizando: ela espera a anterior terminar, e o boneco acelera para alcançar o vídeo.' },
    ],
  },
  {
    version: '1.59.1', date: '16/12/2026', title: 'Libras traduzida de novo e Ritmo de conclusão por pessoa',
    changes: [
      { kind: 'correcao', text: 'A Libras dos vídeos voltou a ser traduzida frase por frase pelo tradutor do VLibras. Desde que ele passou a recusar nossos pedidos, toda Libras ficava "palavra por palavra". Para os vídeos que estão assim, use "Gerar Libras de novo" no menu do vídeo.' },
      { kind: 'melhoria', text: 'Na Visão geral e no relatório em Excel, o Ritmo de conclusão passa a contar pessoas: o número grande é quem já concluiu algum dia, e cada coluna é quem concluiu um dia naquela data. Antes ele somava os dias, e quem fez os 5 dias contava 5 vezes.' },
    ],
  },
  {
    version: '1.59.0', date: '14/12/2026', title: 'Pagamento pelo Asaas e listas mais fáceis de ler',
    changes: [
      { kind: 'novo', text: 'O site passa a cobrar pelo Asaas, com Pix, cartão à vista e boleto na mesma conta. Em Gestor financeiro, Recebimento, basta colar uma chave: a tela mostra o que está certo, avisa o que falta no Asaas e deixa ligar ou desligar cada forma de pagamento.' },
      { kind: 'melhoria', text: 'O cartão é digitado na página do Asaas. A página do pedido espera e continua sozinha quando o pagamento é aprovado.' },
      { kind: 'novo', text: 'Em Empresas, o menu de cada empresa liga e desliga o cadastro na tela de login. Desligado, o botão some da tela e só se cadastra quem tiver um link. Quem já esperava continua na fila. Quem muda isso agora é só a SIPAT Online: o administrador da empresa vê como está e continua liberando as pessoas.' },
      { kind: 'novo', text: 'O orçamento pedido por e-mail chega em PDF, anexado à mensagem, e não baixa mais sozinho. O botão de baixar continua lá.' },
      { kind: 'melhoria', text: 'As listas mostram 100 pessoas por página, e você escolhe o tamanho na paginação.' },
      { kind: 'melhoria', text: 'Na lista de colaboradores, quem já concluiu vem primeiro e os outros seguem do maior para o menor progresso. Clique no título de qualquer coluna para ordenar por ela.' },
    ],
  },
  {
    version: '1.58.1', date: '14/12/2026', title: 'Montagem do treinamento do tamanho da tela',
    changes: [
      { kind: 'melhoria', text: 'A tela de montar o treinamento preenche exatamente a altura da janela, do notebook ao monitor grande: a lista de vídeos de cada dia fica com todo o espaço que sobra, e um dia comprido rola dentro da própria caixa.' },
      { kind: 'melhoria', text: 'A faixa de vídeos ficou mais fina, e a dica de arrastar foi para a linha dos filtros.' },
      { kind: 'melhoria', text: 'Um treinamento com poucos dias mostra os lugares vazios até o dia 5, em vez de um dia esticado.' },
    ],
  },
  {
    version: '1.58.0', date: '14/12/2026', title: 'Superusuários criados na própria tela',
    changes: [
      { kind: 'novo', text: '"Superusuários", em Configurações da operação: a equipe vê quem tem acesso a todas as empresas e cria um novo acesso com nome, login e senha. A pessoa já entra na hora.' },
    ],
  },
  {
    version: '1.57.1', date: '14/12/2026', title: 'Boleto do site: sem risco de pagar duas vezes',
    changes: [
      { kind: 'correcao', text: 'Um boleto que demorou a ficar pronto é cancelado antes de o cliente pagar com Pix ou cartão, e também quando outro pagamento quita o pedido. Antes ele podia continuar valendo no banco.' },
      { kind: 'correcao', text: 'Se o banco recusa o boleto na hora, o cliente pode gerar outro em seguida, sem esperar.' },
      { kind: 'melhoria', text: 'Ao trocar o boleto pelo cartão, o site avisa que o boleto é cancelado assim que o cartão é enviado, mesmo que o banco não autorize a compra.' },
    ],
  },
  {
    version: '1.57.0', date: '14/12/2026', title: 'Boleto no site, e a empresa entra antes de pagar',
    changes: [
      { kind: 'novo', text: 'O site passa a aceitar boleto do PicPay, ao lado do Pix e do cartão. Assim que o boleto é gerado, quem comprou cria a senha e a empresa já nasce na plataforma, sem esperar o banco.' },
      { kind: 'novo', text: '"Pendentes", no menu da operação: as empresas que compraram por boleto esperam ali a sua liberação, com os dados de quem comprou, o valor e o vencimento. O número no menu mostra quantas esperam.' },
      { kind: 'novo', text: 'A entrada e o pagamento são dois status separados, e você muda cada um quando quiser: dá para liberar a entrada e a empresa pagar depois. Ela continua em Pendentes até pagar. Quando o PicPay confirma o pagamento, quem ainda esperava entra sozinho.' },
      { kind: 'novo', text: '"Boleto", em Gestor financeiro, Recebimento: a operação liga e desliga o boleto e escolhe em quantos dias ele vence. As credenciais são as da aba Boletos do painel do PicPay, diferentes das do Checkout.' },
      { kind: 'melhoria', text: 'No Gestor financeiro, a compra de uma empresa que entrou antes de pagar aparece como a receber e, passado o vencimento, em atraso.' },
      { kind: 'melhoria', text: 'O cartão de crédito do site é cobrado sempre à vista. A escolha de parcelas saiu da página do cartão e do Recebimento.' },
      { kind: 'correcao', text: 'Uma tabela mais larga que a tela rola dentro da própria caixa, sem empurrar a página para o lado.' },
    ],
  },
  {
    version: '1.56.1', date: '13/12/2026', title: 'Filtros do mapa mais claros',
    changes: [
      { kind: 'melhoria', text: 'O filtro de funcionários diz quantas empresas têm o número anotado e quantas ainda não têm, com um clique para mostrar todas.' },
      { kind: 'correcao', text: 'O mapa inteiro cabe na primeira tela, e o resultado dos filtros fica em cima dele.' },
    ],
  },
  {
    version: '1.56.0', date: '13/12/2026', title: 'Filtros para achar a próxima empresa',
    changes: [
      { kind: 'novo', text: 'No Mercado do mapa, as empresas para prospectar têm filtros: setor, funcionários de tanto até tanto, capital social, tempo de empresa, contato e mensagens. O mapa e a lista mudam juntos.' },
      { kind: 'novo', text: 'A operação anota quantos funcionários cada empresa tem, direto na lista. Nenhuma lista pública traz esse número.' },
      { kind: 'novo', text: 'O filtro de mensagens separa quem ainda não recebeu nada e quem recebeu há 7 dias ou mais, para retomar o contato.' },
      { kind: 'melhoria', text: 'As caixas do Mercado ficam lado a lado: a lista tem a altura do mapa e os estados aparecem todos, em colunas.' },
    ],
  },
  {
    version: '1.55.0', date: '13/12/2026', title: 'O mapa aproxima até a cidade',
    changes: [
      { kind: 'novo', text: 'O mapa tem zoom do Brasil até a cidade: botões de aproximar e afastar, dois cliques, Ctrl com a rolagem, arrastar e, no celular, dois dedos.' },
      { kind: 'melhoria', text: 'As bolas não se cobrem mais: as que ficariam juntas viram uma só, com a soma, e se separam ao aproximar. São cinco tamanhos, explicados na legenda.' },
      { kind: 'melhoria', text: 'As nossas empresas são pinos verdes e as para prospectar são bolas amarelas.' },
      { kind: 'melhoria', text: 'A cor do estado agora leva em conta a população: mais escuro é onde há mais empresas que precisam de SIPAT por habitante.' },
      { kind: 'novo', text: 'As referências do mapa incluem os estudos que orientaram o desenho.' },
    ],
  },
  {
    version: '1.54.0', date: '13/12/2026', title: 'O mapa com contato, endereço e mensagem para cada empresa',
    changes: [
      { kind: 'novo', text: 'Uma empresa com unidades aparece no mapa na cidade de cada uma delas. A operação diz a cidade de cada unidade no próprio mapa.' },
      { kind: 'novo', text: 'Ao passar o mouse em uma bolinha do mapa, ela cresce e abre uma caixa com as empresas da cidade, o plano e o que o Gestor financeiro tem de cada uma no ano.' },
      { kind: 'melhoria', text: 'O mercado do mapa ficou mais fácil de ler: uma legenda desenhada, menos texto e o total de empresas que precisam fazer SIPAT em destaque.' },
      { kind: 'melhoria', text: 'Uma empresa para prospectar pode ser anotada com o porte a confirmar.' },
      { kind: 'novo', text: 'A operação escreve para cada empresa do mapa, cliente ou não: por e-mail, no formato da SIPAT Online e com a prévia antes de enviar, ou pelo WhatsApp, que abre com a mensagem pronta. O cartão mostra quando foi a última mensagem.' },
      { kind: 'melhoria', text: 'Os e-mails da SIPAT Online, inclusive os do site, ficaram mais sóbrios: fundo cinza-claro, com o verde e o amarelo só nos detalhes. Na mensagem para uma empresa dá para escolher entre o cinza e o verde-escuro.' },
      { kind: 'novo', text: 'Cada empresa e cada unidade do mapa pode ter contato e endereço.' },
      { kind: 'melhoria', text: 'O mapa aguenta milhares de empresas para prospectar: a lista mostra só as do estado ou da cidade aberta, aos poucos, e tem busca pelo nome. As nossas empresas ficam em verde e as outras em amarelo.' },
    ],
  },
  {
    version: '1.52.0', date: '13/12/2026', title: 'O mapa ganhou lugar próprio no menu',
    changes: [
      { kind: 'melhoria', text: 'O mapa das empresas e do mercado saiu de dentro do Gestor financeiro e virou a página “Mapa”, no menu da operação, logo acima do Gestor financeiro. Ele também ficou maior na tela. O endereço antigo leva à página nova.' },
    ],
  },
  {
    version: '1.51.0', date: '13/12/2026', title: 'O mercado do mapa conta só quem é obrigado a ter CIPA',
    changes: [
      { kind: 'melhoria', text: 'No mapa do Gestor financeiro, o mercado deixou de ser todo estabelecimento de 20 a 499 pessoas e passou a ser só os obrigados a ter CIPA pela NR-5, conforme o grau de risco de cada atividade (NR-4). O número de cada estado mostra quanto isso é do total e as atividades em que mais há.' },
      { kind: 'novo', text: 'O mapa mostra o mercado de cada cidade: um disco por cidade, do tamanho da quantidade de empresas obrigadas. Com um estado aberto, a lista ao lado traz as cidades com mais mercado.' },
      { kind: 'novo', text: 'O botão “Ver referências”, abaixo do mapa, abre as fontes e o método: cada referência do IBGE e das normas, para que serviu, como a conta é feita, o que ela não diz e a referência de cada empresa do mercado.' },
    ],
  },
  {
    version: '1.50.0', date: '13/12/2026', title: 'Mapa das empresas e do mercado',
    changes: [
      { kind: 'novo', text: 'O Gestor financeiro ganhou a aba "Mapa": o Brasil por estado, com um círculo em cada cidade que tem empresa cliente. Clicar em um estado aproxima o mapa e mostra as empresas dele. A operação informa a cidade de cada empresa ali mesmo.' },
      { kind: 'novo', text: 'No mapa, a camada "Mercado" pinta cada estado pela quantidade de estabelecimentos de pequeno e médio porte (20 a 499 pessoas), com os números do IBGE e a fonte ao lado de cada um.' },
      { kind: 'novo', text: 'A operação anota empresas do mercado, que ainda não são clientes: nome, cidade, porte, contato e a referência de onde a informação veio. Cada uma vira um pino no mapa, e a referência é obrigatória.' },
    ],
  },
  {
    version: '1.49.3', date: '13/12/2026', title: 'Os e-mails do site agora saem',
    changes: [
      { kind: 'correcao', text: 'O servidor de e-mail recusava as mensagens do site: o orçamento pedido por e-mail, o aviso de novo pedido e os e-mails da compra. A plataforma agora se identifica do jeito que o servidor exige.' },
      { kind: 'melhoria', text: 'A tela "Financeiro", no menu da operação, passou a se chamar "Gestor financeiro".' },
    ],
  },
  {
    version: '1.49.2', date: '13/12/2026', title: 'Financeiro sem as empresas de demonstração',
    changes: [
      { kind: 'melhoria', text: 'No Resumo do Financeiro, "Próximas renovações" ganhou um cartão próprio embaixo dos gráficos, e não sobra mais um espaço vazio na tela.' },
      { kind: 'melhoria', text: 'Em Empresas, o selo "Demonstração" fica ao lado do nome da empresa.' },
      { kind: 'correcao', text: 'Empresa marcada como demonstração não aparece mais no Financeiro: ela e as vendas dela saem dos totais, dos meses, da previsão, da lista de empresas e do histórico de vendas.' },
    ],
  },
  {
    version: '1.49.0', date: '13/12/2026', title: 'Cartão de crédito no site',
    changes: [
      { kind: 'novo', text: 'No site, o comprador escolhe entre Pix e cartão de crédito. O cartão é digitado em uma página separada, que entrega os dados direto ao PicPay: o número não passa pelo servidor da SIPAT Online nem fica guardado.' },
      { kind: 'novo', text: '"Cartão de crédito", em Financeiro, Recebimento: a operação liga e desliga o cartão e define em até quantas vezes o site parcela. Enquanto estiver desligado, o site cobra só por Pix, como antes.' },
      { kind: 'melhoria', text: 'Se a resposta do banco demorar, o pedido mostra que o pagamento está sendo confirmado e não deixa enviar o cartão duas vezes. Quem tiver o cartão recusado pode tentar outro ou pagar com Pix no mesmo pedido.' },
    ],
  },
  {
    version: '1.48.0', date: '13/12/2026', title: 'Empresas de demonstração',
    changes: [
      { kind: 'novo', text: 'Em Empresas, o menu de cada uma tem "Marcar como demonstração". A empresa funciona como as outras, ganha o selo "Demonstração" e deixa de contar como cliente: sai do total de empresas e de participantes e, no Financeiro, da lista de quem ainda não comprou.' },
    ],
  },
  {
    version: '1.47.0', date: '12/12/2026', title: 'Curtidas e comentários de todas as empresas',
    changes: [
      { kind: 'novo', text: '"Curtidas e comentários", no menu da operação: as curtidas dos vídeos de todas as empresas juntas, ou de uma só, por período. Cada feedback e comentário diz de que empresa é.' },
      { kind: 'novo', text: 'A aba Comentários lista todas as empresas, com as perguntas sem resposta e as denúncias de cada uma. Quem tem algo esperando vem primeiro, e "Abrir" leva direto aos comentários da empresa.' },
      { kind: 'melhoria', text: 'Dentro de uma empresa, na operação, Curtidas e Comentários são um item só do menu, com uma aba para cada.' },
    ],
  },
  {
    version: '1.46.0', date: '12/12/2026', title: 'Orçamento do site por e-mail',
    changes: [
      { kind: 'novo', text: 'No orçamento do site, "Receber por e-mail" envia o orçamento para o e-mail de quem pediu, com o visual da SIPAT Online: plano, participantes, valor, validade e um botão que abre a contratação já preenchida. Está pronto para encaminhar a quem aprova a compra, e o PDF é baixado junto.' },
      { kind: 'correcao', text: 'O site não abre mais um rascunho no programa de e-mail do visitante: ele saía só em texto, com um endereço comprido no meio da frase, e citava um anexo que não ia junto.' },
    ],
  },
  {
    version: '1.45.0', date: '12/12/2026', title: 'Vendas e Financeiro numa tela só',
    changes: [
      { kind: 'melhoria', text: '"Vendas do site" e "Financeiro", no menu da operação, viraram uma tela só, "Financeiro", com quatro abas: Resumo, Vendas, Orçamentos e Recebimento.' },
      { kind: 'novo', text: 'Vendas: o histórico do ano numa lista só, com as compras do site e as vendas registradas por fora. Dá para buscar por empresa, comprador, pedido ou CNPJ, filtrar por origem e situação e exportar o que está na lista, com os dados de quem comprou.' },
      { kind: 'novo', text: 'Recebimento: mostra se o PicPay está funcionando, com a última resposta, o último aviso de pagamento e a última falha. "Testar agora" confere as credenciais na hora, sem cobrar nada, e uma falha aparece em qualquer aba do Financeiro.' },
    ],
  },
  {
    version: '1.44.0', date: '12/12/2026', title: 'Pagamento do site pelo PicPay',
    changes: [
      { kind: 'novo', text: '"Pagamento", em Vendas do site: a operação conecta ali a conta do PicPay que recebe as vendas, em produção ou em teste. As credenciais ficam cifradas no servidor, não aparecem de novo na tela, e conectar ou desconectar pede a senha de quem está fazendo.' },
      { kind: 'novo', text: 'O site cobra por Pix. O código vale por 1 hora e, se vencer, o comprador gera outro na página do pedido.' },
      { kind: 'melhoria', text: 'Clicar duas vezes em pagar, ou tentar de novo depois de uma falha de conexão, não gera dois pedidos nem duas cobranças.' },
      { kind: 'melhoria', text: 'O servidor confere sozinho, a cada poucos minutos, os pedidos que ainda esperam o pagamento: um aviso perdido não deixa quem pagou sem o acesso.' },
    ],
  },
  {
    version: '1.43.0', date: '12/12/2026', title: 'E-mail de boas-vindas para quem compra pelo site',
    changes: [
      { kind: 'novo', text: 'Quem compra pelo site recebe um e-mail de boas-vindas quando o portal da empresa entra no ar: o endereço do portal, por onde começar (montar a programação, cadastrar as pessoas, divulgar com o cartaz de QR Code e acompanhar) e o resumo do que foi contratado.' },
      { kind: 'melhoria', text: 'Os e-mails do site (pagamento confirmado, boas-vindas, aviso de venda e pedido de orçamento) ganharam o visual da SIPAT Online, sempre claro. Não usam imagens, então chegam inteiros mesmo quando o programa de e-mail bloqueia imagens, e levam junto a versão só em texto.' },
      { kind: 'melhoria', text: 'Cada e-mail do site espera numa fila própria: não se perde se o servidor reiniciar, não sai duas vezes quando o aviso de pagamento chega repetido e, se o servidor de e-mail falhar, é tentado de novo sozinho.' },
      { kind: 'correcao', text: 'O endereço da operação não pode mais ser escolhido como endereço do portal na hora de criar a senha; antes só era recusado no momento da compra.' },
    ],
  },
  {
    version: '1.42.0', date: '12/12/2026', title: 'Edição do treinamento mais compacta',
    changes: [
      { kind: 'melhoria', text: 'A página do treinamento cabe melhor em notebook: nome, datas, liberação e ações ficam em duas linhas, e os dias aparecem mais acima na tela.' },
      { kind: 'melhoria', text: 'Cada vídeo da lista mostra a miniatura, que também acompanha o mouse enquanto o vídeo é arrastado para um dia. Clicar na miniatura assiste ao vídeo.' },
      { kind: 'melhoria', text: '"Editar treinamento" virou "Mais opções" e fica junto da lista de vídeos. A liberação dos dias agora se chama "Liberação dos conteúdos": "Todos liberados" ou "Liberação progressiva".' },
      { kind: 'melhoria', text: 'No cadastro do colaborador, matrícula e telefone ficam lado a lado.' },
    ],
  },
  {
    version: '1.41.0', date: '12/12/2026', title: 'Financeiro da operação',
    changes: [
      { kind: 'novo', text: '"Financeiro", no menu da operação: o que cada empresa pagou, pelo site ou por fora, com as pessoas, o valor por pessoa e o que a tabela do site pediria.' },
      { kind: 'novo', text: 'As vendas feitas por fora do site são registradas, alteradas e excluídas ali mesmo, com o valor, as pessoas, a data e se já foi recebido. As pagas pelo site entram sozinhas.' },
      { kind: 'novo', text: 'Gráfico e tabela mês a mês com o que entrou, o que falta receber e as renovações previstas, e a projeção dos próximos doze meses, pelo mesmo valor ou pela tabela do site.' },
      { kind: 'novo', text: 'As vendas do ano saem em planilha, e o que passou da data sem ser marcado como recebido aparece como em atraso.' },
    ],
  },
  {
    version: '1.40.1', date: '12/12/2026', title: 'Curtidas dos vídeos dentro de cada empresa',
    changes: [
      { kind: 'melhoria', text: 'Na operação, "Curtidas dos vídeos" saiu do menu geral e passou para dentro de cada empresa, ao lado de Comentários: a tela já abre só com as curtidas, os feedbacks e os comentários daquela empresa.' },
      { kind: 'novo', text: 'O administrador da empresa também tem "Curtidas dos vídeos" no menu: os vídeos mais curtidos, as curtidas por dia e o que as pessoas acharam. O feedback mostra quem escreveu.' },
    ],
  },
  {
    version: '1.40.0', date: '12/12/2026', title: 'Compra pelo site, com pagamento de verdade',
    changes: [
      { kind: 'novo', text: 'O site cobra de verdade, pelo Asaas: Pix com QR Code e código para copiar, cartão de crédito à vista na página segura do Asaas, ou boleto. O preço cobrado é sempre o do servidor.' },
      { kind: 'novo', text: 'Assim que o pagamento é confirmado, quem comprou cria a própria senha e o portal da empresa entra no ar, com o plano e o limite de pessoas que foram pagos. O link também vai por e-mail, sem senha escrita.' },
      { kind: 'novo', text: '"Pedidos de orçamento", no menu da operação, virou "Vendas do site": uma aba com as compras (quem comprou, o valor, a forma de pagamento e se o portal já foi criado) e outra com os orçamentos.' },
      { kind: 'novo', text: 'A SIPAT Online recebe um e-mail a cada venda, com os dados para emitir a nota fiscal.' },
    ],
  },
  {
    version: '1.39.0', date: '11/12/2026', title: 'Pedidos de orçamento do site',
    changes: [
      { kind: 'novo', text: 'No site, o orçamento em PDF só sai depois que a pessoa escreve o nome e o e-mail, tanto para baixar quanto para enviar por e-mail.' },
      { kind: 'novo', text: 'Cada orçamento gerado no site aparece em "Pedidos de orçamento", no menu da operação: quem pediu, o e-mail, a empresa, o plano, quantas pessoas, o valor, o dia e a hora, e se baixou o PDF ou pediu por e-mail.' },
      { kind: 'novo', text: 'A SIPAT Online também recebe cada pedido por e-mail, assim que o servidor de e-mail estiver configurado; responder o e-mail responde direto a quem pediu.' },
      { kind: 'novo', text: 'O site e o orçamento mostram a razão social, o CNPJ e o endereço, e a página "Dados cadastrais" traz o que o setor de compras pede para cadastrar a SIPAT Online.' },
      { kind: 'melhoria', text: 'O aviso de privacidade diz quem é o encarregado de dados da SIPAT Online e o e-mail dele.' },
    ],
  },
  {
    version: '1.38.1', date: '11/12/2026', title: 'Certificado emitido assim que a pessoa conclui',
    changes: [
      { kind: 'correcao', text: 'O certificado passa a ser emitido sozinho quando o colaborador conclui todos os vídeos do treinamento, sem precisar abrir a aba Certificados. Em Colaboradores › Certificados a empresa vê todo mundo que concluiu, inclusive quem concluiu antes desta versão, com a data em que terminou o último vídeo.' },
    ],
  },
  {
    version: '1.38.0', date: '11/12/2026', title: 'QR Code para divulgar a plataforma na empresa',
    changes: [
      { kind: 'novo', text: 'No menu da empresa, "Divulgar a plataforma" monta um cartaz com o QR Code do endereço da empresa, no visual do crachá do autocadastro, com a logo e a cor da empresa. Dá para compartilhar pelo celular (WhatsApp, e-mail), baixar a imagem ou imprimir em A4 para o mural. Aparece para o administrador, para os coordenadores e para a operação dentro de cada empresa.' },
      { kind: 'melhoria', text: 'Na tela de entrada, a empresa com logo própria (planos Ouro e Diamante) mostra só a logo, sem o nome repetido ao lado.' },
    ],
  },
  {
    version: '1.37.0', date: '06/12/2026', title: 'Passar na frente da fila de legendas e dublagem',
    changes: [
      { kind: 'novo', text: 'No menu (…) de cada vídeo da biblioteca, o que está esperando na fila (legenda, tradução para espanhol, Libras ou dublagem) ganha "Passar na frente da fila": vira o próximo a ser feito, assim que terminar o que está em andamento.' },
      { kind: 'correcao', text: 'Na biblioteca de vídeos, um assunto longo não empurra mais o título, o menu e o "Editar" para fora do cartão.' },
    ],
  },
  {
    version: '1.36.0', date: '06/12/2026', title: 'Visão geral: quem está em dia e quem tem dia pendente',
    changes: [
      { kind: 'novo', text: 'Os cartões do alto mostram o que o administrador precisa saber durante a semana: quantos participaram, quantos estão em dia (fizeram todos os dias já abertos), quantos estão pendentes e quantos concluíram. Clicar em Pendentes mostra essas pessoas na lista.' },
      { kind: 'novo', text: 'Uma linha acima dos cartões diz onde o treinamento está ("3 de 5 dias abertos · O próximo abre em 10/12") e quantas pessoas recebem. Antes do primeiro dia, a tela diz quando ele abre em vez de mostrar zeros.' },
      { kind: 'novo', text: 'Dois quadros novos: "Como estão as pessoas" (em dia, com dia pendente, não começaram, cada um filtra a lista) e "Presença por dia" (quantos concluíram e quantos começaram cada dia).' },
      { kind: 'melhoria', text: 'Por unidade: as colunas seguem a mesma conta (em dia, pendentes, não começaram) e a unidade que mais precisa de atenção vem primeiro.' },
      { kind: 'melhoria', text: '"Vídeos por pessoa" saiu; no lugar, as horas de treinamento da empresa e a média por pessoa. Engajamento passou a dizer "assistiram", que é o que ele conta.' },
      { kind: 'melhoria', text: 'A Visão geral ficou mais leve com muita gente: com 715 pessoas as contas da tela caíram de cerca de 0,2 s para 0,01 s, e com 5.000 pessoas de 1,3 s para 0,05 s.' },
    ],
  },
  {
    version: '1.35.1', date: '06/12/2026', title: 'Painel de acompanhamento só com o que é problema de verdade',
    changes: [
      { kind: 'correcao', text: 'Quando alguém saía da tela antes de ela terminar de carregar, o servidor registrava isso como erro. Agora fica registrado como saída da pessoa, e a lista de erros do painel mostra só falhas de verdade.' },
      { kind: 'correcao', text: 'O teste de saúde interno do servidor deixou de gerar um aviso a cada atualização da plataforma.' },
      { kind: 'correcao', text: 'Quando a cota diária grátis do serviço de legendas acabava, cada vídeo da fila era marcado como "falhou" e perdia uma tentativa. Agora legendas, traduções e dublagens esperam a cota voltar (meia-noite UTC, 21h em Brasília) e seguem sozinhas, sem marcar o vídeo como falha.' },
      { kind: 'correcao', text: 'O navegador deixou de avisar como erro as chamadas cortadas porque a pessoa fechou a página, deixou o app em segundo plano ou ficou sem internet. Falha com a pessoa na página e com rede continua sendo avisada.' },
    ],
  },
  {
    version: '1.35.0', date: '06/12/2026', title: 'Velocidade das telas medida no aparelho de cada pessoa',
    changes: [
      { kind: 'novo', text: 'A plataforma agora mede quanto cada tela demora no celular ou computador de quem usa: tempo para aparecer, resposta ao toque e quanto a página pula enquanto carrega. Os números vão para o painel de acompanhamento da operação, por tela, empresa e tipo de aparelho, sem nome nem dado da pessoa.' },
    ],
  },
  {
    version: '1.34.1', date: '06/12/2026', title: 'A legenda não cobre mais o menu do player',
    changes: [
      { kind: 'correcao', text: 'Com a legenda ligada, o texto aparecia por cima do menu da engrenagem e escondia "Qualidade". Agora a legenda sai da frente enquanto um menu do player está aberto e volta quando ele fecha.' },
    ],
  },
  {
    version: '1.34.0', date: '06/12/2026', title: 'Libras mais fluida: o boneco é servido por nós',
    changes: [
      { kind: 'melhoria', text: 'O boneco de Libras passou a ser servido pela própria plataforma, por um serviço separado do site. O navegador baixa o boneco uma vez e guarda.' },
      { kind: 'melhoria', text: 'Cada sinal agora sai do nosso servidor, que guarda o que já buscou no dicionário do governo, e o player busca os sinais dos próximos segundos antes de precisar: o boneco não para mais no meio da frase esperando um sinal.' },
      { kind: 'melhoria', text: 'Na dublagem, o áudio original do vídeo ficou mais baixo sob a voz em espanhol (metade do volume de antes). Vale para as dublagens feitas a partir de agora: nas que já existem, use "Dublar de novo".' },
      { kind: 'melhoria', text: 'A legenda ficou com cara de streaming: letras brancas com contorno suave, sem fundo preto, do tamanho certo para cada tela, em linhas equilibradas, e ela sobe um pouco quando os controles aparecem para não ficar atrás deles.' },
      { kind: 'melhoria', text: 'O boneco de Libras soletra muito menos: quando uma palavra não tem sinal, o player usa a forma que o dicionário tem ("feita" vira o sinal de FAZER, "pessoas" o de PESSOA) e deixa de fora artigos e preposições, que a Libras não sinaliza.' },
      { kind: 'correcao', text: 'O vídeo voltava mudo depois de alguém ter ouvido a dublagem, com o botão de som dizendo "ligado": o som original agora volta sempre. No menu da engrenagem, "Faixa de áudio" não fica mais com as letras sobrepostas.' },
      { kind: 'melhoria', text: 'A legenda ganhou um sombreado leve atrás das letras, como no YouTube: dá para ler por cima de qualquer imagem, sem a caixa preta.' },
      { kind: 'melhoria', text: 'Se esse serviço estiver parado, o player usa o boneco do governo, como antes.' },
    ],
  },
  {
    version: '1.33.0', date: '06/12/2026', title: 'Dublagem: voz, biblioteca e menu do player',
    changes: [
      { kind: 'novo', text: 'Na biblioteca de vídeos, a dublagem em espanhol agora é pedida com a voz escolhida: "Dublar com voz feminina" ou "Dublar com voz masculina". O menu mostra com qual voz a dublagem pronta foi feita.' },
      { kind: 'melhoria', text: 'A engrenagem do player ficou como a do YouTube: uma linha para "Faixa de áudio" e outra para "Qualidade", cada uma mostrando a escolha atual; ao tocar, abre a lista com a seta de voltar e o visto na opção escolhida.' },
      { kind: 'correcao', text: 'Ao assistir um vídeo pela biblioteca, a dublagem pronta não aparecia no player. Agora a engrenagem mostra "Faixa de áudio" ali também, como na tela do participante.' },
      { kind: 'melhoria', text: 'O rodapé do menu lateral foi reorganizado: nome e portal juntos, com o "Sair" pequeno ao lado; depois o idioma; por último o aviso legal e a versão.' },
      { kind: 'melhoria', text: 'A troca de idioma do site virou uma linha discreta, "Português · Español", com o idioma atual em destaque, no lugar dos dois botões redondos.' },
      { kind: 'melhoria', text: 'A janela de Libras ficou maior: agora ocupa metade da altura do vídeo, como pede a norma brasileira (ABNT NBR 15290), também em telas grandes.' },
    ],
  },
  {
    version: '1.32.0', date: '06/12/2026', title: 'Libras no player',
    changes: [
      { kind: 'novo', text: 'Na biblioteca de vídeos, o menu de cada vídeo com legenda ganhou "Gerar Libras (VLibras)": o servidor prepara os sinais de cada frase uma vez só, com o tradutor do governo.' },
      { kind: 'novo', text: 'No player, os vídeos com Libras pronta têm o botão da mão: ele abre um quadrado pequeno no canto do vídeo, onde o boneco do VLibras sinaliza cada frase na hora em que é falada. Pausa, volta e avança junto com o vídeo, dá para trocar de lado, e a escolha fica guardada no aparelho.' },
      { kind: 'melhoria', text: 'É Libras automática. Quando o tradutor do governo está fora do ar, o boneco sinaliza palavra por palavra, e o menu do vídeo avisa; "Gerar Libras de novo" refaz quando ele voltar.' },
    ],
  },
  {
    version: '1.31.0', date: '06/12/2026', title: 'O site inteiro em espanhol',
    changes: [
      { kind: 'novo', text: 'Com o idioma em ES, as telas do participante, do administrador, do coordenador e da operação aparecem em espanhol: treinamentos, jogos, ranking, chat, comentários, certificados, cadastro, colaboradores, biblioteca de vídeos e o player.' },
      { kind: 'melhoria', text: 'O histórico de novidades, os nomes dos treinamentos e dos vídeos e os textos que cada empresa escreve continuam como foram escritos.' },
      { kind: 'correcao', text: 'Ao excluir um vídeo, a cópia guardada no servidor voltou a ser apagada na hora.' },
    ],
  },
  {
    version: '1.30.0', date: '06/12/2026', title: 'Faixa de áudio em espanhol no player',
    changes: [
      { kind: 'novo', text: 'Nos vídeos que já foram dublados, a engrenagem do player ganhou "Faixa de áudio": Português (original) ou Español (dublado por IA). A troca é na hora, sem recarregar o vídeo, e a escolha fica guardada no aparelho.' },
      { kind: 'melhoria', text: 'Com a faixa dublada, o som acompanha o vídeo: pausa, volta e avança junto com a imagem.' },
    ],
  },
  {
    version: '1.29.0', date: '06/12/2026', title: 'O site em espanhol (primeira etapa)',
    changes: [
      { kind: 'novo', text: 'O site pode ser lido em espanhol. Na tela de entrada e no rodapé do menu há um seletor "PT | ES": é só tocar em ES. A escolha fica guardada no aparelho.' },
      { kind: 'novo', text: 'Nesta primeira etapa estão em espanhol o menu, a tela de entrada, Meus treinamentos, o player, os certificados e o Meu perfil. As telas de gestão da empresa e da operação entram nas próximas versões.' },
    ],
  },
  {
    version: '1.28.0', date: '06/12/2026', title: 'Dublagem em espanhol (primeira etapa)',
    changes: [
      { kind: 'novo', text: 'Na biblioteca de vídeos, o menu de cada vídeo com legenda em espanhol ganhou "Dublar em espanhol": uma voz fala cada frase no tempo da fala original, com o som do vídeo baixinho ao fundo.' },
      { kind: 'novo', text: 'Com a dublagem pronta, "Ouvir a dublagem" toca o áudio em espanhol. A troca de faixa de áudio dentro do player do participante vem na próxima versão.' },
    ],
  },
  {
    version: '1.27.0', date: '06/12/2026', title: 'Legendas em espanhol',
    changes: [
      { kind: 'novo', text: 'Os vídeos ganham legenda em espanhol. No player, é só abrir o menu de legendas e escolher "Español".' },
      { kind: 'novo', text: 'Na biblioteca de vídeos, o botão "Traduzir para espanhol" traduz de uma vez as legendas que já existem. Vídeo novo é traduzido sozinho, logo depois de ganhar a legenda em português.' },
      { kind: 'novo', text: 'No menu de cada vídeo dá para traduzir de novo, baixar a legenda em espanhol e enviar uma versão corrigida. A corrigida fica marcada como revisada e a tradução automática não mexe mais nela.' },
    ],
  },
  {
    version: '1.26.1', date: '06/12/2026', title: 'Avatar escolhido pelo rosto e Meu perfil novo',
    changes: [
      { kind: 'melhoria', text: 'Em "Editar avatar", os cinco personagens aparecem lado a lado, cada um com o seu rosto: é só tocar no que você quer. Os tons de pele são escolhidos pela cor, sem nomes.' },
      { kind: 'melhoria', text: 'As setas ao lado do personagem passam só pelos personagens. A roupa, o tom de pele e a cor do cabelo ficam como você escolheu.' },
      { kind: 'melhoria', text: 'O Meu perfil ficou todo num bloco só, nas cores da empresa: foto, avatar, cadastro e os seus dados juntos, mais fáceis de ler no celular.' },
    ],
  },
  {
    version: '1.26.0', date: '05/12/2026', title: 'Seu avatar e o ranking com a cara da empresa',
    changes: [
      { kind: 'novo', text: 'Cada pessoa escolhe o seu avatar em "Editar avatar": cinco personagens, roupa de fábrica ou de escritório, cinco tons de pele e cinco cores de cabelo. O personagem fica salvo na conta e aparece no Meu perfil: primeiro como imagem e, onde o aparelho aguenta, em 3D.' },
      { kind: 'novo', text: 'No pódio do ranking dos jogos, os três primeiros aparecem com os seus avatares. Quem ainda não escolheu aparece com um personagem neutro.' },
      { kind: 'melhoria', text: 'O ranking dos jogos, o Meu perfil e os banners do participante agora usam as cores da empresa.' },
      { kind: 'melhoria', text: 'Na lista do ranking, tocar nos três pontinhos mostra as posições que estavam escondidas.' },
    ],
  },
  {
    version: '1.25.1', date: '05/12/2026', title: 'O dia segue sozinho, vídeo e jogo',
    changes: [
      { kind: 'melhoria', text: 'Quando um vídeo termina, a contagem leva ao que vem depois na lista do dia, seja vídeo ou jogo, e o vídeo seguinte já começa a tocar. Depois de um jogo, o dia continua do mesmo jeito.' },
      { kind: 'melhoria', text: 'Na lista "Vídeos do dia", cada linha mostra o que é: um play nos vídeos e um controle nos jogos, antes do texto pequeno.' },
      { kind: 'correcao', text: 'No cartão "Próximo vídeo", o triângulo do play aparecia grande e apontando para cima. Voltou ao tamanho certo, apontando para a direita.' },
    ],
  },
  {
    version: '1.25.0', date: '05/12/2026', title: 'Detalhes da fila de legendas',
    changes: [
      { kind: 'novo', text: 'No painel Legendas da Biblioteca, "Detalhes" abre a lista de todos os vídeos da fila: nome, situação (legendado, com erro, sem fala, aguardando, desativada) e o motivo do erro em palavras.' },
      { kind: 'novo', text: 'Dá para filtrar por situação, buscar pelo nome e tentar de novo um vídeo com erro, ou todos de uma vez.' },
    ],
  },
  {
    version: '1.24.0', date: '05/12/2026', title: 'Desativar e baixar legendas',
    changes: [
      { kind: 'novo', text: 'No menu de cada vídeo da Biblioteca, "Desativar legendas" tira a legenda do player daquele vídeo; "Ativar legendas" traz de volta. O arquivo continua guardado.' },
      { kind: 'novo', text: '"Baixar legenda (.vtt)" salva o arquivo da legenda do vídeo, para conferir ou usar em outro lugar.' },
    ],
  },
  {
    version: '1.23.0', date: '05/12/2026', title: 'Legendas nos vídeos',
    changes: [
      { kind: 'novo', text: 'Os vídeos podem ter legenda em português, feita automaticamente a partir da fala. No player, o botão de legenda liga e desliga; ela começa ligada e a escolha fica guardada.' },
      { kind: 'novo', text: 'Na Biblioteca de vídeos, "Legendar" (nos vídeos selecionados ou no menu de cada vídeo) põe o vídeo na fila de legendas. A fila anda um vídeo por vez, devagar.' },
      { kind: 'novo', text: 'O painel Legendas, no topo da biblioteca, mostra quantos vídeos já têm legenda, qual está sendo legendado agora, e tem o botão Pausar.' },
      { kind: 'correcao', text: 'Na planilha de colaboradores (e na lista do autocadastro), um CPF guardado como número no Excel perdia os zeros da frente. Agora ele chega como aparece no Excel, com os zeros.' },
    ],
  },
  {
    version: '1.21.6', date: '05/12/2026', title: 'Senhas corrigidas pela planilha e em lote',
    changes: [
      { kind: 'correcao', text: 'Enviar de novo a planilha de colaboradores com as senhas corrigidas não trocava a senha de quem já estava cadastrado. Agora a senha da planilha passa a valer para esses colaboradores (administradores, coordenadores e a própria conta continuam sendo trocados um a um).' },
      { kind: 'melhoria', text: 'Ao carregar uma planilha com pessoas já cadastradas, aparece um aviso de que ela vai alterar esses colaboradores, com quantos terão a senha trocada, antes de confirmar.' },
      { kind: 'novo', text: 'Na lista de colaboradores, ao selecionar pessoas, o botão "Redefinir senha" dá a mesma senha nova para todas de uma vez.' },
    ],
  },
  {
    version: '1.21.5', date: '05/12/2026', title: 'Lista de colaboradores alinhada',
    changes: [
      { kind: 'correcao', text: 'Na lista de colaboradores da empresa, a linha do administrador ficava com Histórico e Excluir fora do lugar. Agora fica alinhada com as outras.' },
    ],
  },
  {
    version: '1.21.3', date: '04/12/2026', title: 'Chat sem mensagens perdidas',
    changes: [
      { kind: 'correcao', text: 'No chat, quem enviava uma mensagem às vezes deixava de ver as que outras pessoas tinham acabado de mandar, até fechar e abrir a conversa. Agora todas aparecem.' },
      { kind: 'melhoria', text: 'O banco de dados passou a usar a memória do servidor como deve, deixando as telas mais rápidas quando muita gente usa ao mesmo tempo.' },
    ],
  },
  {
    version: '1.21.2', date: '04/12/2026', title: 'Andamento dos vídeos mais leve',
    changes: [
      { kind: 'melhoria', text: 'O vídeo salva o andamento a cada 25% (nos vídeos longos, a cada 2 minutos), no fim, e quando a pessoa pausa, troca de vídeo ou sai da tela. Antes salvava a cada 10 segundos; agora são poucos envios por vídeo, bem mais leve para o servidor quando muita gente assiste ao mesmo tempo.' },
      { kind: 'melhoria', text: 'O aviso "Progresso salvo" não aparece mais embaixo do vídeo a cada salvamento. O andamento continua na barra de cada vídeo, na lista do dia.' },
      { kind: 'novo', text: 'Se não der para salvar ao sair de um vídeo (sem internet, por exemplo), aparece o aviso "Seu progresso não foi salvo", com "Tentar de novo" ou "Sair sem salvar".' },
      { kind: 'correcao', text: 'Voltar pelo botão do celular ou do navegador no meio de um vídeo agora salva o que foi assistido, e sair antes de o vídeo carregar não apaga mais o ponto onde a pessoa tinha parado.' },
    ],
  },
  {
    version: '1.21.1', date: '04/12/2026', title: 'Empresa inteira entrando junto',
    changes: [
      { kind: 'melhoria', text: 'Mais pessoas podem entrar ao mesmo tempo pela mesma internet da empresa, como no começo de um turno.' },
    ],
  },
  {
    version: '1.21.0', date: '02/12/2026', title: 'Cadastro direto e certificados de uma vez',
    changes: [
      { kind: 'novo', text: 'Em Autocadastro, cada link e a tela de login têm a escolha "Entra direto" ou "Pedido de espera". No direto, a pessoa escreve nome, login e senha e já entra, sem esperar ninguém liberar.' },
      { kind: 'novo', text: 'Em Certificados, o botão "Baixar todos" junta num arquivo .zip todos os certificados da tela, respeitando a busca, o treinamento e a unidade escolhidos. Cada um continua com o seu Ver e Baixar.' },
      { kind: 'novo', text: 'A empresa agora adiciona vídeos do YouTube e do Vimeo pelo link, na biblioteca de vídeos e no editor do treinamento.' },
      { kind: 'melhoria', text: 'Em Cadastro, cada unidade e cada setor têm os botões Editar e Excluir na própria linha. Um item que alguém usa é só desativado, para não perder o histórico.' },
      { kind: 'melhoria', text: 'Em Autocadastro, as colunas ficaram na ordem Links, Esperando e Lista do RH.' },
    ],
  },
  {
    version: '1.20.0', date: '02/12/2026', title: 'Certificados dos colaboradores',
    changes: [
      { kind: 'novo', text: 'Novo item "Certificados", logo abaixo de Colaboradores: todos os certificados emitidos, para encontrar, ver e baixar quando precisar. O administrador vê os da empresa inteira; o coordenador, só os da sua unidade.' },
      { kind: 'novo', text: 'Uma linha por pessoa, com quantos certificados ela tem e a data do último. Quem tem vários abre a lista em "Ver todos".' },
      { kind: 'melhoria', text: 'Busca por nome, login, matrícula, unidade ou setor, e filtro por treinamento. A tela carrega 50 pessoas por vez, leve mesmo em empresas grandes.' },
    ],
  },
  {
    version: '1.19.0', date: '02/12/2026', title: 'Chave de acesso do seu jeito',
    changes: [
      { kind: 'novo', text: 'Em Autocadastro, no QR e cartaz de um link, a chave de acesso tem o botão Editar: a empresa escreve a chave que quiser, de 6 a 20 letras e números (como SEGURANCA2026), fácil de falar e de digitar. O link, o QR Code e o cartaz mudam junto.' },
      { kind: 'melhoria', text: 'Na tela de cadastro, a pessoa digita a chave como está no cartaz, com ou sem traço, maiúscula ou minúscula.' },
    ],
  },
  {
    version: '1.18.0', date: '01/12/2026', title: 'Onde as pessoas estão',
    changes: [
      { kind: 'novo', text: 'Na Visão geral, "Onde as pessoas estão" mostra quantas não começaram, em que dia cada uma está e quantas concluíram. Clicar em uma etapa mostra os nomes na lista de colaboradores.' },
      { kind: 'melhoria', text: 'Quem já viu tudo o que abriu aparece esperando o próximo dia, com a data, e não como atrasado.' },
      { kind: 'melhoria', text: 'Em Todos os treinamentos, a Visão geral mostra uma linha por treinamento, separados em Em andamento, Próximos e Encerrados (este fechado), no lugar de uma lista com os dias de todos misturados. Clicar na linha abre o treinamento.' },
      { kind: 'melhoria', text: 'O Excel põe os dias na ordem e, com mais de um treinamento, diz de qual treinamento é cada dia.' },
    ],
  },
  {
    version: '1.17.1', date: '01/12/2026', title: 'Listas mais leves na administração',
    changes: [
      { kind: 'melhoria', text: 'Visão geral e Colaboradores recebem as listas de pessoas e de progresso comprimidas: menos dados para baixar, o que ajuda em conexões lentas ou distantes.' },
    ],
  },
  {
    version: '1.17.0', date: '01/12/2026', title: 'Coordenadores por unidade e números certos',
    changes: [
      { kind: 'novo', text: 'Coordenador: o administrador delega a uma pessoa o cuidado de uma ou mais unidades. Ela acompanha, cadastra, libera e monta treinamentos só do que é da unidade dela, com o mesmo login e os mesmos treinamentos de sempre.' },
      { kind: 'novo', text: 'Delegar coordenação em Colaboradores, em Unidades e setores e em Administração. Para várias pessoas de uma vez, cada uma fica com a própria unidade em um clique.' },
      { kind: 'novo', text: 'Administração: uma tela diz quem administra a empresa, quem coordena cada unidade, qual está sem coordenador e o histórico do que foi dado e retirado.' },
      { kind: 'novo', text: 'O coordenador recebe os pedidos de ajuda, os comentários, o chat e o autocadastro de quem é da unidade dele, cria links de cadastro da unidade e pode duplicar para ela um treinamento da empresa.' },
      { kind: 'melhoria', text: 'Todo mundo é colaborador: administradores e coordenadores aparecem na lista, com um selo, têm unidade e setor, recebem treinamentos e contam no limite de pessoas.' },
      { kind: 'melhoria', text: 'Um administrador corrige o cadastro de outro, mas não o login, a senha nem o acesso: isso é da SIPAT Online. A empresa nunca fica sem um administrador ativo.' },
      { kind: 'correcao', text: 'Quem está sem unidade aparecia nos números de todas as unidades. Agora fica só em Empresa inteira e em Sem unidade, com um aviso e um botão para colocar a pessoa em uma unidade.' },
      { kind: 'correcao', text: 'Também em Colaboradores e nas planilhas, os números de um treinamento contam só quem o recebe. Os outros aparecem só quando você pede.' },
      { kind: 'melhoria', text: 'Na Visão geral, em Todos os treinamentos, entram só as pessoas com acesso que recebem algum treinamento. Quem está inativo ou não recebe nenhum fica fora dos números, e o cartão diz quantas pessoas com acesso não recebem.' },
      { kind: 'melhoria', text: 'Todo treinamento diz para quem é, na lista, no quadro e nos números. O público é gravado junto com o treinamento, e publicar confirma o nome das unidades e quantas pessoas recebem.' },
      { kind: 'melhoria', text: 'Adicionar colaborador pergunta a unidade, e a planilha diz quantas pessoas ficariam sem uma e deixa escolher para onde vão.' },
      { kind: 'melhoria', text: 'Na operação, Participantes passa a se chamar Colaboradores e mostra a unidade e o papel de cada pessoa. Administradores vira Administração, com os coordenadores e o histórico.' },
      { kind: 'melhoria', text: 'Na Biblioteca de vídeos da operação, o botão YouTube ou Vimeo adiciona um vídeo pelo link, sem precisar abrir o editor de um treinamento.' },
      { kind: 'correcao', text: 'Na Visão geral, os números de um treinamento contam só quem o recebe. Com uma unidade escolhida, o nome dela aparece junto do total.' },
      { kind: 'correcao', text: 'Na operação, a lista de participantes segue a unidade escolhida no menu.' },
      { kind: 'melhoria', text: 'O total de vídeos virou "Vídeos por pessoa": quantos cada um concluiu, em média, e quantos tem para ver.' },
      { kind: 'correcao', text: 'A operação edita o nome, o login e a senha dos administradores das empresas.' },
    ],
  },
  {
    version: '1.16.3', date: '01/12/2026', title: 'Autocadastro em três colunas',
    changes: [
      { kind: 'melhoria', text: 'No Autocadastro, quem está esperando, os links e a lista do RH ficam lado a lado, sem abas. Cada coluna rola sozinha.' },
    ],
  },
  {
    version: '1.16.2', date: '01/12/2026', title: 'Cartões menores em Conteúdos',
    changes: [
      { kind: 'melhoria', text: 'Em Conteúdos, na empresa e na operação, os cartões dos treinamentos ficam no tamanho dos de Meus treinamentos, e cabem mais por linha.' },
    ],
  },
  {
    version: '1.16.1', date: '01/12/2026', title: 'Excluir à vista',
    changes: [
      { kind: 'melhoria', text: 'O botão Excluir, em vermelho, fica em cada linha das listas de pessoas, na operação e no portal da empresa.' },
      { kind: 'novo', text: 'Excluir muitos de uma vez: marque as pessoas, ou todas as páginas na operação, e use o botão vermelho, que diz quantas são.' },
      { kind: 'melhoria', text: 'Excluir tira o acesso e tira a pessoa da lista, sem apagar nada: o andamento e os certificados ficam guardados e dá para reativar. Vale também para quem tem certificado.' },
      { kind: 'melhoria', text: 'A lista de colaboradores abre só com quem tem acesso. Os inativos aparecem no filtro Situação.' },
    ],
  },
  {
    version: '1.16.0', date: '01/12/2026', title: 'Administradores e exclusão de pessoas',
    changes: [
      { kind: 'novo', text: 'Tornar administrador: um participante passa a cuidar da empresa com o mesmo login, a mesma senha e o mesmo andamento. Vale para uma pessoa ou para várias selecionadas.' },
      { kind: 'novo', text: 'Remover da administração: o administrador volta a ser participante. A empresa nunca fica sem nenhum administrador ativo.' },
      { kind: 'novo', text: 'Excluir: apaga de vez a conta e o andamento de quem não deveria estar na lista, uma pessoa ou várias. O que ela escreveu no chat e nos comentários fica sem o nome.' },
      { kind: 'melhoria', text: 'Quem já tem certificado, ou uma denúncia em aberto, não é excluído, e a tela diz o motivo. O acesso pode ser inativado.' },
    ],
  },
  {
    version: '1.15.4', date: '01/12/2026', title: 'Nome do treinamento a um clique',
    changes: [
      { kind: 'melhoria', text: 'Clique no nome do treinamento para trocar, na grade ou dentro de Editar treinamento, esteja ele em rascunho, publicado ou encerrado. Enter, o ✓ ou clicar fora gravam na hora; Esc ou o ✕ desistem. Os participantes passam a ver o nome novo, e os certificados já emitidos ficam como estão.' },
      { kind: 'melhoria', text: 'Se o nome não puder ser salvo, o que foi digitado continua no campo, com o motivo, para tentar de novo.' },
      { kind: 'melhoria', text: 'No menu da gestão, a logo fica à esquerda e o nome da empresa à direita dela.' },
      { kind: 'correcao', text: 'No editor e na biblioteca, Esc gravava o nome digitado em vez de desfazer.' },
    ],
  },
  {
    version: '1.15.3', date: '01/12/2026', title: 'Acabamento do menu',
    changes: [
      { kind: 'correcao', text: 'No menu lateral da gestão, a medalha do plano estava esticada e o rodapé quebrava no meio das frases. A medalha voltou a ser quadrada, alinhada com a logo, e cada texto do rodapé fica em uma linha só.' },
    ],
  },
  {
    version: '1.15.2', date: '01/12/2026', title: 'Menu certo em janelas estreitas',
    changes: [
      { kind: 'correcao', text: 'Em janelas estreitas e alguns tablets, o menu lateral da gestão saía em linha e se embaralhava dentro da coluna. Agora fica em coluna, como no computador.' },
    ],
  },
  {
    version: '1.15.1', date: '01/12/2026', title: 'Nome da empresa inteiro no menu',
    changes: [
      { kind: 'melhoria', text: 'O menu lateral da gestão ficou um pouco mais largo. A logo e a medalha do plano ficam sempre no mesmo lugar, e o nome da empresa vem embaixo, sem quebrar no meio da palavra. Uma logo larga, que já traz o nome, aparece sozinha e maior.' },
    ],
  },
  {
    version: '1.15.0', date: '01/12/2026', title: 'Cada dia abre na sua data',
    changes: [
      { kind: 'novo', text: 'Liberação dos dias: cada treinamento escolhe entre tudo de uma vez, como sempre foi, e cada dia na sua data. O dia abre à meia-noite, no horário de Brasília, e os anteriores continuam abertos até a data limite.' },
      { kind: 'novo', text: 'A escolha aparece ao montar um treinamento novo, com uma miniatura de como fica, e na grade, ao lado das datas. Em cada coluna, a grade diz se o dia está aberto ou quando abre.' },
      { kind: 'novo', text: 'Para o participante, o dia que ainda não abriu aparece com cadeado e a data. Os vídeos, os jogos e os comentários dele não abrem nem pelo link direto.' },
      { kind: 'novo', text: 'Quem já viu tudo o que abriu sabe quando volta: a caixa do treinamento, a página dele e o botão Próximo dizem quando abre o próximo dia. A página aberta se atualiza sozinha na virada.' },
      { kind: 'novo', text: 'No Bronze, a escolha está em Usar este treinamento. Um treinamento duplicado leva a escolha do original.' },
      { kind: 'melhoria', text: 'Na Visão do participante, os dias que ainda não abriram têm um cadeado. Quem monta continua vendo todos.' },
      { kind: 'correcao', text: 'Um dia com slogan de mais de 120 letras não deixava publicar o treinamento. Agora vale o limite da tela, 160.' },
    ],
  },
  {
    version: '1.14.0', date: '01/12/2026', title: 'Cada plano com o que é dele',
    changes: [
      { kind: 'novo', text: 'O que é de outro plano agora aparece no portal do administrador com um cadeado na cor do plano: prata, ouro ou diamante. Um clique mostra o que é, em que plano está e o botão de upgrade.' },
      { kind: 'novo', text: 'Dá para entrar e experimentar: montar a grade, identidade visual, certificado, vídeos da empresa, comentários, chat e ranking abrem como demonstração, e nada do que for feito ali fica salvo. Nos jogos, dá para jogar um exemplo.' },
      { kind: 'novo', text: 'Fazer upgrade, no menu do administrador: os quatro planos lado a lado, com o que a empresa tem e o que falta.' },
      { kind: 'novo', text: 'No Bronze, os treinamentos são os que a SIPAT Online prepara. A empresa entra, vê a grade de cada dia e acompanha. Nome, datas, vídeos, capa, para quem é, publicar, encerrar, excluir e duplicar ficam com cadeado.' },
      { kind: 'novo', text: 'Treinamentos prontos da SIPAT Online, também no Bronze: a empresa vê a grade, diz em que dia começa e o treinamento vai ao ar.' },
      { kind: 'novo', text: 'A operação monta à vontade dentro de uma empresa Bronze e vê, no menu da empresa, o que o plano dela não tem.' },
      { kind: 'correcao', text: 'Jogos, ranking e comentários chegavam a empresas de planos que não os têm. Nada foi apagado: volta tudo com o upgrade.' },
    ],
  },
  {
    version: '1.13.4', date: '01/12/2026', title: 'Número da versão nas novidades',
    changes: [
      { kind: 'correcao', text: 'O pedido de ajuda pelo chat aparecia nas novidades como 1.13.0; o número certo é 1.13.3.' },
    ],
  },
  {
    version: '1.13.3', date: '01/12/2026', title: 'Pedir ajuda pelo chat',
    changes: [
      { kind: 'novo', text: 'Pedir ajuda, dentro do chat: a pessoa escolhe o assunto, conta o que aconteceu e a administração da empresa responde ali mesmo. Um número na bolinha avisa quando chega a resposta. Os colegas não veem.' },
      { kind: 'novo', text: 'Existe em toda empresa e em todos os planos: onde os grupos do chat estão desligados, a bolinha abre direto no pedido de ajuda.' },
      { kind: 'novo', text: 'Pedidos de ajuda, no chat do administrador: a fila de quem espera, do mais antigo ao mais novo, com a unidade, onde a pessoa estava e o aparelho que usava.' },
      { kind: 'novo', text: 'Suporte SIPAT Online, no chat do administrador: a empresa fala com a nossa equipe. De um pedido de participante, um toque pede suporte sobre ele, e a nossa resposta pode ser repassada à pessoa sem escrever de novo.' },
      { kind: 'novo', text: 'Na operação, o Chat ganhou a aba Suporte, com os pedidos de todas as empresas, e o menu mostra quantos esperam resposta.' },
      { kind: 'novo', text: 'Perguntas frequentes: a operação escreve, do zero ou a partir de um pedido respondido, e vê o que mais pedem. Elas aparecem no chat, por assunto, antes de a pessoa escrever.' },
      { kind: 'melhoria', text: 'O aviso do chat aparece ao abrir um grupo. Para pedir ajuda não é preciso confirmar nada.' },
    ],
  },
  {
    version: '1.12.5', date: '01/12/2026', title: 'Cadastro no celular',
    changes: [
      { kind: 'correcao', text: 'No celular, o autocadastro não deixa mais um vazio entre os campos e o botão: o formulário é um cartão do tamanho do que pede, como no computador.' },
    ],
  },
  {
    version: '1.12.4', date: '30/11/2026', title: 'Próximo segue a ordem do dia',
    changes: [
      { kind: 'melhoria', text: 'Na página do dia, o botão “Próximo vídeo” virou “Próximo” e segue a ordem da lista, seja vídeo ou jogo. Terminado ou pulado o jogo, vem o que está depois dele. No fim do dia, leva ao dia seguinte, começando pelo jogo quando o dia começa por um.' },
      { kind: 'melhoria', text: 'Em “Vídeos do dia”, a marcação acompanha a pessoa também nos jogos.' },
      { kind: 'correcao', text: 'Antes de o vídeo começar, sobrava uma pílula vazia entre os botões.' },
      { kind: 'correcao', text: 'Na Visão do participante da grade, abrir um jogo pela lista pausa o vídeo, como para o participante.' },
    ],
  },
  {
    version: '1.12.3', date: '30/11/2026', title: 'Imagens mais leves',
    changes: [
      { kind: 'melhoria', text: 'As imagens chegam bem menores ao navegador: capa do login, logo, capas dos treinamentos, miniaturas e jogos abrem mais rápido, principalmente em internet fraca.' },
      { kind: 'melhoria', text: 'A capa e a logo da empresa ficam guardadas no navegador e não são baixadas de novo a cada visita.' },
    ],
  },
  {
    version: '1.12.1', date: '30/11/2026', title: 'Plano e limite num clique',
    changes: [
      { kind: 'melhoria', text: 'Na lista de empresas, clicar no plano (ou na quantidade de pessoas) abre uma janela para mudar o plano e o limite de uma vez.' },
    ],
  },
  {
    version: '1.12.0', date: '30/11/2026', title: 'Meus treinamentos em caixas',
    changes: [
      { kind: 'novo', text: 'Meus treinamentos mostra cada treinamento numa caixa: a capa, as datas, quanto já foi assistido e um botão com o próximo passo (Começar, Continuar ou Rever).' },
      { kind: 'novo', text: 'Filtro no topo: todos, em andamento, para fazer, em breve, concluídos ou encerrados, com quantos há de cada um.' },
      { kind: 'novo', text: 'Cada treinamento tem a sua página, com a capa, o nome e os dias dele. “Meus treinamentos”, no alto, volta para as caixas.' },
      { kind: 'novo', text: '“Continue de onde parou”, no topo, e a bola de cada caixa abrem direto o vídeo da vez, já tocando.' },
      { kind: 'novo', text: 'A foto da pessoa aparece ao lado da saudação e leva ao Meu perfil. Quem não tem foto vê as iniciais e o convite para escolher uma.' },
      { kind: 'novo', text: 'O ranking dos jogos mostra a foto de cada pessoa. Se a empresa escolheu mostrar só o primeiro nome, cada um vê só a própria foto.' },
      { kind: 'melhoria', text: 'O link de um treinamento leva direto à página dele. Dentro de um treinamento, o “voltar” do dia e o círculo da barra lateral são os daquele treinamento.' },
      { kind: 'correcao', text: 'No celular, a página ficava mais larga que a tela (e a barra de baixo sumia) quando um vídeo mais à frente na fileira tinha curtida.' },
      { kind: 'correcao', text: 'Com dois treinamentos que têm um assunto de mesmo nome, abrir o dia leva ao treinamento certo.' },
    ],
  },
  {
    version: '1.11.1', date: '30/11/2026', title: 'Senha mais fácil no autocadastro',
    changes: [
      { kind: 'melhoria', text: 'No autocadastro, a pessoa cria a senha que quiser, com 6 caracteres ou mais. Só não pode ser igual ao login.' },
      { kind: 'melhoria', text: 'O cadastro pela tela de login aguenta um auditório inteiro ao mesmo tempo, com todos na mesma internet.' },
    ],
  },
  {
    version: '1.11.0', date: '30/11/2026', title: 'Cadastro pela tela de login e empresas mais fáceis de ajustar',
    changes: [
      { kind: 'novo', text: 'Quem ainda não tem login pede o acesso na própria tela de login da empresa, em “Fazer meu cadastro”. Não precisa de chave: a pessoa monta o crachá, entra na lista de espera e só passa quando a empresa libera.' },
      { kind: 'novo', text: 'Em Autocadastro, na aba Links, a empresa liga ou desliga o cadastro pela tela de login e escolhe o que pedir. Se a fila encher de desconhecidos, dá para recusar todos de uma vez.' },
      { kind: 'melhoria', text: 'Quem chega por um link vencido, encerrado ou sem vagas continua sem chave e vai para a lista de espera.' },
      { kind: 'melhoria', text: 'Num treinamento publicado, salvar e atualizar os participantes são a mesma coisa: “Salvar e atualizar participantes” faz os dois, em sequência. Sair salvando e abrir o editor também.' },
      { kind: 'novo', text: 'Na lista de empresas, a coluna de participantes mostra o limite total de pessoas, e o menu de cada empresa muda o plano e o limite.' },
      { kind: 'melhoria', text: 'A prévia do certificado aparece no formato da folha gerada (A4 em pé), e o emblema não tem mais o círculo dourado em volta.' },
    ],
  },
  {
    version: '1.10.1', date: '30/11/2026', title: 'Autocadastro pelo link da empresa',
    changes: [
      { kind: 'novo', text: 'Autocadastro: a empresa cria um link com chave de acesso, prazo e vagas, e as pessoas se cadastram sozinhas, no celular ou no computador, já com a foto. A tela monta um crachá com a logo e a cor da empresa.' },
      { kind: 'novo', text: 'O link não dá entrada, só deixa pedir. A empresa vê cada pessoa com a foto, na hora em que ela se cadastra, e libera ou recusa. Quem não foi liberado não vê vídeo, foto nem dado de ninguém; recusado, o que enviou é apagado na hora.' },
      { kind: 'novo', text: 'Lista do RH: com o login e o nome de quem trabalha na empresa, cada pedido é conferido sozinho. Quem bate é liberado de uma vez; quem não bate aparece com o motivo. Se quiser, a empresa deixa quem está na lista entrar na hora.' },
      { kind: 'novo', text: 'O link pronto para entregar: copiar, baixar o QR Code ou imprimir um cartaz A4. Um link pode já trazer a unidade e o setor, e trocar a chave encerra na hora um link que vazou.' },
      { kind: 'novo', text: 'Se alguém tentar adivinhar nomes e logins por um link, ele se protege: ninguém mais entra direto por ele até a empresa olhar.' },
      { kind: 'melhoria', text: 'No início do participante, o ranking dos jogos fica dentro da caixa verde também antes do primeiro vídeo.' },
    ],
  },
  {
    version: '1.9.3', date: '30/11/2026', title: 'Som no chat e comentários mais compactos',
    changes: [
      { kind: 'novo', text: 'O chat toca um acorde quando um grupo que estava em dia recebe mensagem. Toca uma vez só, até a pessoa ler, e nunca durante um vídeo. O sininho no topo do chat liga e desliga o som.' },
      { kind: 'melhoria', text: 'Comentários dos vídeos com menos espaço vazio. O aviso sobre o que não escrever agora fica só no Aviso de privacidade.' },
    ],
  },
  {
    version: '1.9.2', date: '30/11/2026', title: 'Meus dados em PDF',
    changes: [
      { kind: 'melhoria', text: 'Em Meu perfil, “Baixar meus dados” gera um PDF para ler e imprimir, no lugar do arquivo JSON.' },
    ],
  },
  {
    version: '1.9.1', date: '30/11/2026', title: 'Capa do certificado e adicionar participantes',
    changes: [
      { kind: 'correcao', text: 'A capa do certificado aparece inteira, de ponta a ponta. Antes, uma faixa larga como a recomendada (1600 × 220 px) perdia as laterais.' },
      { kind: 'melhoria', text: 'Na empresa, a operação tem o botão “Adicionar participantes”: uma pessoa de cada vez ou pela planilha.' },
    ],
  },
  {
    version: '1.9.0', date: '30/11/2026', title: 'Limite de acessos, níveis nos jogos e ranking aberto',
    changes: [
      { kind: 'novo', text: 'Limite de acessos por empresa: a operação define quantas pessoas podem entrar, como foi vendido. Vale no cadastro, na planilha e ao reativar alguém. Administradores e inativos não contam, e quem já está dentro nunca perde o acesso.' },
      { kind: 'novo', text: 'A empresa vê quantos dos acessos contratados estão em uso.' },
      { kind: 'novo', text: 'Jogos nos níveis fácil, médio e difícil. Na biblioteca, “Criar no nível…” faz o mesmo jogo em outro nível. Os jogos que já existiam são médios e continuam iguais.' },
      { kind: 'novo', text: 'O ranking dos jogos abre para todos. Quem ainda não tem pontos vê o próprio cartão com 0 pontos, e só entra na lista ao pontuar.' },
      { kind: 'melhoria', text: 'O botão do ranking é prata e fica dourado para quem concluiu o treinamento.' },
      { kind: 'correcao', text: 'O banner do certificado aparece também nos certificados emitidos antes de ele ser enviado.' },
    ],
  },
  {
    version: '1.8.0', date: '29/11/2026', title: 'Curtir os vídeos',
    changes: [
      { kind: 'novo', text: 'Ao lado do nome de cada vídeo, o botão Curtir, com um coração e quantos colegas já curtiram. Não existe “não curti”: tocar de novo desfaz.' },
      { kind: 'novo', text: 'Feedback do vídeo: ao curtir, uma caixinha pergunta o que a pessoa achou. Ela aparece a cada curtida enquanto o feedback estiver vazio, some sozinha e não cobre o vídeo. O feedback é só da pessoa e da operação, separado dos comentários do vídeo.' },
      { kind: 'novo', text: 'Na lista de vídeos do treinamento, os vídeos curtidos ganham um coração, e os que têm feedback um balão. Passando o mouse, aparece o feedback que a pessoa deixou.' },
      { kind: 'novo', text: 'Curtir comentários: cada comentário e cada resposta embaixo do vídeo tem um coração com quantos colegas curtiram.' },
      { kind: 'melhoria', text: 'Os comentários embaixo do vídeo ficaram mais bonitos: cada conversa no seu cartão, as respostas destacadas, o nome e a hora na mesma linha.' },
      { kind: 'melhoria', text: 'Os comentários abrem bem mais rápido em empresas que comentam muito: num vídeo com milhares de comentários, de 0,1 s para 0,02 s.' },
      { kind: 'novo', text: 'Curtidas dos vídeos, no menu da operação: os vídeos mais curtidos em todas as empresas ou em uma, por período, com curtidas por dia, a taxa de curtida de quem assistiu, os feedbacks, os comentários de cada vídeo, o ranking dos comentários mais curtidos, onde mais curtiram e os vídeos muito vistos e pouco curtidos.' },
    ],
  },
  {
    version: '1.7.0', date: '29/11/2026', title: 'Comentários nos vídeos e Meu perfil',
    changes: [
      { kind: 'novo', text: 'Embaixo de cada vídeo, os participantes comentam, contam uma experiência e respondem uns aos outros. Só quem é da empresa e tem o treinamento vê.' },
      { kind: 'novo', text: 'Comentários, no menu da empresa: a administração lê tudo num lugar só, responde com a marca “Administração”, remove, analisa denúncias e silencia quem desrespeita. Um número no menu avisa o que espera resposta.' },
      { kind: 'novo', text: 'As perguntas sem resposta ficam numa aba própria, para nenhuma se perder.' },
      { kind: 'novo', text: 'Os comentários passam pelo mesmo filtro do chat: palavras bloqueadas, links e textos que travam o celular não entram. Racismo, assédio e ameaça denunciados saem da tela na hora.' },
      { kind: 'novo', text: 'Cada empresa liga ou desliga os comentários quando quiser. Valem em todos os planos.' },
      { kind: 'novo', text: 'Meu perfil: cada pessoa tem a sua página no menu para escolher a foto, ver o cadastro e baixar os próprios dados.' },
      { kind: 'melhoria', text: 'A foto saiu de dentro do chat: agora é da pessoa, e aparece nos comentários e no chat, mesmo na empresa que não usa o chat.' },
      { kind: 'melhoria', text: 'Quem está escrevendo um comentário não é levado para o próximo vídeo no meio da frase.' },
    ],
  },
  {
    version: '1.6.3', date: '29/11/2026', title: 'Treinamento publicado atualiza para todos',
    changes: [
      { kind: 'correcao', text: 'Vídeos e jogos colocados num treinamento publicado chegam aos participantes ao sair do editor, também nos dias que alguém já começou. O que cada pessoa já fez continua valendo.' },
      { kind: 'correcao', text: 'Colocar ou tirar um vídeo no editor não empurra mais os jogos para outro dia.' },
      { kind: 'novo', text: 'Num treinamento publicado, “Atualizar participantes” entrega de novo o que está salvo.' },
      { kind: 'correcao', text: 'No ranking dos jogos, um nome de empresa muito longo esticava a tela: no celular o texto saía cortado e no computador o cartão dourado ficava por baixo do pódio. Agora o nome termina em “…” e tudo fica no lugar.' },
    ],
  },
  {
    version: '1.6.2', date: '29/11/2026', title: 'Título do dia como foi escrito',
    changes: [
      { kind: 'correcao', text: 'Na tela do participante, o título de cada dia aparece como a empresa escreveu, sem repetir “Dia 1” na frente. O número do dia continua no círculo ao lado.' },
    ],
  },
  {
    version: '1.6.1', date: '29/11/2026', title: 'Player de vídeo e fotos dos treinamentos',
    changes: [
      { kind: 'melhoria', text: 'Na tela do participante, cada treinamento aparece com a capa cadastrada em Conteúdos. Sem capa, fica o quadro verde, como lá.' },
      { kind: 'melhoria', text: 'Com muitos treinamentos, a fileira desliza para o lado com uma barra verde, e no celular o treinamento escolhido já aparece à vista.' },
      { kind: 'melhoria', text: 'Os dias do treinamento começam fechados, menos o dia a assistir agora. Um toque na seta abre ou fecha qualquer dia.' },
      { kind: 'melhoria', text: 'O player de vídeo ganhou o visual do ranking: botão de play dourado, barra de controles escura e linha do tempo dourada, com os jogos marcados nela.' },
      { kind: 'melhoria', text: 'Quem tenta pular a parte ainda não assistida vê o aviso em cima do vídeo, também em tela cheia.' },
      { kind: 'novo', text: 'No celular, dois toques no lado esquerdo do vídeo voltam 10 segundos, e a tela não apaga enquanto o vídeo toca.' },
      { kind: 'melhoria', text: 'Um treinamento liberado antes de existirem os dias aparece no mesmo formato dos outros, com cada parte num bloco.' },
      { kind: 'melhoria', text: 'O chat ficou mais fácil de ler: mensagens com borda sobre um fundo mais escuro, horários, datas e botões em cores mais fortes.' },
    ],
  },
  {
    version: '1.6.0', date: '29/11/2026', title: 'Chat da empresa e aviso de privacidade',
    changes: [
      { kind: 'novo', text: 'Chat entre os colaboradores, no plano Diamante: um grupo geral da empresa e um grupo por unidade. Abre pela bolinha verde no canto da tela.' },
      { kind: 'novo', text: 'A operação liga o chat por empresa e por unidade, entra em qualquer grupo como “Equipe SIPAT Online” e mantém a lista de palavras bloqueadas.' },
      { kind: 'novo', text: 'A administração da empresa modera: remove mensagens, analisa denúncias, silencia quem desrespeita e consulta a auditoria do que foi feito.' },
      { kind: 'novo', text: 'O chat recusa links e mensagens feitas para travar o celular, e tira caracteres invisíveis usados para driblar o filtro.' },
      { kind: 'novo', text: 'Denúncia anônima por tipo: racismo, assédio e ameaça ocultam a mensagem na hora e a preservam para apuração.' },
      { kind: 'novo', text: 'A operação exporta as conversas em Excel, de uma data a outra, com motivo e código de integridade, e tem um guia do que fazer em cada caso, com a lei.' },
      { kind: 'novo', text: 'Cada pessoa pode escolher uma foto de perfil e baixar os próprios dados.' },
      { kind: 'novo', text: 'Aviso legal e de privacidade (LGPD), no rodapé do login e do menu.' },
    ],
  },
  {
    version: '1.5.2', date: '29/11/2026', title: 'Testar o jogo antes de adicionar',
    changes: [
      { kind: 'correcao', text: 'No editor do treinamento, o teste de um jogo aberto pela janela “Adicionar jogo” não respondia aos cliques. Agora o jogo abre sozinho na tela e, ao fechar, a escolha volta como estava.' },
    ],
  },
  {
    version: '1.5.1', date: '29/11/2026', title: 'Editor do treinamento mais limpo',
    changes: [
      { kind: 'melhoria', text: 'No editor do treinamento, “Novo jogo” fica ao lado de “Novo vídeo”. O jogo entra no fim da aula e as setas da lista levam para onde você quiser.' },
      { kind: 'melhoria', text: '“Jogo no meio do vídeo” fica numa barra em cima da prévia e vale para o vídeo que estiver selecionado: pause no momento que quiser e adicione.' },
      { kind: 'melhoria', text: 'A barra da direita e a janela “Atividades e perguntas” saíram do editor. O que elas faziam está na lista e em cima da prévia, num lugar só.' },
      { kind: 'melhoria', text: 'O que você move na lista continua selecionado, com as setas à mão para o próximo passo.' },
      { kind: 'melhoria', text: 'Um vídeo com jogo no meio mostra isso na lista: uma linha embaixo dele com o minuto e o nome do jogo.' },
      { kind: 'melhoria', text: 'As setas e o “×” de cada linha aparecem só na linha selecionada, para um clique na lista não tirar um vídeo sem querer. Tirar um vídeo que tem jogos no meio pede confirmação.' },
      { kind: 'melhoria', text: 'As notas de versão ficaram mais sóbrias: fundo claro, com o verde só nos três números da versão.' },
      { kind: 'correcao', text: 'No editor, um jogo entra uma vez só em cada dia e cada dia leva até 5 jogos, como no quadro do treinamento. Antes o editor deixava repetir e o quadro mostrava só um.' },
      { kind: 'correcao', text: 'As notas de versão e o ranking dos jogos mostram a marca nova do SIPAT Online, a mesma do ícone da aba.' },
      { kind: 'correcao', text: 'O quadro “Como ler o número da versão” lê certo uma versão com sufixo, como a do ambiente de testes.' },
    ],
  },
  {
    version: '1.5.0', date: '29/11/2026', title: 'Jogos por tipo e notas de versão',
    changes: [
      { kind: 'novo', text: 'Jogos e perguntas abre em quadrados, um para cada tipo de jogo. Clicar em um mostra só os jogos daquele tipo.' },
      { kind: 'novo', text: 'No editor do treinamento, o vídeo selecionado oferece um jogo no meio dele (você escolhe o momento) ou depois dele, e cada aula oferece um jogo no fim.' },
      { kind: 'novo', text: 'Para o participante, os jogos que ficam entre os vídeos e depois deles aparecem na lista “Vídeos do dia”, no lugar em que acontecem, e um toque já abre o jogo.' },
      { kind: 'melhoria', text: 'Quando um vídeo termina e há um jogo depois dele, o jogo abre primeiro; a contagem para o próximo vídeo só começa quando o jogo fecha.' },
      { kind: 'novo', text: 'Esta página: o histórico de todas as versões, aberta pelo número da versão no login e no menu.' },
      { kind: 'melhoria', text: 'A linha de cada jogo ficou mais limpa: Testar e Editar à vista, o troféu liga o ranking e o resto fica no menu de três pontos.' },
      { kind: 'melhoria', text: 'O formulário do jogo começa pelo tipo e mostra só os assuntos escolhidos.' },
      { kind: 'melhoria', text: 'Dá para testar um jogo antes de colocá-lo no treinamento, e buscar por nome em todos os tipos.' },
    ],
  },
  {
    version: '1.4.2', date: '29/11/2026', title: 'Login da operação',
    changes: [
      { kind: 'correcao', text: 'O endereço da operação sempre entra como operação, mesmo quando a tela foi carregada com a aparência de uma empresa.' },
    ],
  },
  {
    version: '1.4.1', date: '29/11/2026', title: 'Contagem do monitor de vídeos',
    changes: [
      { kind: 'correcao', text: 'A travada que levou o vídeo a vir pelo nosso servidor é contada mesmo quando a qualidade baixa na mesma troca.' },
    ],
  },
  {
    version: '1.4.0', date: '29/11/2026', title: 'Vídeo que não para: caminho reserva pelo servidor',
    changes: [
      { kind: 'novo', text: 'Quando o armazenamento dos vídeos não responde na rede da pessoa, o vídeo vem pelo nosso servidor, sem ela precisar fazer nada.' },
      { kind: 'novo', text: 'O servidor guarda uma cópia dos vídeos, e um vídeo novo entra nessa cópia assim que termina de ser convertido.' },
      { kind: 'novo', text: 'O monitor de desempenho mostra por qual caminho cada vídeo chegou.' },
      { kind: 'melhoria', text: 'As capas dos treinamentos carregam mais rápido: vão no tamanho em que aparecem e ficam guardadas no navegador.' },
      { kind: 'correcao', text: 'Um vídeo tocando no cartão da biblioteca não estica mais a tela no celular.' },
      { kind: 'correcao', text: 'A página Conteúdos da empresa mostra só os treinamentos.' },
    ],
  },
  {
    version: '1.3.1', date: '28/11/2026', title: 'Certificado em pé',
    changes: [
      { kind: 'correcao', text: 'Conferência automática de que o certificado sai em uma página A4 em pé.' },
    ],
  },
  {
    version: '1.3.0', date: '28/11/2026', title: 'Ranking dos jogos',
    changes: [
      { kind: 'novo', text: 'Ranking dos jogos da empresa: os jogos marcados com “Vale para o ranking” guardam a melhor pontuação de cada pessoa.' },
      { kind: 'novo', text: 'O participante vê a sua posição no cartão de boas-vindas e numa página própria do ranking.' },
      { kind: 'novo', text: 'Ao terminar um jogo, a pessoa diz se gostou. A operação vê como cada jogo e cada pergunta está indo.' },
      { kind: 'novo', text: 'O certificado passou a ser A4 em pé, no PDF e na prévia do modelo.' },
      { kind: 'melhoria', text: 'Os jogos ganharam o visual do ranking: palco verde, dourado e estrelas.' },
      { kind: 'melhoria', text: 'As telas da operação e da gestão chegam de forma mais suave.' },
    ],
  },
  {
    version: '1.2.4', date: '28/11/2026', title: 'Planos como no site',
    changes: [
      { kind: 'correcao', text: 'Todo plano monta o próprio treinamento. No Bronze, cada dia é um módulo pronto, inteiro.' },
      { kind: 'correcao', text: 'As instruções do jogo da memória servem para qualquer assunto, não só equipamentos de proteção.' },
    ],
  },
  {
    version: '1.2.3', date: '28/11/2026', title: 'Lista de empresas',
    changes: [
      { kind: 'melhoria', text: 'A lista de empresas abre mostrando as ativas.' },
    ],
  },
  {
    version: '1.2.2', date: '28/11/2026', title: 'Empresas inativas',
    changes: [
      { kind: 'correcao', text: 'Um vídeo que já está em um dia não pode ser colocado em outro.' },
      { kind: 'correcao', text: 'Uma empresa inativa sai dos números do topo, vai para o fim da lista e aparece como desligada.' },
    ],
  },
  {
    version: '1.2.1', date: '28/11/2026', title: 'Ligar e desligar empresa',
    changes: [
      { kind: 'novo', text: 'Uma empresa pode ser desligada e religada pelo menu dela. Desligada, o endereço dela para de responder.' },
    ],
  },
  {
    version: '1.2.0', date: '28/11/2026', title: 'Certificados por unidade, setor e pessoa',
    changes: [
      { kind: 'novo', text: 'O PDF de cada certificado fica guardado, organizado por empresa, unidade, setor, pessoa e data.' },
      { kind: 'novo', text: 'A Visão geral tem a coluna Certificado, e o certificado abre no navegador.' },
      { kind: 'novo', text: 'A operação vê os certificados de todas as empresas.' },
      { kind: 'novo', text: 'A Identidade visual tem duas abas: o portal e o modelo do certificado.' },
      { kind: 'melhoria', text: 'Um dia do treinamento recebe vídeos também por um menu, além de arrastar.' },
      { kind: 'melhoria', text: 'A Visão geral aguenta empresas de 5.000 pessoas sem demorar.' },
      { kind: 'correcao', text: 'Qualquer imagem PNG, JPEG ou WebP é ajustada ao certificado, e cada recusa diz o motivo.' },
    ],
  },
  {
    version: '1.1.0', date: '27/11/2026', title: 'Rascunho que salva sozinho e visão do participante',
    changes: [
      { kind: 'novo', text: 'O rascunho do treinamento salva sozinho.' },
      { kind: 'novo', text: '“Visão do participante” mostra o dia exatamente como a pessoa vai ver, em tela cheia.' },
      { kind: 'novo', text: 'Os jogos são arrastados para os dias e movidos entre os vídeos, como os vídeos.' },
      { kind: 'novo', text: 'Todo player oferece o vídeo em 1080p, como o participante recebe.' },
      { kind: 'melhoria', text: 'O filtro de fase ficou só com Rascunho, Publicado e Encerrado.' },
      { kind: 'melhoria', text: 'Um vídeo aparece como “Enviando” na biblioteca enquanto sobe.' },
      { kind: 'correcao', text: 'Cada jogo de um dia fica entre os vídeos, no lugar em que o participante o recebe.' },
      { kind: 'correcao', text: 'Um treinamento encerrado continua na lista, com o aviso de que foi encerrado.' },
    ],
  },
  {
    version: '1.0.1', date: '27/11/2026', title: 'Painel de monitoramento',
    changes: [
      { kind: 'correcao', text: 'O painel de monitoramento do servidor deixou de voltar para o login.' },
    ],
  },
  {
    version: '1.0.0', date: '27/11/2026', title: 'A plataforma no ar',
    changes: [
      { kind: 'novo', text: 'Primeira versão em produção: portal de cada empresa, treinamentos em dias com vídeos e jogos, e a área do participante.' },
      { kind: 'novo', text: 'Empresa organizada por unidade e setor, com o treinamento chegando sozinho a quem é dele.' },
      { kind: 'novo', text: 'Biblioteca de vídeos, certificados, identidade visual por empresa e a operação da plataforma.' },
    ],
  },
];

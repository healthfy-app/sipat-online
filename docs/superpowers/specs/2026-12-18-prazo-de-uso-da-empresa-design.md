# Prazo de uso da empresa: 30 dias de SIPAT e acervo para sempre

Data: 2026-12-18 · Pedido: RAFA-0009 (17/12 e complemento de 18/12, do Rafa Palma) · Branch: `feat/rafa-0009-prazo-da-empresa`

## Por quê

O Rafa Palma precisa, com frequência, mandar a um cliente a prova de que uma SIPAT de anos atrás aconteceu: relatórios, planilhas e certificados. A Damare passou por auditoria e precisou disso. Em 4 sistemas diferentes, cada SIPAT ficou num formato e num lugar.

O que ele pediu:
- a compra dá **30 dias** para a empresa programar e fazer a SIPAT;
- vencido o prazo, os usuários perdem o acesso, mas o gestor da empresa ("só um administrador, os usuários não") continua entrando **para sempre**, para ver e baixar as evidências ("acesso vitalício aos relatórios");
- esse administrador não cria treinamento novo nem reativa treinamento concluído;
- o controle é automático, com uma chave manual para casos atípicos (mensagem de 17/12). A Damare, por exemplo, fica aberta até o Carnaval de 2027 para mais um treinamento;
- nada muda nas SIPATs de dezembro que estão em andamento.

Do usuário (18/12/2026):
- a empresa volta para uma nova SIPAT pelos **dois caminhos**: a operação reabre à mão, e a compra pelo site reabre a **mesma** empresa;
- o prazo é **uma data na empresa**, não uma tabela de períodos.

## Como é hoje (dev em 323b85b; produção 1.59.5 lida em 18/12/2026)

- Não existe prazo por empresa. "30 dias de acesso" está só nos textos do site, dos e-mails e dos orçamentos (`OrderWords.cs:47`, `Plans.tsx`, `Faq.tsx`, `OrderSummary.tsx`, `QuotePdf.cs`).
- A única chave é `IsActive` ("Inativar empresa"). Com ela desligada, o `TenantResolutionMiddleware` responde 404 a tudo no endereço da empresa, inclusive ao administrador.
- "Concluído" é só um rótulo da tela (`sipatPhase.ts`). O servidor tem Draft, Published e Cancelled.
  - Depois do fim, o colaborador continua assistindo: `DayOpening` e `EfLessonMediaStore` não olham `EndsAt`.
  - O administrador e o coordenador (Prata ou acima) mudam a data, reativam (Cancelled → Draft) e duplicam.
  - "Usar este treinamento" não tem trava de plano nem de quantidade.
- As provas que a empresa já tem:
  - a Visão geral com o "Baixar relatório Excel", montado no navegador;
  - a planilha de Colaboradores (CSV);
  - os Certificados com Ver, Baixar e "Baixar todos" (ZIP). Os PDFs são guardados no R2 pelo `CertificateArchiveWorker`.
  - Excluir um treinamento apaga o progresso e os jogos das pessoas; os certificados ficam.
- Compra pelo site: `PlaceSiteOrder` → pagamento (`SettlePayment` → `PaidOrder`, Entrada Waiting → Allowed) → o comprador cria a senha → `ActivateSiteOrder` → `SiteCompanyOpener` cria a empresa e o administrador.
  - O pedido sempre cria uma empresa nova; um endereço que já existe é recusado (`KeyTaken`).
  - Boleto: a operação pode liberar a entrada antes de o pagamento cair.
- A spec de 21/11 (`2026-11-21-cobranca-assinatura-design.md`) propunha contratos com "somente leitura" e nunca foi construída. Esta substitui a parte de vencimento dela.

## Objetivos

1. Cada empresa tem uma data **"Aberta até"**. Sem data, a empresa não tem prazo.
2. Até essa data (inclusive, no horário de Brasília), a empresa funciona como hoje.
3. Depois dela, a empresa fica **Encerrada**:
   - só os administradores entram, e só para ler e baixar;
   - colaboradores e coordenadores não entram;
   - é assim para sempre, até alguém pôr uma data nova.
4. A operação põe, muda e tira a data, com registro de quem mudou e por quê.
5. A compra pelo site põe a data na empresa que nasce e, numa renovação, reabre a mesma empresa.
6. Ao subir, nenhuma empresa existente muda.

## Fora deste projeto

- **"Liberação de datas"** (como os dias abrem): os sócios ainda vão alinhar.
- **Plano mensal ou recorrente** (RAFA-0001): a data foi pensada para servir a ele depois.
- **E-mail de aviso antes de vencer**: por enquanto, o aviso é a faixa no painel.
- ~~**Certificado para o colaborador depois do prazo**~~: mudou em 19/12/2026, a pedido do usuário. Colaboradores e coordenadores continuam entrando numa empresa encerrada, só para ver, emitir e baixar os próprios certificados (`ClosedCompany.CollaboratorsLet`); a sessão diz `closedUntil` e a tela mostra só isso. Onde este documento diz que o login deles é recusado, vale esta linha.
- **Documento novo de evidência** (por exemplo, um dossiê da SIPAT em PDF): o pedido é manter acesso ao que já existe.

## O que não pode acontecer

- Uma empresa em andamento em dezembro ser cortada.
- O administrador perder o acesso às provas, como acontece hoje com o Inativar.
- Uma renovação pelo site criar uma segunda empresa ou um segundo endereço.
- Uma escrita passar numa empresa encerrada porque uma rota nova esqueceu a trava. A trava é por padrão, não por rota.
- O navegador decidir que a empresa está aberta: quem decide é o servidor.
- A operação ficar presa: ela entra e mexe em empresa encerrada como hoje.

## Abordagens consideradas

- **A. Uma data na empresa (`AccessUntil`).** Escolhida pelo usuário em 18/12.
  - Todos mexem na mesma data: o pagamento no site, a criação pela operação e a mudança à mão.
  - O histórico fica na trilha de auditoria. As compras já ficam nos pedidos do site e nas vendas diretas do Gestor financeiro.
  - É a forma mais simples e mais barata.
- **B. Períodos de uso**: uma tabela com início, fim e origem de cada período. Dá o histórico de SIPATs na OPS e prepara o plano mensal, mas é uma tabela e uma tela a mais, repetindo o que pedidos e vendas já guardam. Não escolhida.
- **C. Reaproveitar o `IsActive`.** Descartada: tira o portal do ar até para o administrador.

## O desenho

### 1. Dado

- O tenant ganha `AccessUntil` (`date`, aceita nulo), que é o último dia aberto no calendário de Brasília. Uma migração só, e as empresas existentes ficam com nulo.
- **Encerrada** = `AccessUntil` preenchido e hoje em Brasília depois dele. Vira à meia-noite de Brasília, sem rotina agendada: é só uma comparação de data, feita a cada pedido. O fuso é o mesmo de "Cada dia na sua data".
- A data vai para o cache do endereço da empresa (`TenantHostCache` / configurações da empresa), junto do plano, e é limpa quando muda, como o `IsActive`.
- `IsActive` continua como está, para bloqueio total, e vale acima de tudo: uma empresa inativa responde 404 com ou sem prazo.

### 2. Quem põe a data

| Momento | Data |
| --- | --- |
| Empresa que nasce de compra no site | dia em que ela **abre** + 30: na criação, se já está liberada (pagamento confirmado); no boleto que espera, quando a entrada vira Allowed (pagamento ou liberação da operação), e não quando o comprador cria a senha com a empresa ainda fechada |
| Renovação pelo site, quando o pagamento é confirmado ou a operação libera a entrada | o maior entre hoje e a data atual, + 30 |
| Empresa criada pela operação ("Nova empresa") | campo "Aberta até", já preenchido com hoje + 30; pode trocar a data ou marcar "Sem prazo" |
| Operação, em "Prazo de uso" no menu da empresa | qualquer data (inclusive no passado, para encerrar já) ou "Sem prazo", com um motivo curto opcional |

- Toda mudança vai para a trilha de auditoria (`tenant.access_until`), com a data anterior, a nova, quem mudou (`site` ou o operador) e a origem (compra, renovação, operação e o motivo).
- "Marcar como demonstração" não mexe na data. A operação põe "Sem prazo" se quiser.

### 3. Empresa ativa

- Tudo funciona como hoje.
- **Nenhum treinamento passa do prazo**: criar, mudar datas, publicar, "Usar este treinamento" e duplicar recusam no servidor um fim depois de `AccessUntil`, e a tela já limita o calendário. Isso vale para a empresa e para o coordenador. A operação pode passar do prazo.
- **Faixa nos últimos 7 dias**, para administradores: "Sua SIPAT fica aberta até 15/01/2027. Depois disso, os relatórios e certificados continuam aqui para você." com o botão "Fazer outra SIPAT" (renovação, item 6).

### 4. Empresa encerrada

**Colaboradores e coordenadores**
- O login é recusado com a mensagem "A SIPAT da {empresa} terminou em {dd/mm/aaaa}." Não é erro de senha nem página de portal indisponível.
- Quem já está logado perde a sessão no pedido seguinte e cai na mesma mensagem. O vídeo que estiver tocando para na próxima chamada ao servidor.
- O autocadastro, os links de convite e a tela de login de cadastro param de aceitar pessoas. A tela de login do endereço continua no ar, porque o administrador entra por ela.

**Administradores** (todos os do papel ClientAdmin; leitura minha de "só um administrador, os usuários não")
- Entram e veem tudo o que veem hoje no painel: Visão geral com o Excel, Colaboradores com a planilha, Certificados com Ver, Baixar e "Baixar todos", Conteúdos e a grade de cada treinamento, Curtidas, Comentários e Ranking. Dá para trocar a unidade em "Vendo".
- Nada muda nos dados. As escritas recusadas são:
  - criar, editar, publicar, encerrar, reativar, excluir e duplicar treinamento;
  - "Usar este treinamento";
  - incluir, importar, editar, promover, inativar e excluir pessoas;
  - autocadastro;
  - identidade visual;
  - vídeos da empresa;
  - capa;
  - jogos.
- Continuam valendo:
  - entrar e sair;
  - trocar a própria senha;
  - o pedido de ajuda e o chat com a SIPAT Online;
  - pedir a renovação (item 6);
  - os downloads.
- O lado de participante do administrador (o `/learning`) fecha como o dos colaboradores. Ele entra pelo painel.
- Uma faixa fixa no alto de todas as páginas diz "SIPAT encerrada em {data} · os relatórios e certificados ficam guardados aqui." com o botão "Fazer outra SIPAT".
- Botões e menus de escrita aparecem com cadeado e, ao clicar, explicam o motivo. Segue o padrão dos planos travados (aparece, travado), em cinza neutro, não no metal de plano.

**Operação**
- Entra ("Entrar como administrador") e mexe em tudo, como hoje.
- A tela mostra a faixa de encerrada, mas sem travas para ela.

**O que continua rodando no servidor**
- A emissão automática de certificados e o arquivo no R2 continuam para quem concluiu antes do prazo.
- Nada é apagado.

### 4b. Treinamento que terminou fica congelado (decisão do usuário, 18/12/2026)

Rafa: o administrador não "reativa treinamentos que já estão concluídos". O usuário escolheu "congela sempre": isso vale também com a empresa aberta e depois de uma renovação, para a prova de uma SIPAT antiga não mudar.
- **Terminou** = o fim do treinamento (`EndsAt`) já passou no horário de Brasília. É o mesmo "Concluído" da tela, só que agora o servidor também sabe dele.
- **Para a empresa** (administradores e coordenadores), um treinamento terminado não pode:
  - mudar nome, datas, dias, vídeos, capa ou para quem;
  - publicar, encerrar, reativar ou excluir.

  A recusa é 403 `sipat.training_ended`. "Duplicar" continua valendo, porque cria um treinamento novo (sujeito ao prazo da empresa e ao plano). Abrir a grade para ver continua valendo.
- **Para o participante:** um treinamento terminado sai do que ele pode assistir. O servidor recusa abrir vídeo e gravar progresso. A tela não o mostra em "Meus treinamentos", ou mostra como concluído e sem botão para assistir; o desenho fica para quem constrói. Certificados já emitidos continuam aparecendo enquanto a empresa está aberta.
- **Operação:** passa por tudo, como hoje. Se precisar reabrir um treinamento, ela muda a data.
- Um treinamento **Encerrado** (Cancelled) que terminou também não volta. Um encerrado cujo fim ainda não chegou pode ser reativado, como hoje.
- **Transição (escolha minha):** o congelamento só vale para empresas que têm "Aberta até". Com prazo vazio, tudo continua como hoje. Assim, nada muda ao subir, nem nas SIPATs de dezembro, e o congelamento entra junto com a data que a operação puser em cada empresa.

### 4c. Cliente antigo no checkout comum (decisão do usuário, 18/12/2026)

- Quando o CNPJ digitado no checkout comum é de uma empresa que já existe, o checkout avisa: "Essa empresa já é cliente da SIPAT Online. Para fazer outra SIPAT no mesmo endereço, use 'Fazer outra SIPAT' no painel da empresa." A compra pode seguir; o aviso não trava. O aviso não diz o endereço nem o nome do administrador.
- Em **Pendentes**, todo pedido de CNPJ que já existe aparece marcado como "CNPJ de cliente: {empresa}" e ganha a ação **"Juntar à empresa {empresa}"**, só para a operação:
  - com o pedido já pago, ou com a entrada liberada, ele vira renovação da empresa existente (as mesmas regras do item 6);
  - se a empresa nova do pedido já tiver sido criada, ela é inativada e ligada à existente na trilha de auditoria. Pessoas, treinamentos e dados dela não são copiados.
- O site nunca junta sozinho: qualquer pessoa com o CNPJ poderia reabrir e mudar o plano da empresa de outra.

### 5. Trava no servidor (uma porta só)

- Um middleware depois do `TenantAuthorizationMiddleware` (`Program.cs`) lê a data da empresa do endereço. Se a empresa está encerrada e quem chama não é a operação:
  - **sem o papel de administrador**: tudo é recusado, menos sair e a sessão. A sessão responde dizendo que a empresa está encerrada e a data, e a tela mostra a mensagem.
  - **administrador**: toda escrita é recusada, usando o mesmo critério de "é escrita" do `ApiAntiforgeryMiddleware`, menos uma **lista curta de liberadas** (sair, trocar a própria senha, ajuda e chat com a operação, pedir renovação). Também são recusadas as chamadas do lado de participante que gravam progresso ou abrem vídeo.
- A recusa é **403 `sipat.company_closed`**, com a data, no mesmo formato da `sipat.plan_required`. O gancho global de recusas da tela (`api/http.ts`) mostra a mensagem.
- O login (`SignIn`) recusa quem não é administrador numa empresa encerrada com o mesmo código. O papel só se sabe com a senha certa: senha errada recebe a recusa de sempre, e só quem acerta a senha ouve que a SIPAT terminou, como já acontece com o cadastro esperando liberação. Assim não se descobre se um login existe.
- Rota nova nasce travada. Para liberar, entra na lista com um teste. Tem que haver um teste que passa pelas rotas de escrita da API e confere que uma empresa encerrada as recusa, no espírito do `OpenDoorsTests`.
- `/api/admin/capabilities` passa a dizer `accessUntil` e `closed`. A tela usa isso para faixa e cadeados, nunca para decidir.

### 6. Renovação pelo site (a mesma empresa)

- O botão **"Fazer outra SIPAT"**, no painel do administrador (encerrada ou nos últimos 7 dias), pede ao servidor um **bilhete de renovação**: assinado, curto, que diz qual é a empresa. Com ele, abre o checkout do site (`/contratar`) já com a empresa.
- O checkout de renovação:
  - mostra o nome e o endereço da empresa sem deixar mudar, porque não se escolhe endereço;
  - preenche CNPJ, nome e e-mail do comprador com os da compra anterior, se houver, ou com os do administrador, e deixa mudar;
  - deixa escolher plano e faixa de pessoas pela mesma tabela de preços.
- O pedido guarda a empresa que renova (`RenewsCompanyId`). `PlaceSiteOrder` não confere `KeyTaken` para ele.
- Pagamento confirmado (ou entrada liberada pela operação, no boleto):
  - a data avança (item 2);
  - o plano e o limite de pessoas passam a ser os da compra nova;
  - não existe o passo de "criar a senha", e o comprador entra com a conta que já tem.
- **A porta de entrada de uma renovação não liga nem desliga a empresa.** Hoje o `EntryDoor` mexe no `IsActive`, e numa renovação isso tiraria o portal do administrador. Na renovação, Aguardando, Liberada e Bloqueada só mexem na data. O pedido guarda a data anterior (`PreviousAccessUntil`). Se a operação liberou um boleto e depois o bloqueia, ou se o pedido é devolvido, a data volta à anterior, e isso fica na trilha de auditoria.
- Venda direta lançada no Gestor financeiro não mexe na data. A data da venda direta é sempre posta à mão em "Prazo de uso".
- Os e-mails do site para a renovação dizem "Sua SIPAT está aberta de novo até {data}" e mandam para o endereço de sempre.
- Pendentes, na OPS, mostra o pedido marcado "Renovação · {empresa}".
- Um bilhete vencido ou de outra empresa é recusado. O checkout comum, sem bilhete, continua criando empresa nova, como hoje.

### 7. OPS

- **Empresas:**
  - coluna **"Aberta até"**, que mostra "15/01/2027 · vence em 4 dias", "Encerrada em 11/12/2026" ou "Sem prazo";
  - o filtro de status ganha "Encerradas" e "Vencem em 7 dias".
- **Menu da empresa:** "Prazo de uso" abre uma janela com a data, um atalho "+30 dias", "Sem prazo" e o motivo. É o mesmo lugar em que estão "Mudar plano" e "Mudar limite de pessoas".
- **Nova empresa:** campo "Aberta até" (item 2).
- **Dentro da empresa:** a mesma informação no cabeçalho, junto do plano.

### 8. Textos e notas de versão

- O e-mail de acesso de uma compra nova diz a data: "Sua SIPAT fica aberta até {data}".
- O site continua dizendo "por SIPAT, com 30 dias de acesso". Nas Dúvidas, a resposta sobre o prazo ganha: "Depois, o administrador continua com acesso aos relatórios e certificados."
- A versão sobe de MINOR, com entrada em `patchNotes/releases.ts`.

### 9. Transição (aplicar só depois de dezembro)

- A migração deixa todas as empresas com `AccessUntil` nulo. **Nada muda ao subir.** Dá para subir em dezembro sem cortar ninguém.
- As datas das empresas atuais são postas pela operação na OPS, quando o usuário e o Rafa decidirem. Sugestão: Damare até 09/02/2027 (terça de Carnaval). Dônima, Triwatt, G4S e transul ficam com a data que eles escolherem, depois de 31/12.
- Nenhuma data de produção vai no código, em migração ou em seed.

## Testes

- **Domínio:**
  - a regra de encerrada na virada de Brasília (23:59 de 15/01 aberta, 00:00 de 16/01 encerrada);
  - a data da renovação (vencida conta de hoje; ainda aberta soma à data atual).
- **Integração** (CI, porque nesta máquina não roda):
  - colaborador e coordenador são recusados no login e na sessão;
  - o administrador lê (Visão geral, certificados, ZIP, participação) e tem escritas recusadas com `sipat.company_closed`;
  - a operação passa;
  - as rotas liberadas funcionam;
  - a varredura de rotas de escrita;
  - treinamento com fim depois do prazo é recusado;
  - treinamento terminado recusa editar, reativar e excluir para a empresa, recusa vídeo e progresso para o participante, deixa duplicar e deixa a operação mexer; sem prazo na empresa, nada disso trava;
  - "Juntar à empresa" transforma o pedido pago em renovação da existente e inativa a empresa nova;
  - compra nova põe +30;
  - renovação com bilhete reabre a mesma empresa, muda plano e limite e não cria tenant;
  - bilhete de outra empresa é recusado;
  - empresa inativa continua 404.
- **Tela** (Vitest): faixa dos 7 dias e de encerrada; cadeados; coluna e janela da OPS; checkout de renovação.
- O placar de arquitetura roda antes do PR.

## Deixado para quem constrói

- Nomes de classes, rotas e tabelas, desde que sigam a arquitetura atual: regra na Application em casos de uso; Infrastructure só guarda e lê.
- O desenho exato da faixa e dos cadeados, na linguagem do painel atual.
- Como o bilhete é assinado e quanto tempo vale (sugestão: 2 horas, com Data Protection como os outros bilhetes do site).
- A ordem dos commits e dos PRs (um commit por melhoria).

## Escolhas minhas (o usuário pode mudar)

1. **Todos os administradores** continuam entrando; coordenadores não. "Principal" não existe no sistema hoje.
2. Os 30 dias contam do dia em que a empresa **abre** (pagamento confirmado ou liberação da operação), e não do dia em que o boleto foi gerado. Isso cobre as duas falas do Rafa.
3. O último dia vai até a **meia-noite de Brasília**.
4. A faixa de aviso aparece **7 dias antes**, sem e-mail.
5. Na empresa encerrada, o lado de participante do administrador também fecha.
6. Na renovação, a data é **o maior entre hoje e a data atual, + 30 dias**.
7. Na renovação, **plano e limite vêm da compra nova**.
8. "Fazer outra SIPAT" aparece para todos os planos.
9. Na empresa ativa, **nenhum treinamento pode terminar depois do prazo**, exceto quando quem marca é a operação.
10. Numa renovação bloqueada ou devolvida, a data volta à anterior; venda direta no Gestor financeiro não mexe na data.
11. O congelamento de treinamento terminado só vale em empresa com prazo; duplicar continua valendo.
12. Pela regra do "Juntar", a empresa criada por engano é inativada, nunca apagada.

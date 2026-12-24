# Idiomas no vídeo e no site, dublagem por IA e Libras no player: desenho

**Data:** 2026-12-06 (segunda versão, do mesmo dia)
**Dono:** HealthEz (dono do produto)
**Origem:** pedidos de 06/12/2026, nas palavras do dono:
- "quero as legendas que já estão sendo geradas em outros idiomas (inglês e espanhol, por exemplo), dublagem em outras línguas feita por IA (trilhas de áudio) e Libras no nosso player, numa caixa quadrada pequena, usando a IA do governo se for grátis, aproveitando a trilha do áudio";
- "quero que seja igual ao YouTube trocar a pista de áudio";
- "o site tem que ter um ícone de tradução lá em cima, ele traduz todo texto em espanhol ou inglês, três idiomas";
- "traduzir as legendas é fácil, uma vez que já temos as legendas em português: é só traduzir de forma natural com o Claude";
- "tem como fazer dublagem pela Cloudflare?";
- "testamos um vídeo em prod dublar em espanhol. Espanhol é meu foco, ok? Pode deixar inglês pra outro momento";
- "quero que tu comece a trabalhar agora. Eu aprovo tudo."

**Estado:** aprovado pelo dono em 06/12/2026. Em construção, começando pela legenda em espanhol.

**O que mudou da primeira versão:** o tradutor passa a ser o Claude; a dublagem vira uma **faixa de áudio** trocada na engrenagem do player, como no YouTube (antes era um arquivo de vídeo a mais por idioma); entra a parte 4, o site em três idiomas.

**Tradução pelo mais barato (decisão do dono, 06/12/2026).** O servidor traduz com um modelo aberto no Workers AI, na conta e no token que as legendas já usam; não há chave do Claude no servidor. A revisão (ortografia, sentido, erros do Whisper) é feita pelo Claude na sessão de trabalho, que baixa o `.vtt`, corrige e envia de volta marcado como revisado. Vídeo novo é traduzido sozinho depois da legenda em português (`Captions:TranslateTo`, padrão `es`). A dublagem usa o mesmo Workers AI. Onde este documento fala em API do Claude no servidor, vale este parágrafo.

**Foco: espanhol primeiro.** Decisão do dono: a primeira rodada de tudo (legenda, dublagem, site) é só em espanhol. Onde este documento diz "inglês e espanhol", o inglês entra depois, pela mesma via e sem obra nova: é mais um idioma na lista. O primeiro resultado pedido é um vídeo real dublado em espanhol, para ouvir.

## 1. Intenção

Hoje um vídeo da biblioteca só existe em português falado, com legenda em português, e o site só existe em português. O pedido abre a plataforma para quatro públicos que hoje ficam de fora:

1. **Quem lê em outro idioma:** legenda em inglês e em espanhol.
2. **Quem precisa ouvir em outro idioma:** uma faixa de áudio dublada por IA, trocada no player como no YouTube.
3. **Quem é surdo e usa Libras:** uma caixa pequena no player com o boneco do VLibras sinalizando o que é falado.
4. **Quem não lê português:** o site inteiro em inglês ou espanhol, por um ícone de tradução no topo.

As três primeiras saem da mesma fonte: a legenda em português que o Whisper já gera. A quarta sai dos textos do próprio site e do conteúdo cadastrado. Nada é digitado de novo por ninguém.

Não foi dito por que agora (cliente pedindo, proposta comercial, exigência de acessibilidade). O desenho não depende disso, mas a resposta muda a prioridade entre as partes.

## 2. O que existe hoje (lido em `origin/dev`, 1.26.0)

**Vídeo e legenda**
- **Legenda em português pela fala.** `VideoCaptions.cs`: o ffmpeg tira o áudio do 720p em pedaços de 10 minutos, o Whisper (`@cf/openai/whisper-large-v3-turbo`, no Workers AI da Cloudflare) transcreve com o tempo de cada palavra, e `CaptionCues` monta o WebVTT (duas linhas de 42 caracteres, até 6 segundos).
- **A tabela já é por idioma.** `learning.PlatformVideoCaptions` tem chave `(VideoId, Language)`; hoje só existe a linha `pt-BR`.
- **O participante já receberia outros idiomas.** A sessão de vídeo (`CatalogVideoPlaybackProvider`) lista todas as legendas prontas do vídeo, com os nomes "Português", "English", "Español". O player (`CaptionsMenu.tsx`) já abre um menu quando há mais de um idioma e guarda a escolha no navegador.
- **Fila própria, devagar e pausável.** `VideoCaptionWorker`: um vídeo por vez, 30 segundos de intervalo, só o que a operação pede na biblioteca ("Legendar"), com botão de pausar e detalhamento por vídeo.
- **Vídeo é MP4 direto.** Um `<video>` com um arquivo por qualidade (480p, 720p, 1080p) no R2, por link assinado, com o mesmo arquivo pelo nosso servidor quando a rede não alcança o R2, e uma cópia na VM. Não há HLS.
- **A engrenagem do player só tem qualidade.** `QualityMenu.tsx` é o botão de engrenagem; a legenda tem botão próprio. O volume e o mudo são os controles prontos do Media Chrome, presos ao `<video>`.
- **Sem testes de legenda** em `tests/`.

**Site** (medido em 06/12/2026 com um roteiro que lê o código; é estimativa)
- **Não existe nenhuma estrutura de idiomas.** `<html lang="pt-BR">` fixo; cerca de **5.500 textos visíveis** (uns 3.900 diferentes) escritos direto no código, em 240 dos 313 arquivos de tela; 144 lugares formatam data e número com `pt-BR` fixo. O player tem os 25 textos dele num arquivo só (`texts.ts`).
- **O servidor responde em português.** Erros saem como `DomainError(Code, Message)` (249 usos) ou `Results.Problem` (70), e a tela mostra a mensagem que vier (`api.ts`). A maioria já tem um código estável (`catalog.subject_not_found`), alguns não. O servidor não envia e-mail. Certificado e outros PDFs são montados no servidor.
- **O conteúdo é texto cadastrado:** nome e descrição de treinamento, título de dia, título e descrição de vídeo, assunto, perguntas e respostas dos jogos (`GameModules.QuestionsJson`), artigos de ajuda. O que a empresa recebe é uma cópia (`LearningContentSnapshots`), não um ponteiro.
- **Ferramentas:** React 19, Vite 7, TypeScript; `npm run lint` é só o `tsc`; não há ESLint.

## 3. Metas, não metas e anti-metas

**Metas**
- Legenda em inglês e espanhol para qualquer vídeo nosso que já tenha legenda em português, traduzida pelo Claude, pedida na biblioteca como hoje se pede "Legendar".
- Áudio dublado em inglês e espanhol, com a voz da Cloudflare, trocado na engrenagem do player em "Faixa de áudio", **sem a imagem parar**, com a escolha lembrada.
- Caixa de Libras no player, ligada por um botão, com o boneco do VLibras sincronizado com a fala.
- Site em português, inglês e espanhol, por um ícone de tradução no topo de todas as telas: a interface e o conteúdo.
- Tudo no vídeo fica desligado até a operação pedir, vídeo por vídeo.
- Custo por uso e baixo: pago uma vez por vídeo ou por texto, nunca por participante nem por empresa.
- Um quarto idioma depois entra sem obra no código: um catálogo novo e uma rodada de tradução.

**Não metas (agora)**
- Outros idiomas além de inglês e espanhol (a voz escolhida só existe nesses dois).
- Editor de legenda na tela (a correção é baixar o `.vtt`, ajustar e enviar de volta).
- Voz clonada do apresentador, sincronia labial, separação de música e voz.
- Legenda, dublagem ou Libras em vídeo do YouTube ou do Vimeo (não temos o arquivo).
- Empresa pedir isso para os vídeos dela (hoje a legenda também é só da operação).
- Trava por plano (Bronze, Prata, Ouro, Diamante). Entra depois, se virar item de plano.
- Migrar a entrega para HLS.
- Escolha de boneco e de regionalismo do VLibras pelo participante.
- Traduzir texto que está dentro de imagem (capas) ou dentro da imagem do vídeo.
- Certificado e outros PDFs em outro idioma (seção 8).

**Anti-metas** (o que seria fracasso mesmo funcionando)
- **Atrapalhar quem só quer assistir.** Se a dublagem, a legenda traduzida ou a Libras falharem, o vídeo em português toca como hoje.
- **Pesar na VM na semana da SIPAT.** Os trabalhos novos entram na mesma fila lenta, um por vez, em prioridade baixa, e o botão de pausar vale para todos.
- **Pesar para quem usa em português.** Quem não troca de idioma não baixa nada a mais nem vê nada mais lento.
- **Tela pela metade.** Uma área só ganha o ícone quando todos os textos dela estão nos três idiomas; conteúdo ainda não traduzido aparece em português, nunca em branco.
- **Texto novo entrar sem tradução.** O CI reprova.
- **Depender do governo na hora do vídeo mais do que o necessário.** O tradutor do VLibras estava fora do ar no teste de 06/12/2026 (seção 9).
- **Custo que cresce com o número de participantes.**
- **Prometer o que não entregamos.** Dublagem e Libras são automáticas e são ditas assim na tela.

## 4. Base comum: a frase e o tradutor

### A frase
Legenda traduzida, voz e Libras trabalham por **frase**, não por linha de legenda. Uma linha corta a frase no meio; tradução, voz e sinais ficam ruins em pedaços.

- A frase é remontada do WebVTT em português que já está no banco: linhas seguidas são juntadas até uma terminar em `.`, `?` ou `!`, ou até um silêncio de mais de 1 segundo, ou até 300 caracteres. Cada frase fica com o começo da primeira linha e o fim da última.
- Não é preciso rodar o Whisper de novo.
- Função pura, testada: `WebVTT → frases (início, fim, texto)`.

### O tradutor: Claude
Um tradutor só, usado pelas legendas, pelo conteúdo do site e pelo encurtamento de frases da dublagem.

- **Como é chamado:** o nosso servidor chama a API do Claude (SDK oficial da Anthropic para C#), em lotes de frases numeradas, com as frases vizinhas como contexto e um glossário de segurança do trabalho (EPI, CIPA, NR, DDS, permissão de trabalho). A resposta vem em formato fixo e é conferida: mesma quantidade, mesma numeração, nada vazio. Se vier quebrada, tenta uma vez.
- **Modelo:** configuração. O padrão proposto é o `claude-opus-5-5`; `claude-sonnet-5-5` e `claude-haiku-5-5` são mais baratos (seção 10). A diferença em dinheiro é pequena; a escolha é do dono.
- **Rodada grande** (a biblioteca inteira): pela API de lotes do Claude, que custa a metade e responde em horas, não em segundos.
- **Chave:** a API do Claude tem conta e cobrança próprias (o Console da Anthropic), separadas da assinatura do Claude. A chave é criada pelo dono, guardada como a da Cloudflare (segredo do GitHub, variável do contêiner), com limite de gasto definido no Console.
- **Sem a chave, ou se o Claude falhar três vezes:** a tradução sai por um modelo aberto do Workers AI, na conta que já temos, com qualidade menor. Cada tradução guarda quem a fez, para a operação pedir de novo com o Claude depois.
- **O que é enviado:** texto de legenda e de conteúdo. Nenhum dado de pessoa.

## 5. Parte 1: legendas em inglês e espanhol

### Como funciona
1. A operação seleciona vídeos na biblioteca e pede "Traduzir legendas" (inglês, espanhol ou os dois). Se o vídeo ainda não tem legenda em português, ela entra na fila antes.
2. A fila pega o WebVTT em português, monta as frases e manda ao tradutor (seção 4).
3. Cada frase traduzida é recortada em legendas dentro do intervalo de tempo da frase original (até 84 caracteres por legenda, em duas linhas de 42, com o tempo proporcional ao tamanho) e vira o WebVTT daquele idioma.
4. O WebVTT entra em `PlatformVideoCaptions` com `Language` `en` ou `es`. O participante passa a ver o idioma no menu de legendas que já existe.

### Regras
- Legenda em português refeita põe as traduções na fila outra vez. As antigas ficam no ar até as novas chegarem.
- Vídeo sem fala (`Empty`) não tem o que traduzir: o idioma fica "sem fala" também.
- Cada idioma pode ser desativado e baixado em `.vtt` separadamente.
- **Correção:** a operação pode enviar um `.vtt` corrigido de um idioma. A legenda enviada fica marcada como revisada e não é trocada por tradução automática sem pedido.
- Legenda em português desativada não é traduzida.

### Abordagens consideradas
| Caminho | O que dá | Por que sim ou não |
| --- | --- | --- |
| Whisper traduzindo (`task: translate`) | Só traduz **para inglês**; e o modelo `turbo` que usamos não foi treinado para traduzir | Não serve para espanhol nem para o nosso modelo |
| Tradutor dedicado `m2m100` (Workers AI) | Barato, frase a frase, sem contexto nem glossário | Tradução dura; não usado |
| Modelo aberto no Workers AI, por frase, com contexto e glossário | Razoável, na conta que já temos | **Reserva**, quando não há chave do Claude |
| **Claude, por frase, com contexto e glossário** | Tradução natural, termos de segurança consistentes; pedido pelo dono | **Escolhido** |
| Serviço de tradução (DeepL, Google) | Boa qualidade | Fornecedor novo sem ganho sobre o Claude |

### O que muda no código
- **Servidor:** leitor de WebVTT e montador de frases; tradutor (`ITextTranslator`, com o Claude e a reserva); a fila passa a olhar linhas de outros idiomas com estado `Queued`; estado, lista, progresso e "desativar" passam a ser por idioma; rota para enviar o `.vtt` corrigido. Sem tabela nova.
- **Operação (tela):** ação "Traduzir legendas" na biblioteca; o painel "Legendas" e o detalhamento mostram os idiomas; baixar, enviar e desativar por idioma.
- **Participante:** nada a construir. O menu já existe.

## 6. Parte 2: dublagem, com troca de faixa de áudio como no YouTube

### O que o YouTube faz (e o que copiamos)
Da ajuda oficial do YouTube: as faixas de áudio abrem no idioma preferido de quem assiste; a pessoa troca de idioma nas configurações do player; a dublagem automática é marcada como automática e a pessoa pode voltar ao original; e o YouTube não dubla quando a fala original é rápida demais, para a dublagem não sair acelerada.

### O que o participante vê
```
        engrenagem
+------------------------------+        +-----------------------------+
| Qualidade        Automática >|        | < Faixa de áudio            |
| Faixa de áudio    Português >|  --->  | v Português (original)      |
+------------------------------+        |   English (dublado por IA)  |
                                        |   Español (dublado por IA)  |
                                        +-----------------------------+
```
- A engrenagem do player, que hoje só tem a qualidade, ganha a linha **Faixa de áudio**. Ela só aparece em vídeo que tem dublagem pronta.
- Ao escolher uma faixa, **a imagem não para**: o som troca no mesmo ponto, em cerca de um segundo.
- A escolha fica lembrada no aparelho. Na primeira vez, segue o idioma do site (seção 8): com o site em espanhol, o vídeo que tem faixa em espanhol já abre nela.
- A legenda continua no botão dela, independente do áudio.

### Como a faixa é feita
1. A operação pede "Dublar" para um vídeo, em inglês, espanhol ou os dois. Se a legenda traduzida não existe, ela é feita antes.
2. **Voz, pela Cloudflare.** Para cada frase traduzida, a fila pede a voz ao Workers AI (`@cf/deepgram/aura-2-en` ou `aura-2-es`), uma frase por pedido.
3. **Encaixe no tempo.** Cada fala é medida e colocada no começo da frase original. Se for mais longa que o espaço até a frase seguinte, é acelerada até 1,35 vez. Se ainda não couber, pede-se uma vez ao Claude uma versão mais curta daquela frase. O que sobrar empurra a frase seguinte e é recuperado nos silêncios. O plano de encaixe é uma função pura e testada.
4. **Mistura.** O áudio original fica por baixo, bem baixo (6% do volume, ajustável; 0 tira o original), como em documentário dublado. Isso mantém a música e o ambiente sem precisar separar voz de música.
5. **Arquivo.** O resultado é **um arquivo de áudio por idioma** (`videos/{id}/audio/{idioma}.m4a`, cerca de 5 MB para 5 minutos), no R2 e na cópia da VM. Os arquivos de vídeo não são tocados.

### Quando mais de uma pessoa fala
Até a 1.70 a dublagem tinha uma voz só: em um vídeo com duas pessoas, as duas falavam igual, e a mesma frase podia juntar o fim da fala de uma com o começo da fala da outra. Desde 24/12/2026 **cada pessoa tem uma voz**.

1. **Quem fala quando.** Antes da primeira dublagem, o som inteiro do vídeo vai uma vez ao Workers AI (`@cf/deepgram/nova-3`, com `diarize`), que diz qual pessoa fala cada palavra. Quem aparece menos de dois segundos no vídeo todo não conta como mais uma pessoa.
2. **Homem ou mulher.** O servidor mede o tom de cada voz no próprio som (até 165 Hz, voz de homem; acima, de mulher). É uma medida, não uma certeza: a operação corrige no menu do vídeo.
3. **Uma voz para cada um.** Quem fala mais fica com a voz de sempre. As outras pessoas recebem outras vozes do catálogo, na ordem da configuração (`SipatOnline:Dubs`, `FemaleSpeakers` e `MaleSpeakers`).
4. **Frase por pessoa.** Cada legenda fica com quem fala mais dentro dela, e as frases só são juntadas dentro da fala da mesma pessoa.
5. **Trocar a voz de uma pessoa** refaz a dublagem, mas só as frases dela são faladas de novo: as já prontas ficam guardadas por sete dias. Isso vale também para a dublagem interrompida (cota do dia esgotada, versão nova no ar): ela continua de onde parou.
6. **Se não der para separar as pessoas**, a dublagem sai com uma voz só, como antes, e o menu avisa.

A operação ainda pode pedir tudo com voz feminina ou tudo com voz masculina. Nesse caso o vídeo não é ouvido e não há custo a mais.

| Custo de um vídeo de 12 minutos | Preço de tabela em 24/12/2026 |
| --- | --- |
| Separar as pessoas (uma vez por vídeo) | cerca de US$ 0,06 (US$ 0,0052 por minuto) |
| Voz em espanhol (cerca de 10 mil caracteres) | cerca de US$ 0,30 (US$ 0,03 por mil caracteres) |

No código: quem diz cada frase é uma estratégia do domínio (`IDubCast`), com duas formas, `OneVoice` e `VideoCast`. O elenco de cada vídeo (`VideoCast`) fica em `learning.PlatformVideoCasts` e serve a todas as dublagens dele. Quem ouve o vídeo fica atrás de uma porta (`IVideoPeople`), como a voz.

**Limites conhecidos:** duas pessoas falando ao mesmo tempo viram uma fala depois da outra. Uma legenda que junta duas pessoas fica inteira com quem fala mais nela. A documentação da Cloudflare lista `diarize`, mas não mostra o campo da pessoa na resposta: falta conferir com um vídeo real.

### Como a troca funciona
- A imagem continua sendo o mesmo arquivo de vídeo de hoje. Com uma faixa dublada escolhida, o som do vídeo fica mudo e a faixa toca num segundo elemento de áudio, escondido, que um **sincronizador** nosso mantém junto com a imagem.
- Regra do sincronizador: a faixa só toca enquanto a imagem está andando. Pausa, salto, troca de qualidade, jogo no meio do vídeo e espera de rede param os dois; na volta, a faixa é posta no ponto da imagem. Diferença maior que um quarto de segundo é corrigida com um salto da faixa. É uma lógica pura e testada, com um adaptador fino para os dois elementos.
- **Sincronia de dublagem, não de boca.** Dois elementos nunca ficam idênticos na casa dos milissegundos (o padrão HTML chegou a ter um mecanismo para isso e ele foi removido em 2016). Para voz dublada, que não acompanha a boca de ninguém, um quarto de segundo não se percebe.
- O volume e o mudo passam a agir sobre o som que está tocando (o do vídeo ou o da faixa). Para isso os dois controles prontos do Media Chrome dão lugar a controles nossos, com a mesma aparência.
- Bloqueio de avanço, o que já foi assistido, salvamento, qualidade e o plano B pelo servidor continuam olhando só para o vídeo: nada disso muda.
- A faixa vem do R2 por link assinado e, se a rede não alcança o R2, pelo nosso servidor, como o vídeo.

### Regras
- A dublagem pronta entra no ar, como a legenda. A operação pode desativar por vídeo e idioma.
- O painel mostra, por vídeo, se a fala ficou atrasada (maior atraso em segundos e quantas frases foram aceleradas), para a operação decidir se aceita.
- Legenda traduzida refeita **não** refaz a dublagem sozinha (a voz custa): o vídeo aparece como "dublagem desatualizada" e a operação pede de novo.
- Se a faixa não carregar por nenhum dos dois caminhos, o player volta para o áudio original e avisa. Dublagem nunca impede ninguém de assistir.
- Apagar o vídeo apaga as faixas.

### Primeiro passo: protótipo no celular
Antes de construir, um protótipo descartável na dev, com um vídeo e uma faixa reais, em iPhone, Android e computador, responde:
- o iPhone toca o vídeo mudo e a faixa ao mesmo tempo, dentro da página?
- a faixa continua junto depois de pausa, salto, troca de qualidade e tela bloqueada?
- o botão do fone de ouvido pausa os dois?

Se reprovar, vale o **plano B**: a mesma faixa é juntada a cada qualidade do vídeo (um MP4 por idioma, imagem copiada sem recodificar). A troca passa a recarregar o arquivo, com a imagem congelada por um instante, e o resto deste desenho não muda.

### Abordagens consideradas: a voz
| Caminho | Custo (minuto de vídeo, por idioma) | Por que sim ou não |
| --- | --- | --- |
| Dublagem pronta da ElevenLabs (v1) | US$ 0,33 com marca d'água, US$ 0,50 sem; a v2 custa US$ 2,20 | Melhor resultado (imita a voz original, preserva a música), mas cerca de 20 vezes mais caro e fornecedor novo |
| **Voz Aura-2 no Workers AI da Cloudflare, sobre a tradução do Claude** | cerca de US$ 0,03 | **Escolhido**: conta que já temos, custo de centavos. A voz é de catálogo, não a do apresentador |
| Voz de código aberto rodando na VM | sem custo por minuto | A VM não tem máquina para isso |

O Claude não gera voz: ele traduz e encurta; a voz é sempre de outro motor. A voz fica atrás de uma interface (`ISpeechSynthesizer`); se um cliente pagar por dublagem com a voz do apresentador, troca-se o fornecedor sem mexer no resto.

### Abordagens consideradas: a entrega
| Caminho | Por que sim ou não |
| --- | --- |
| **Faixa de áudio separada, tocando junto com o vídeo mudo** | **Escolhido.** É o que dá a troca do YouTube: só o som muda, a imagem não para. Arquivo pequeno, vídeo intocado. Custa manter os dois juntos por conta própria e conferir no celular (protótipo) |
| Um MP4 a mais por idioma | Sincronia perfeita e player simples, mas a troca recarrega o vídeo, o espaço triplica (uns 60 GB) e cada qualidade é reprocessada. **Plano B** |
| Um MP4 com várias faixas de áudio | Só o Safari deixa trocar de faixa; no Chrome e no Firefox a função vem desligada |
| HLS com faixas de áudio alternativas | É o mecanismo dos players profissionais (o hls.js troca de faixa com `hls.audioTrack`), mas troca a entrega e o player inteiros na semana do primeiro dia de uso real. Fica para quando houver motivo maior |

### O que muda no código
- **Servidor:** tabela nova `learning.PlatformVideoDubs` (vídeo, idioma, estado, erro, tentativas, voz, maior atraso, de qual legenda nasceu); `ISpeechSynthesizer` + cliente do Aura-2; planejador de encaixe; ffmpeg para montar, misturar e codificar o áudio (sem mexer na imagem); o armazenamento ganha a faixa de áudio (chave no R2 e arquivo na cópia local); a sessão de vídeo ganha a lista de faixas; rota do participante `/api/learning/lessons/{id}/audio/{idioma}` (confere o acesso e redireciona para o link assinado ou entrega pelo servidor); apagar vídeo apaga as faixas.
- **Player (`@sipat/video-player`):** propriedade `audioTracks`; a engrenagem vira um menu de duas linhas (Qualidade, Faixa de áudio); `core/audioTrack.ts` (o sincronizador); controles de volume e mudo nossos; volta ao original se a faixa falhar; textos.
- **Operação (tela):** ação "Dublar", estado por vídeo e idioma no painel, ouvir, desativar, pedir de novo.
- **Deploy:** variáveis novas (ligar a dublagem, vozes, volume do original) em `compose.production.yaml`, `deploy-vm.sh` e `deploy-vm.yml`.

## 7. Parte 3: Libras no player

### Como funciona
1. A operação pede "Libras" para um vídeo que já tem legenda em português.
2. **Preparo, uma vez por vídeo, no nosso servidor.** A fila manda cada frase em português ao tradutor do VLibras (`POST https://traducao2.vlibras.gov.br/translate`), que devolve a **glosa** (a sequência de sinais). As glosas ficam guardadas no nosso banco, com o tempo de cada frase.
3. O participante vê um botão **Libras** no player quando o vídeo tem glosas prontas. Ao ligar, abre uma **caixa quadrada pequena** no canto superior direito do vídeo (longe da legenda e dos controles, com um botão para trocar de lado).
4. Dentro da caixa roda o **boneco oficial do VLibras** (Ícaro), carregado dos servidores do governo num `iframe`, do mesmo jeito que o widget oficial faz. O nosso player só manda para ele a glosa de cada frase na hora certa, pausa quando o vídeo pausa e recomeça quando a pessoa volta ou avança.
5. **Ritmo.** O boneco tem o tempo dele. Se uma frase é cortada pela seguinte, o player acelera o boneco um degrau (até 2,5 vezes, o limite do próprio widget); se ele termina sempre com folga, desacelera. É a lógica do "maestro", pura e testada.
6. Enquanto o boneco carrega pela primeira vez (cerca de 20 MB), o vídeo espera, com o progresso na caixa. Se não carregar em 25 segundos, a caixa oferece "tentar de novo" ou "continuar sem Libras".

```
+--------------------------------------------------+
|                                    +----------+  |
|                                    |  boneco  |  |
|                                    |  Libras  |  |
|            vídeo                   +----------+  |
|                                                  |
|        legenda aparece aqui embaixo              |
| [>] [10] [som] 0:42 / 5:10    [CC] [Libras] [engrenagem] [ ] |
+--------------------------------------------------+
```

### Regras
- O botão só aparece em vídeo com glosas prontas. A escolha (ligada ou desligada) fica guardada no navegador.
- A Libras vem sempre da fala em português, qualquer que seja o idioma do site ou da faixa de áudio.
- O texto do botão e da caixa diz **"Libras automática (VLibras)"**. Sinal que o dicionário não tem, o boneco soletra.
- Se os servidores do governo não respondem na hora do vídeo, a caixa avisa e o vídeo segue com a legenda.
- Quem não liga a Libras não baixa nada a mais.
- Ao ligar a Libras, o navegador da pessoa fala com `vlibras.gov.br` e `dicionario2.vlibras.gov.br` (o governo vê o IP dela, como em qualquer site com o widget). Nenhum dado da pessoa é enviado; só as glosas do vídeo.

### Abordagens consideradas
| Caminho | Por que sim ou não |
| --- | --- |
| Widget oficial inteiro na página (o botão azul flutuante) | Traduz o texto em que a pessoa clica; não acompanha o vídeo nem fica dentro do player |
| **Boneco oficial ao vivo dentro do player, com glosas preparadas antes** | **Escolhido.** É o que foi pedido, sem custo e sem guardar vídeo. Depende do governo para o boneco e os sinais na hora de assistir, e pesa no celular de quem liga |
| Janela de Libras gravada uma vez (um vídeo pequeno por vídeo) | Leve no celular e sem depender do governo na hora, mas exige gravar e guardar. **É o plano B** se o protótipo mostrar que o boneco ao vivo trava ou sai do ritmo |
| Tradutor pago (Hand Talk) ou intérprete gravado | Melhor qualidade, com custo; fora do pedido |

**Por que preparar as glosas antes, no servidor:** o tradutor do governo limita pedidos por endereço (o cabeçalho de resposta mostrou 300 por janela) e uma fábrica inteira costuma sair por um endereço só; e ele estava fora do ar no teste. Com as glosas guardadas, o vídeo não depende do tradutor.

### Primeiro passo: protótipo
Antes de construir a parte 3, um protótipo descartável na dev com um vídeo real responde o que a documentação não diz:
- o boneco aceita trocar de frase no meio (`playNow` interrompe ou enfileira)?
- o ritmo fica aceitável com o maestro?
- o celular aguenta vídeo e boneco juntos (principalmente iPhone)?

Se reprovar, a parte 3 muda para a janela gravada, e este documento é atualizado antes de seguir.

### O que muda no código
- **Servidor:** tabela nova `learning.PlatformVideoSignLanguage` (vídeo, estado, glosas em JSON, erro, tentativas); cliente do tradutor do VLibras, devagar e com nova tentativa depois; a sessão ganha `libras`; rota do participante `/api/learning/lessons/{id}/libras`.
- **Player:** botão, caixa com o `iframe`, o maestro (`core/libras.ts`), textos e estilo.
- **Cabeçalhos:** `frame-src` ganha `https://vlibras.gov.br` em `deploy/nginx/security-headers.conf` e `deploy/cloudflare/_headers`.
- **Operação (tela):** ação "Libras", estado por vídeo, desativar.

## 8. Parte 4: o site em três idiomas

### O que a pessoa vê
```
+-----------------------------------------------------------+
| [logo da empresa]                                  [文A]  |
|                                             +-----------+ |
|  Meus treinamentos                          | v Português| |
|                                             |   English  | |
|                                             |   Español  | |
|                                             +-----------+ |
+-----------------------------------------------------------+
```
- Um **ícone de tradução** (o "文A", o mesmo desenho do Google Tradutor) no canto superior direito de todas as telas, inclusive a de entrar e a de cadastro.
- Ao tocar, um menu com **Português, English, Español**, cada nome escrito no próprio idioma, sem bandeiras.
- Ao escolher, **todo o texto da tela muda na hora**, sem recarregar e sem perder o que a pessoa estava fazendo (o vídeo continua tocando).
- A escolha fica guardada no aparelho (vale antes de entrar) e na conta (depois de entrar, acompanha a pessoa em outro computador). Num computador compartilhado da fábrica, quem entra depois recebe o idioma da própria conta.
- Na primeira visita, o site segue o idioma do navegador quando ele é inglês ou espanhol; nos outros casos, português.
- **O vídeo acompanha:** com o site em espanhol, a legenda e a faixa de áudio abrem em espanhol quando existem. O que a pessoa escolher no player vale mais e fica lembrado.

### O que é traduzido, e como
| Texto | Como |
| --- | --- |
| **Interface** (botões, menus, avisos, o player, a tela dos jogos) | Escrita nos três idiomas dentro do código, por mim, no momento em que a tela é feita. Trocar de idioma não chama serviço nenhum |
| **Conteúdo** (nome e descrição de treinamento, título de dia, título e descrição de vídeo, assunto, perguntas e respostas dos jogos, artigos de ajuda, textos que a empresa escreve) | Traduzido pelo Claude, uma vez, e guardado. A operação pode corrigir. Enquanto um texto não tem tradução, aparece em português e entra na fila |
| **Mensagens do servidor** (erros, validações) | O servidor manda o código do erro; a tela tem o texto de cada código nos três idiomas. Código desconhecido mostra a mensagem em português |
| **O que as pessoas escrevem** (comentários, chat, pedidos de ajuda) | Fica como foi escrito, com um link "Traduzir" embaixo, como nos comentários do YouTube. Última etapa |
| **Fica em português** | Certificado e demais PDFs (são documentos da empresa e da fiscalização), planilhas exportadas, nomes de pessoas, empresas e unidades, texto dentro de imagem e de vídeo, notas de versão antigas |

### Interface: como é construída
- **Lingui** (biblioteca de idiomas, versão 6). Os textos ficam onde estão no código, só embrulhados; o português continua sendo o original, legível no arquivo. Um comando junta todos os textos em catálogos (`pt-BR`, `en`, `es`), e eu preencho o inglês e o espanhol.
- **O CI garante.** `lingui check sync` reprova texto alterado sem atualizar os catálogos; `lingui compile --strict` reprova tradução faltando; e uma verificação acusa texto visível fora do catálogo.
- Datas, números e plurais seguem o idioma (hoje 144 lugares fixam `pt-BR`).
- Os arquivos de inglês e espanhol são baixados só por quem escolhe esses idiomas, divididos por área do site.
- O player recebe o idioma do site e ganha os próprios textos nos três.
- O `<html lang>` acompanha a escolha (leitores de tela leem com a pronúncia certa).

### Conteúdo: como é construído
- **Memória de tradução pelo texto.** Uma tabela nova guarda, para cada texto em português (pela impressão digital do texto) e cada idioma, a tradução, quem a fez (Claude, reserva ou pessoa) e quando. Não depende de qual tabela o texto veio: serve para o treinamento da operação, para a cópia entregue à empresa e para o jogo.
- **Leitura.** A tela manda o idioma escolhido em cada pedido (`Accept-Language`). Nas rotas do participante, o servidor troca os textos da resposta pelas traduções que existem e põe na fila as que faltam. A memória é pequena (alguns milhares de frases) e fica em memória no servidor: a tradução não custa consulta ao banco nos caminhos quentes.
- **Escrita.** Ao salvar ou entregar um treinamento, os textos dele entram na fila de tradução, para o participante não ser o primeiro a pedir. Para o que já existe, a operação tem o botão "Traduzir conteúdo".
- **Correção.** Tela "Traduções" na operação: buscar um texto, ver português, inglês e espanhol, corrigir. O que uma pessoa corrige não é mais trocado por máquina.
- **Limite conhecido:** o mesmo texto em português tem uma tradução só por idioma, em qualquer lugar em que apareça.

### Etapas
1. **Base, entrar, cadastro e a área do participante** (treinamentos, dia, vídeo e player, jogos, ranking, certificados na tela, perfil, comentários, chat e ajuda), com o conteúdo traduzido. É onde está quem precisa.
2. **Portal da empresa** (administrador e coordenador).
3. **Operação**, e o link "Traduzir" em comentários e chat.

Entre as etapas, o que ainda não foi traduzido aparece em português. São uns 240 arquivos de tela mexidos ao todo; para não brigar com outras mudanças em andamento, cada etapa entra em PRs curtos, área por área.

### Abordagens consideradas
| Caminho | Por que sim ou não |
| --- | --- |
| Widget do Google Tradutor, ou o tradutor do navegador | Nenhuma obra, mas: sem controle dos termos de segurança; manda tudo o que está na tela (nomes, mensagens) para o Google; quebra sites feitos em React (problema aberto desde 2017, com contornos sendo publicados até 2026); e o endereço do widget hoje leva ao serviço pago Cloud Translation |
| Tradutor embutido do Chrome (Translator API) | Roda no aparelho, mas só no Chrome de computador; não funciona em celular |
| Nosso servidor traduzindo a tela na hora | Sem mexer nos arquivos, mas tem o mesmo problema com o React, pisca, e toda tela passa a esperar um serviço |
| Catálogos com chaves inventadas (i18next, react-intl) | É o modelo do Grafana e do Mastodon e funciona; mas pede inventar uns 3.900 nomes de chave e o código deixa de mostrar o texto |
| **Catálogos com o texto no lugar (Lingui)** | **Escolhido.** Troca na hora, funciona sem serviço, texto revisável, o CI garante que nada fica sem tradução. É o que o aplicativo do Bluesky usa. O custo é mexer uma vez em 240 arquivos |

Para o conteúdo: tradução por tabela (uma coluna ou tabela de tradução para cada tipo de texto) pede mexer em dezenas de tabelas e nas cópias entregues; traduzir a cada pedido custaria por participante. A memória pelo texto resolve os dois.

### O que muda no código
- **Site:** Lingui (dependências e configuração do Vite); provedor de idioma e o menu do ícone no topo (com o componente de menu que o site já usa); todos os textos embrulhados, área por área; data, número e plural pelo idioma; o `api.ts` manda `Accept-Language` e traduz erros pelo código; catálogos `en` e `es`.
- **Servidor:** `Users.Language` (idioma da conta) e a rota que o grava; tabela da memória de tradução, com a fila e a troca dos textos nas rotas do participante; códigos nos erros que ainda não têm; rotas da tela "Traduções".
- **Player:** propriedade de idioma; `texts.ts` nos três idiomas.
- **CI:** as verificações dos catálogos em `npm run lint`.

## 9. O que foi verificado e o que não foi

**Confirmado em 06/12/2026**
- O Whisper `turbo` não traduz e o Whisper em geral só traduz para inglês (README oficial).
- O Workers AI tem `aura-2-en` e `aura-2-es` (US$ 0,03 por mil caracteres), `m2m100-1.2b` e Whisper a US$ 0,0005 por minuto. O `melotts` foi descontinuado em 20/11/2026.
- A cota grátis do Workers AI é de 10 mil "neurons" por dia; acima disso exige o plano Workers Paid (US$ 5 por mês). A voz Aura-2 gasta 2.727 neurons por mil caracteres: a cota grátis dá cerca de 4 minutos de fala por dia.
- Claude, pela tabela de preços de 03/11/2026, por milhão de tokens de entrada e de saída: Opus 5.5 US$ 4 e US$ 20; Sonnet 5.5 US$ 2 e US$ 10; Haiku 5.5 US$ 0,10 e US$ 0,50. A API de lotes custa a metade. Existe SDK oficial para C#.
- ElevenLabs: Dublagem v1 a US$ 0,33 (com marca d'água) ou US$ 0,50 por minuto e por idioma; v2 a US$ 2,20.
- YouTube (ajuda oficial): a faixa abre no idioma preferido de quem assiste, troca-se nas configurações do player, a dublagem automática é marcada e não é feita quando a fala é rápida demais.
- Trocar de faixa de áudio dentro de um MP4 (`audioTracks`) só funciona no Safari. O padrão HTML removeu em 2016 o mecanismo que mantinha dois elementos de mídia juntos, por falta de interesse dos navegadores; a própria remoção registra que tocar dois elementos juntos de forma exata é impossível sem ele. Bibliotecas como a `timingsrc` fazem a correção por saltos e por velocidade.
- R2: US$ 0,015 por GB por mês, 10 GB grátis, sem cobrança de saída.
- O widget oficial do VLibras (7.12.3, LGPL-3.0) roda o boneco num `iframe` comandado por `postMessage`, e essa página respondeu 200, sem bloqueio de `iframe`.
- O tradutor do VLibras respondeu **500 "Translation Core Unavailable"** em quatro tentativas seguidas (09:07 UTC). O dicionário de sinais respondeu.
- Lingui 6.12.0 (novembro de 2026) aceita Vite 6, 7 e 8, transforma os textos pelo próprio plugin do Vite e tem `lingui check sync` e `lingui compile --strict`. O Bluesky usa Lingui; o Mastodon, react-intl; o Grafana, i18next.
- O tradutor embutido do Chrome não funciona em celular (documentação oficial). O problema do React com o Google Tradutor tem 103 comentários, o último de julho de 2026.
- Os números do nosso código (seção 2): 5.490 textos em 240 arquivos, 144 usos de `pt-BR`, 249 usos de `DomainError`.

**Não verificado**
- Se o iPhone toca o vídeo mudo e a faixa de áudio juntos sem surpresa (protótipo da parte 2).
- A qualidade das vozes Aura-2 no nosso conteúdo. Uma amostra de um minuto resolve antes de construir.
- O Lingui dentro do nosso projeto (Vite 7, testes do Vitest). A etapa 1 da parte 4 começa por uma tela só.
- O formato exato da resposta do Aura-2 pela API REST (áudio puro ou JSON).
- Se a conta Cloudflare da **produção** já tem o Workers Paid.
- Quantos minutos de vídeo e quanto texto de conteúdo a produção tem. As contas abaixo usam estimativas.
- O comportamento do boneco do VLibras ao trocar de frase e o peso no celular (protótipo da parte 3).
- Termos de uso do VLibras para chamada de servidor: não achei regra publicada. A página oficial só diz "gratuito e de código aberto".

## 10. Custos

Estimativa da biblioteca: cerca de 110 vídeos de 5 minutos (550 minutos, umas 82 mil palavras). Câmbio suposto de R$ 5,50 por dólar. Os valores do Claude supõem o Opus 5.5 e são contas minhas a partir do tamanho do texto, não medições.

| Item | Por vídeo de 5 min | Biblioteca inteira | Recorrente |
| --- | --- | --- | --- |
| Legenda em inglês e espanhol (Claude) | cerca de US$ 0,16 | cerca de US$ 18 (uns US$ 9 em lote) | nada |
| Dublagem em inglês e espanhol (voz da Cloudflare) | cerca de US$ 0,27 | cerca de US$ 30 | nada |
| Espaço no R2 para as faixas de áudio | cerca de 10 MB | cerca de 1 GB | dentro dos 10 GB grátis; fora deles, centavos |
| Conteúdo do site em inglês e espanhol (Claude) | | da ordem de US$ 20, uma vez (volume não medido) | centavos por treinamento novo |
| Interface do site | | nada (é escrita no código) | nada |
| Libras | nada | nada | nada |
| Plano Workers Paid, se a conta ainda não tiver | | | US$ 5 por mês |

- **Tudo, uma vez, para a biblioteca estimada:** cerca de US$ 70 (R$ 385). Com o Sonnet 5.5 no lugar do Opus, cerca de US$ 50; com o Haiku 5.5, cerca de US$ 32.
- **Só espanhol, que é a primeira rodada:** metade das linhas de legenda, dublagem e conteúdo. Cerca de US$ 35 (R$ 190) para a biblioteca estimada, e cerca de US$ 0,22 (R$ 1,20) por vídeo novo de 5 minutos.
- **Um vídeo novo de 5 minutos** com legenda e áudio nos dois idiomas: cerca de US$ 0,43 (R$ 2,40).
- **Uma SIPAT de 5 dias com 120 minutos de vídeo novo:** cerca de US$ 10 (R$ 57), e serve para todas as empresas que usarem esses vídeos.
- Para comparar: a mesma dublagem pela ElevenLabs sairia por cerca de US$ 550.

## 11. Fila, configuração e operação

- **Uma fila só.** O mesmo trabalhador, um trabalho por vez, nesta ordem: legenda em português, tradução de legenda, tradução de conteúdo, glosas de Libras, dublagem. O botão "Pausar" do painel pausa tudo.
- **Tudo sob pedido no vídeo.** Nada novo roda sozinho na biblioteca. `CAPTIONS_AUTO` continua valendo só para o português. O conteúdo do site é a exceção: entra na fila ao ser salvo ou entregue, porque é texto curto e barato.
- **Duas chaves:** a do Workers AI, que já existe (voz e reserva de tradução), e a do Claude, nova (tradução).
- **Falha tem a mesma regra de hoje:** três tentativas, com 30 minutos entre elas, e o motivo em palavras no detalhamento. Um trabalho que falha no meio não deixa arquivo pela metade.
- **Vídeo sem fala** não tem tradução, dublagem nem Libras: aparece como "sem fala" nos três.
- **Tradutor do VLibras:** um pedido por vez, com pelo menos 1 segundo entre eles. Os três endereços do governo (tradutor, boneco e dicionário) são configuração.
- **Quem pode:** as rotas da operação seguem as de legenda (`ManagePlatform`); as rotas do participante (faixa de áudio, Libras) passam pela mesma conferência da legenda e do vídeo (`LessonMediaAccessService`); o idioma da conta é gravado pela própria pessoa.
- **Sessão de vídeo sem viagens a mais ao banco.** Legendas, faixas e Libras do vídeo saem numa consulta só: a abertura do vídeo é o caminho mais quente da plataforma.

## 12. Entrega

Seis entregas para a `dev`, cada uma com a sua versão e a sua nota em `/novidades`. Todas saem primeiro em espanhol; o inglês entra depois como mais um idioma.

1. **1.27.0, legendas em espanhol com o Claude.** A menor, e a base de todas (frases e tradutor).
2. **1.28.0, dublagem em espanhol com faixa de áudio.** Começa por um vídeo real dublado, para ouvir, e pelo protótipo no celular.
3. **1.29.0, site em espanhol, etapa 1** (entrar, cadastro, participante e conteúdo).
4. **1.30.0, Libras.** Começa pelo protótipo.
5. **1.31.0, site, etapa 2** (portal da empresa).
6. **1.32.0, site, etapa 3** (operação, e "Traduzir" nas mensagens).

Produção só com o "sobe" do dono. Como tudo no vídeo nasce desligado e sob pedido, subir o código não muda nada para quem está assistindo; ainda assim, a recomendação é não subir no meio do primeiro dia de uso real (07/12/2026).

**Testes:** unitários para o que é regra pura (frases, recorte da legenda traduzida, conferência da resposta do tradutor, plano de encaixe da dublagem, sincronizador da faixa, maestro da Libras, troca de textos pela memória de tradução, escolha do idioma inicial). O resto é conferido na dev com um vídeo real e nos três idiomas: ler, ouvir e ver o boneco antes de pedir a biblioteca.

## 13. Decisões que são do dono

1. **Chave da API do Claude:** criar a conta no Console da Anthropic, pôr crédito e um limite de gasto. Sem ela, a tradução sai pela reserva, com qualidade menor.
2. **Modelo do Claude:** Opus 5.5 (proposto), Sonnet 5.5 ou Haiku 5.5. A diferença na biblioteca inteira é de poucas dezenas de dólares.
3. **Workers Paid na conta Cloudflare da produção** (US$ 5 por mês), se ainda não tiver. Sem ele a dublagem não cabe na cota grátis.
4. **Estilo da dublagem:** original baixinho por baixo (proposto) ou só a voz nova. A amostra de voz ajuda a decidir.
5. **Ordem das entregas** (seção 12).
6. **A operação também em três idiomas?** Proposta: sim, por último. Tirar essa etapa economiza cerca de um terço da obra do site.
7. **Quando sobe para a produção.**

## 14. Escolhas minhas (para conferir)

- Espanhol primeiro é decisão do dono; o inglês depois, porque a voz escolhida também o tem.
- Claude como tradutor por frase, com um modelo aberto do Workers AI de reserva; Opus 5.5 como padrão.
- Voz Aura-2 da Cloudflare pelo custo; ElevenLabs fica como troca possível.
- Faixa de áudio separada, com o MP4 por idioma como plano B.
- Faixa marcada como "dublado por IA"; a original sempre disponível.
- A cópia na VM guarda as faixas de áudio (são pequenas).
- Dublagem não se refaz sozinha quando a legenda muda.
- Libras com o boneco ao vivo, glosas preparadas no servidor, caixa no canto superior direito, boneco Ícaro.
- Ícone "文A" no canto superior direito, nomes dos idiomas na própria língua, sem bandeiras.
- Idioma guardado no aparelho e na conta; a primeira visita segue o navegador.
- Lingui para a interface; memória de tradução pelo texto para o conteúdo.
- Certificado e PDFs continuam em português.
- Mensagens de pessoas não são traduzidas sozinhas; ganham o link "Traduzir".
- O vídeo abre na legenda e na faixa do idioma do site.
- Uma fila só, com um botão de pausa só.
- Sem trava por plano e só para vídeos da operação, por enquanto.

## 15. O que fica para quem constrói

- Nome e forma exata das rotas novas e dos campos de estado por idioma, seguindo as que existem.
- A chamada ao Claude pelo guia do SDK de C#: formato fixo de resposta, tratamento de recusa e de falha, e a API de lotes para as rodadas grandes.
- O texto do pedido ao tradutor e o glossário inicial.
- Como montar a faixa no ffmpeg (atrasos e mistura, ou concatenação com silêncios), desde que seja determinístico e em prioridade baixa.
- Os detalhes do sincronizador (tolerância, espera máxima pela faixa, o que fazer quando o fone pausa) e os controles de volume, conferidos no protótipo.
- Onde exatamente o ícone de idioma fica em cada moldura (entrar, participante no celular e no computador, empresa, operação), conferido por print.
- Como dividir os catálogos por área e provar, medindo o pacote antes e depois, que quem usa em português não baixa mais do que hoje.
- A verificação de texto fora do catálogo: a regra `no-unlocalized-strings` do `eslint-plugin-lingui` (o projeto hoje não tem ESLint) ou um roteiro nosso com o leitor do TypeScript.
- Quais campos de cada resposta do participante passam pela memória de tradução, e a conferência de que a resposta dos jogos é validada por identificador, não por texto.
- Tamanho exato e acabamento da caixa de Libras, conferidos por print na dev.
- Migrações do EF feitas à mão, com a conferência do snapshot.

## 16. Fontes

- Whisper, README oficial (o `turbo` não traduz): https://github.com/openai/whisper
- Workers AI, preços: https://developers.cloudflare.com/workers-ai/platform/pricing/
- Workers AI, `aura-2-es` e `aura-2-en`: https://developers.cloudflare.com/workers-ai/models/aura-2-es/ e https://developers.cloudflare.com/workers-ai/models/aura-2-en/
- Workers AI, Whisper turbo, `m2m100-1.2b` e `melotts`: https://developers.cloudflare.com/workers-ai/models/
- Workers AI, `nova-3` (quem fala em cada parte): https://developers.cloudflare.com/workers-ai/models/nova-3/ e https://developers.deepgram.com/docs/diarization
- Vozes em espanhol do Aura-2: https://developers.deepgram.com/docs/tts-models
- R2, preços: https://developers.cloudflare.com/r2/pricing/
- Claude, preços: https://platform.claude.com/docs/en/about-claude/pricing
- Claude, SDK de C#: https://github.com/anthropics/anthropic-sdk-csharp
- ElevenLabs, preços da API: https://elevenlabs.io/pricing/api e https://elevenlabs.io/docs/help-center/product/dubbing/how-much-does-dubbing-cost
- YouTube, áudio em vários idiomas: https://support.google.com/youtube/answer/13338784
- YouTube, dublagem automática: https://support.google.com/youtube/answer/15569972
- `audioTracks` nos navegadores: https://caniuse.com/audiotracks e https://developer.mozilla.org/en-US/docs/Web/API/HTMLMediaElement/audioTracks
- Padrão HTML, remoção do `mediagroup` e do `MediaController`: https://github.com/whatwg/html/pull/1225
- `timingsrc`, sincronismo de elementos de mídia: https://webtiming.github.io/timingsrc/doc/api_mediasync.html
- hls.js, faixas de áudio: https://github.com/video-dev/hls.js/blob/master/docs/API.md
- Vídeo mudo no iPhone (WebKit): https://webkit.org/blog/6784/new-video-policies-for-ios/
- VLibras, página oficial: https://www.gov.br/governodigital/pt-br/acessibilidade-e-usuario/vlibras
- VLibras, widget, player e API de tradução (código): https://github.com/spbgovbr-vlibras/vlibras-web-browsers, https://github.com/spbgovbr-vlibras/vlibras-player-webjs e https://github.com/spbgovbr-vlibras/vlibras-translator-api
- Lingui: https://lingui.dev/installation, https://lingui.dev/ref/cli e https://lingui.dev/ref/vite-plugin
- `eslint-plugin-lingui`: https://www.npmjs.com/package/eslint-plugin-lingui
- Bluesky (Lingui): https://github.com/bluesky-social/social-app/blob/main/package.json
- Mastodon (react-intl): https://github.com/mastodon/mastodon/blob/main/package.json
- Grafana (i18next): https://github.com/grafana/grafana/blob/main/contribute/internationalization.md
- React e o Google Tradutor: https://github.com/facebook/react/issues/11538
- Tradutor embutido do Chrome: https://developer.chrome.com/docs/ai/translator-api

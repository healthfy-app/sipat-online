# Legendas em outros idiomas, dublagem por IA e Libras no player: desenho

**Data:** 2026-12-06
**Dono:** HealthEz (dono do produto)
**Origem:** pedido de 06/12/2026: "quero as legendas que já estão sendo geradas em outros idiomas (inglês e espanhol, por exemplo), dublagem em outras línguas feita por IA (trilhas de áudio) e Libras no nosso player, numa caixa quadrada pequena, usando a IA do governo se for grátis, aproveitando a trilha do áudio".
**Estado:** proposta, aguardando aprovação. Nada foi construído.

## 1. Intenção

Um vídeo da biblioteca hoje só existe em português falado, com legenda em português. O pedido abre o mesmo vídeo para três públicos que hoje ficam de fora:

1. **Quem lê em outro idioma:** legenda em inglês e em espanhol.
2. **Quem precisa ouvir em outro idioma:** uma trilha de áudio dublada por IA, escolhida no player.
3. **Quem é surdo e usa Libras:** uma caixa pequena no player com o boneco do VLibras sinalizando o que é falado.

As três saem da mesma fonte: a legenda em português que o Whisper já gera. Nada é digitado de novo por ninguém.

Não foi dito por que agora (cliente pedindo, proposta comercial, exigência de acessibilidade). O desenho não depende disso, mas a resposta muda a prioridade entre as três partes.

## 2. O que existe hoje (lido em `origin/dev`, 1.26.0)

- **Legenda em português pela fala.** `VideoCaptions.cs`: o ffmpeg tira o áudio do 720p em pedaços de 10 minutos, o Whisper (`@cf/openai/whisper-large-v3-turbo`, no Workers AI da Cloudflare) transcreve com o tempo de cada palavra, e `CaptionCues` monta o WebVTT (duas linhas de 42 caracteres, até 6 segundos).
- **A tabela já é por idioma.** `learning.PlatformVideoCaptions` tem chave `(VideoId, Language)`; hoje só existe a linha `pt-BR`. O comentário da classe já prevê "outros idiomas depois".
- **O participante já receberia outros idiomas.** A sessão de vídeo (`CatalogVideoPlaybackProvider`) lista todas as legendas prontas do vídeo, com `pt-BR` primeiro e os nomes "Português", "English", "Español". O player (`CaptionsMenu.tsx`) já abre um menu quando há mais de um idioma e guarda a escolha no navegador.
- **Fila própria, devagar e pausável.** `VideoCaptionWorker`: um vídeo por vez, 30 segundos de intervalo, só o que a operação pede na biblioteca ("Legendar"), com botão de pausar e detalhamento por vídeo.
- **Vídeo é MP4 direto.** Um `<video>` com um arquivo por qualidade (480p, 720p, 1080p) no R2, por link assinado, com o mesmo arquivo pelo nosso servidor quando a rede não alcança o R2. Trocar de qualidade é trocar de arquivo no mesmo ponto (`attach.ts`, `switchTo`). Não há HLS.
- **Sem testes de legenda.** Não há teste de `CaptionCues` em `tests/`.

## 3. Metas, não metas e anti-metas

**Metas**
- Legenda em inglês e espanhol para qualquer vídeo nosso que já tenha legenda em português, pedida na biblioteca, como hoje se pede "Legendar".
- Áudio dublado em inglês e espanhol, escolhido num menu "Áudio" do player, com a escolha lembrada no navegador.
- Caixa de Libras no player, ligada por um botão, com o boneco do VLibras sincronizado com a fala.
- Tudo desligado até a operação pedir, vídeo por vídeo. Nada roda sozinho na biblioteca inteira.
- Custo por uso e baixo: pago uma vez por vídeo, nunca por participante nem por empresa.

**Não metas (agora)**
- Outros idiomas de áudio além de inglês e espanhol (a voz escolhida só existe nesses dois; legenda pode ganhar outros depois sem obra).
- Editor de legenda ou de tradução na tela, e envio de `.vtt` corrigido.
- Voz clonada do apresentador, sincronia labial, separação de música e voz.
- Legenda, dublagem ou Libras em vídeo do YouTube ou do Vimeo (não temos o arquivo).
- Empresa pedir isso para os vídeos dela (hoje a legenda também é só da operação).
- Trava por plano (Bronze, Prata, Ouro, Diamante). Entra depois, se virar item de plano.
- Migrar a entrega para HLS.
- Escolha de boneco e de regionalismo do VLibras pelo participante.

**Anti-metas** (o que seria fracasso mesmo funcionando)
- **Atrapalhar quem só quer assistir.** Se a dublagem, a legenda traduzida ou a Libras falharem, o vídeo em português toca como hoje.
- **Pesar na VM na semana da SIPAT.** Os trabalhos novos entram na mesma fila lenta, um por vez, em prioridade baixa, e o botão de pausar vale para todos.
- **Depender do governo na hora do vídeo mais do que o necessário.** O tradutor do VLibras estava fora do ar no teste de 06/12/2026 (seção 8).
- **Custo que cresce com o número de participantes.**
- **Prometer acessibilidade que não entregamos.** A Libras é automática, de boneco, e é dita assim na tela.

## 4. Base comum: a frase

As três partes trabalham por **frase**, não por linha de legenda. Uma linha corta a frase no meio; tradução, voz e Libras ficam ruins em pedaços.

- A frase é remontada do WebVTT em português que já está no banco: linhas seguidas são juntadas até uma terminar em `.`, `?` ou `!`, ou até um silêncio de mais de 1 segundo, ou até 300 caracteres. Cada frase fica com o começo da primeira linha e o fim da última.
- Não é preciso rodar o Whisper de novo nem guardar nada novo para isso.
- Função pura, testada: `WebVTT → frases (início, fim, texto)`.

## 5. Parte 1: legendas em inglês e espanhol

### Como funciona
1. A operação seleciona vídeos na biblioteca e pede "Traduzir legendas" (inglês, espanhol ou os dois). Se o vídeo ainda não tem legenda em português, ela entra na fila antes.
2. A fila pega o WebVTT em português, monta as frases e manda para um modelo de linguagem no Workers AI, em lotes numerados, com as duas frases anteriores como contexto e um pequeno glossário de segurança do trabalho (EPI, CIPA, NR, DDS, permissão de trabalho).
3. A resposta é conferida: mesma quantidade, mesma numeração, nada vazio. Se vier quebrada, tenta uma vez; se falhar de novo, as frases passam pelo tradutor simples `@cf/meta/m2m100-1.2b`, uma a uma.
4. Cada frase traduzida é recortada em legendas dentro do intervalo de tempo da frase original (até 84 caracteres por legenda, em duas linhas de 42, com o tempo proporcional ao tamanho) e vira o WebVTT daquele idioma.
5. O WebVTT entra em `PlatformVideoCaptions` com `Language` `en` ou `es`. O participante passa a ver o idioma no menu de legendas que já existe.

### Regras
- Legenda em português refeita ("Legendar" de novo) põe as traduções na fila outra vez. As antigas ficam no ar até as novas chegarem, como já acontece com o português.
- Vídeo sem fala (`Empty`) não tem o que traduzir: o idioma fica "sem fala" também.
- Cada idioma pode ser desativado e baixado em `.vtt` separadamente.
- Legenda em português desativada não é traduzida.

### Abordagens consideradas
| Caminho | O que dá | Por que sim ou não |
| --- | --- | --- |
| Whisper traduzindo (`task: translate`) | Só traduz **para inglês**; e o modelo `turbo` que usamos não foi treinado para traduzir: devolve o idioma original | Não serve para espanhol nem para o nosso modelo |
| Tradutor dedicado `m2m100` (Workers AI) | Barato e previsível, frase a frase, sem contexto nem glossário | Fica como reserva |
| **Modelo de linguagem no Workers AI, por frase, com contexto e glossário** | Tradução natural, termos de segurança consistentes, mesma conta e mesma chave que já usamos | **Escolhido** |
| Serviço externo (DeepL, Google) | Boa qualidade | Fornecedor e chave novos sem necessidade |

O nome do modelo de linguagem é configuração, como o do Whisper já é. Fica escolhido por teste, na construção, com um vídeo real da dev (candidatos com preço na tabela de hoje: `gemma-4-26b-a4b-it`, `gpt-oss-120b`, `llama-3.3-70b-instruct-fp8-fast`).

### O que muda no código
- **Servidor:** leitor de WebVTT e montador de frases; tradutor (`WorkersAiTextClient`); a fila passa a olhar linhas de outros idiomas com estado `Queued`; estado, lista, progresso e "desativar" passam a ser por idioma. Sem tabela nova.
- **Operação (tela):** ação "Traduzir legendas" na biblioteca; o painel "Legendas" e o detalhamento mostram os idiomas; baixar e desativar por idioma; a prévia da biblioteca mostra todos os idiomas.
- **Participante:** nada a construir. O menu já existe.

## 6. Parte 2: dublagem (trilhas de áudio)

### Como funciona
1. A operação pede "Dublar" para um vídeo, em inglês, espanhol ou os dois. Se a legenda traduzida não existe, ela é feita antes.
2. Para cada frase traduzida, a fila pede a voz ao Workers AI (`@cf/deepgram/aura-2-en` ou `aura-2-es`), uma frase por pedido.
3. **Encaixe no tempo.** Cada fala é medida e colocada no começo da frase original. Se for mais longa que o espaço até a frase seguinte, é acelerada até 1,35 vez. Se ainda não couber, pede-se uma vez ao modelo de linguagem uma versão mais curta daquela frase. O que sobrar empurra a frase seguinte e é recuperado nos silêncios. O plano de encaixe é uma função pura e testada.
4. **Mistura.** O áudio original fica por baixo, bem baixo (12% do volume, ajustável; 0 tira o original), como em documentário dublado. Isso mantém a música e o ambiente sem precisar separar voz de música.
5. **Arquivo.** A trilha nova é juntada a cada qualidade que o vídeo tem, **sem recodificar a imagem** (`-c:v copy`), e vai para o R2 ao lado do original (`videos/{id}/dub/{idioma}/720p.mp4`, e 480p e 1080p quando existem).
6. O participante vê o menu **Áudio** no player: "Original (Português)", "English", "Español". Trocar de áudio é trocar de arquivo no mesmo ponto, com o mesmo mecanismo da troca de qualidade: o bloqueio de avanço, o que já foi assistido e o plano B pelo servidor continuam valendo.

### Regras
- A dublagem pronta entra no ar, como a legenda. A operação pode desativar por vídeo e idioma.
- O painel mostra, por vídeo, se a fala ficou atrasada (maior atraso em segundos e quantas frases foram aceleradas), para a operação decidir se aceita.
- Legenda traduzida refeita **não** refaz a dublagem sozinha (a voz custa): o vídeo aparece como "dublagem desatualizada" e a operação pede de novo.
- Se o arquivo dublado não tocar por nenhum dos dois caminhos, o player volta para o áudio original e avisa. Dublagem nunca impede ninguém de assistir.
- A cópia dos vídeos na VM continua só com os originais. O arquivo dublado pelo servidor é lido do R2.
- Apagar o vídeo apaga as dublagens.

### Abordagens consideradas: a voz
| Caminho | Custo (minuto de vídeo, por idioma) | Por que sim ou não |
| --- | --- | --- |
| Dublagem pronta da ElevenLabs (v1) | US$ 0,33 com marca d'água, US$ 0,50 sem; a v2 custa US$ 2,20 | Melhor resultado (imita a voz original, preserva a música), mas cerca de 20 vezes mais caro e fornecedor novo |
| **Nossa linha: frase traduzida → voz Aura-2 no Workers AI → encaixe → mistura** | cerca de US$ 0,03 | **Escolhido**: mesma conta, mesma chave, custo de centavos. A voz é de catálogo, não a do apresentador |
| Voz de código aberto rodando na VM | sem custo por minuto | A VM não tem máquina para isso |

A voz fica atrás de uma interface (`ISpeechSynthesizer`). Se um cliente pagar por dublagem com a voz do apresentador, troca-se o fornecedor sem mexer no resto.

### Abordagens consideradas: a entrega
| Caminho | Por que sim ou não |
| --- | --- |
| **Um MP4 a mais por idioma (imagem copiada, áudio trocado)** | **Escolhido.** Um elemento de vídeo só, sincronia perfeita, e tudo o que o player já faz (link assinado, plano B, troca no mesmo ponto) funciona igual. Custa espaço no R2, que é barato |
| Arquivo de áudio separado, tocando junto com o vídeo mudo | Espaço mínimo, mas dois elementos para sincronizar, duas entregas para proteger e problemas conhecidos no iPhone |
| Um MP4 com várias faixas de áudio | Só o Safari deixa trocar de faixa; no Chrome e no Firefox a função vem desligada |
| HLS com faixas de áudio alternativas | É o padrão do mercado, mas troca a entrega e o player inteiros na semana do primeiro dia de uso real. Fica para quando houver motivo maior |

### O que muda no código
- **Servidor:** tabela nova `learning.PlatformVideoDubs` (vídeo, idioma, estado, erro, tentativas, voz, quais qualidades existem, maior atraso, de qual legenda nasceu); `ISpeechSynthesizer` + cliente do Aura-2; planejador de encaixe; ffmpeg para montar a trilha, misturar e juntar; `IPlatformCourseVideoStorage` passa a aceitar o idioma do áudio (chaves novas no R2 e no disco local); `PlaybackSource` ganha `Audio`; a sessão ganha a lista de áudios; `/media` aceita `?audio=`; apagar vídeo apaga o prefixo todo.
- **Player (`@sipat/video-player`):** `VideoSource.audio`; menu "Áudio"; `attach.ts` passa a trocar de fonte por áudio como troca por qualidade; volta ao original se o dublado falhar; textos.
- **Operação (tela):** ação "Dublar", estado por vídeo e idioma no painel, desativar, pedir de novo.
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
| [>] [10] [som] 0:42 / 5:10    [CC][Libras][Áudio][HD][ ] |
+--------------------------------------------------+
```

### Regras
- O botão só aparece em vídeo com glosas prontas. A escolha (ligada ou desligada) fica guardada no navegador.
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

## 8. O que foi verificado e o que não foi

**Confirmado em 06/12/2026**
- O Whisper `turbo` não traduz e o Whisper em geral só traduz para inglês (README oficial).
- O Workers AI tem `m2m100-1.2b` (US$ 0,342 por milhão de tokens), `aura-2-en` e `aura-2-es` (US$ 0,03 por mil caracteres) e Whisper a US$ 0,0005 por minuto. O `melotts` foi descontinuado em 20/11/2026.
- A cota grátis do Workers AI é de 10 mil "neurons" por dia; acima disso exige o plano Workers Paid (US$ 5 por mês). A voz Aura-2 gasta 2.727 neurons por mil caracteres: a cota grátis dá cerca de 4 minutos de fala por dia.
- ElevenLabs: Dublagem v1 a US$ 0,33 (com marca d'água) ou US$ 0,50 por minuto e por idioma; v2 a US$ 2,20.
- Trocar de faixa de áudio dentro de um MP4 (`audioTracks`) só funciona no Safari.
- O widget oficial do VLibras (7.12.3, LGPL-3.0) roda o boneco num `iframe` (`/app/unity/index.html`) comandado por `postMessage` (`playNow`, `setPauseState`, `stopAll`, `setSlider`), e essa página respondeu 200, sem bloqueio de `iframe`.
- O tradutor do VLibras respondeu **500 "Translation Core Unavailable"** em quatro tentativas seguidas (09:07 UTC). O dicionário de sinais respondeu.

**Não verificado**
- O formato exato da resposta do Aura-2 pela API REST (áudio puro ou JSON).
- Qual modelo de linguagem traduz melhor o nosso conteúdo (sai do teste).
- Se a conta Cloudflare da **produção** já tem o Workers Paid.
- Quantos minutos de vídeo a biblioteca de produção tem. As contas abaixo usam uma estimativa.
- O comportamento do boneco ao trocar de frase e o peso no celular (protótipo).
- Termos de uso do VLibras para chamada de servidor: não achei regra publicada. A página oficial só diz "gratuito e de código aberto".
- O preço de armazenamento do R2 não foi reconferido hoje.

## 9. Custos

Estimativa da biblioteca: cerca de 110 vídeos de 5 minutos, 550 minutos. Câmbio suposto de R$ 5,50 por dólar.

| Item | Por vídeo de 5 min | Biblioteca inteira | Recorrente |
| --- | --- | --- | --- |
| Legenda em inglês e espanhol | menos de 1 centavo de dólar | menos de US$ 1 | nada |
| Dublagem em inglês e espanhol (voz) | cerca de US$ 0,27 (R$ 1,50) | cerca de US$ 30 (R$ 165) | nada |
| Espaço no R2 para os arquivos dublados | cerca de 550 MB | cerca de 60 GB | cerca de US$ 0,90 por mês |
| Plano Workers Paid, se a conta ainda não tiver | | | US$ 5 por mês |
| Libras | nada | nada | nada |

Para comparar: a mesma dublagem pela ElevenLabs sairia por cerca de US$ 550 (v1, sem marca d'água).

O custo é por vídeo e uma vez só. Uma SIPAT de 5 dias com 120 minutos de vídeo novo custa cerca de US$ 6,50 (R$ 36) para ter legenda e áudio nos dois idiomas, e serve para todas as empresas que usarem esses vídeos.

## 10. Fila, configuração e operação

- **Uma fila só.** O mesmo trabalhador, um trabalho por vez, nesta ordem: legenda em português, tradução, glosas de Libras, dublagem. O botão "Pausar" do painel pausa tudo.
- **Tudo sob pedido.** Nada novo roda sozinho na biblioteca. `CAPTIONS_AUTO` continua valendo só para o português.
- **Mesma conta e mesma chave** do Workers AI que a legenda já usa.
- **Falha tem a mesma regra de hoje:** três tentativas, com 30 minutos entre elas, e o motivo em palavras no detalhamento. Um trabalho que falha no meio não deixa arquivo pela metade.
- **Vídeo sem fala** não tem tradução, dublagem nem Libras: aparece como "sem fala" nos três.
- **Tradutor do VLibras:** um pedido por vez, com pelo menos 1 segundo entre eles. Os três endereços do governo (tradutor, boneco e dicionário) são configuração, para apontar para outra cópia se um dia for preciso.
- **Quem pode:** as rotas da operação seguem as de legenda (`ManagePlatform`); a rota de Libras do participante passa pela mesma conferência da legenda e do vídeo (`LessonMediaAccessService`).
- **Sessão de vídeo sem viagens a mais ao banco.** Legendas, áudios e Libras do vídeo saem numa consulta só: a abertura do vídeo é o caminho mais quente da plataforma.

## 11. Entrega

Três PRs para a `dev`, um por parte, cada um com a sua versão e a sua nota em `/novidades`:

1. **1.27.0, legendas em inglês e espanhol.** A menor, e a base da dublagem.
2. **1.28.0, Libras.** Começa pelo protótipo. Não custa nada e não depende da tradução.
3. **1.29.0, dublagem.** A maior, e a única que depende de confirmar o plano da Cloudflare.

Produção só com o "sobe" do dono. Como tudo nasce desligado e sob pedido, subir o código não muda nada para quem está assistindo; ainda assim, a recomendação é não subir no meio do primeiro dia de uso real (07/12/2026).

**Testes:** unitários para o que é regra pura (frases, recorte da legenda traduzida, conferência da resposta do tradutor, plano de encaixe da dublagem, maestro da Libras, escolha de fonte por áudio no player). O resto é conferido na dev com um vídeo real: ler, ouvir e ver o boneco antes de pedir a biblioteca.

## 12. Decisões que são do dono

1. **Workers Paid na conta Cloudflare da produção** (US$ 5 por mês), se ainda não tiver. Sem ele a dublagem não cabe na cota grátis.
2. **Ordem das três partes** (seção 11).
3. **Estilo da dublagem:** original baixinho por baixo (proposto) ou só a voz nova.
4. **Quando sobe para a produção.**

## 13. Escolhas minhas (para conferir)

- Inglês e espanhol primeiro, pelos dois idiomas que a voz escolhida tem.
- Tradução por frase com modelo de linguagem, e `m2m100` de reserva.
- Voz Aura-2 pelo custo; ElevenLabs fica como troca possível.
- Um MP4 por idioma em vez de áudio separado ou HLS.
- Todas as qualidades do vídeo ganham a versão dublada (menus iguais em qualquer áudio).
- A cópia na VM não guarda os dublados.
- Dublagem não se refaz sozinha quando a legenda muda.
- Libras com o boneco ao vivo, glosas preparadas no servidor, caixa no canto superior direito, boneco Ícaro.
- Uma fila só, com um botão de pausa só.
- Sem trava por plano e só para vídeos da operação, por enquanto.

## 14. O que fica para quem constrói

- Nome e forma exata das rotas novas e dos campos de estado por idioma, seguindo as que existem.
- Como montar a trilha no ffmpeg (atrasos e mistura, ou concatenação com silêncios), desde que seja determinístico, sem decodificar a imagem e em prioridade baixa.
- O texto do pedido ao modelo de linguagem e o glossário inicial.
- Tamanho exato e acabamento da caixa de Libras, conferidos por print na dev.
- Migrações do EF feitas à mão, com a conferência do snapshot.

## 15. Fontes

- Whisper, README oficial (o `turbo` não traduz): https://github.com/openai/whisper
- Workers AI, preços: https://developers.cloudflare.com/workers-ai/platform/pricing/
- Workers AI, Whisper turbo (parâmetros): https://developers.cloudflare.com/workers-ai/models/whisper-large-v3-turbo/
- Workers AI, `aura-2-es` e `aura-2-en`: https://developers.cloudflare.com/workers-ai/models/aura-2-es/ e https://developers.cloudflare.com/workers-ai/models/aura-2-en/
- Workers AI, `m2m100-1.2b`: https://developers.cloudflare.com/workers-ai/models/m2m100-1.2b/
- Workers AI, `melotts` (descontinuado): https://developers.cloudflare.com/workers-ai/models/melotts/
- ElevenLabs, preços da API: https://elevenlabs.io/pricing/api e https://elevenlabs.io/docs/help-center/product/dubbing/how-much-does-dubbing-cost
- `audioTracks` nos navegadores: https://caniuse.com/audiotracks e https://developer.mozilla.org/en-US/docs/Web/API/HTMLMediaElement/audioTracks
- VLibras, página oficial: https://www.gov.br/governodigital/pt-br/acessibilidade-e-usuario/vlibras
- VLibras, widget e extensões (código): https://github.com/spbgovbr-vlibras/vlibras-web-browsers
- VLibras, player web (código): https://github.com/spbgovbr-vlibras/vlibras-player-webjs
- VLibras, API de tradução (código): https://github.com/spbgovbr-vlibras/vlibras-translator-api

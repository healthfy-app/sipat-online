# Jogos dos treinamentos

Um jogo entra na lista do dia, entre os vídeos, ou no meio de um vídeo, na minutagem escolhida. Ele nunca bloqueia: a
pessoa pode pular, e o certificado depende só dos vídeos. Todos são em 2D e feitos com o conteúdo do próprio treinamento.

## Os tipos

| Jogo | Na API | O que se escreve | O que a pessoa faz | Câmera |
| --- | --- | --- | --- | --- |
| Quiz | `Quiz` | Perguntas com 2 a 6 alternativas | Escolhe a resposta e vê na hora qual era a certa | Dedos |
| Simulador de cenários | `Scenario` | Situações com atitudes possíveis | Escolhe a melhor atitude | Dedos |
| Seguro ou arriscado? | `SafeOrRisky` | De 3 a 20 situações, com o porquê | Leva a carta para um lado ou para o outro | Cabeça |
| Corta o risco | `RiskCut` | As mesmas cartas, com pelo menos uma de cada lado | Corta o que é arriscado e deixa passar o que é seguro | Mão |
| Separa certo | `Sorting` | De 2 a 4 caixas com as suas cartas | Leva cada carta para a caixa certa | |
| Complete a frase | `FillGap` | De 2 a 12 frases, com a palavra que falta | Encaixa a palavra na frase | |
| Jogo da memória | `Memory` | De 2 a 12 pares que se completam; cada par pode ter uma foto | Acha a carta que completa a outra: texto com texto, ou foto com texto | |
| Caça-palavras | `WordSearch` | Palavras e o que cada uma quer dizer | Acha as palavras no quadro de letras | |
| Palavra secreta | `SecretWord` | Palavras e o que cada uma quer dizer | Descobre a palavra pela dica, letra por letra | |
| Quebra-cabeça | `Puzzle` | Uma imagem | Encaixa as peças no lugar | |
| Ordenação | `Ordering` | De 2 a 12 etapas, na ordem certa | Põe as etapas em ordem | |
| Caça aos riscos | `RiskSpotting` | Imagem com áreas de risco | Toca nos riscos | |

Caça aos riscos está aposentado: os que existem continuam abrindo, e não se criam novos.

Os limites ficam em `GameLimits.cs` e `src/lib/limits.ts`, e um teste confere que são os mesmos. O que cada tipo exige está
em `GameContentRules.cs` (servidor) e `isPlayable.ts` (tela).

**Outro jogo com este conteúdo**, no menu de cada jogo da biblioteca, abre um jogo novo já preenchido com o que o conteúdo
permite: os pares de um jogo da memória viram caça-palavras, palavra secreta ou quiz (`src/courseCatalog/games/remakes.ts`).

## Fotos prontas

Os jogos com foto são para mostrar o que a pessoa encontra no trabalho: o EPI, a placa, o extintor. O app já traz 54 fotos
assim, em `public/game-photos`: 42 quadradas, para as cartas do jogo da memória, e 12 cenas, para o quebra-cabeça. O
endereço de cada uma é `/game-photos/<arquivo>`, aceito como imagem de um par ou de um quebra-cabeça sem novo envio.

A lista, a origem de cada foto e as regras para acrescentar outra (sem rosto que dê para reconhecer, sem marca à vista,
sem texto em outra língua) estão em [FOTOS-DOS-JOGOS.md](FOTOS-DOS-JOGOS.md). Os dados de exemplo trazem sete jogos da
memória e doze quebra-cabeças feitos com elas (`DemoPhotoGames.cs`).

No jogo da memória, o texto de cada carta fica curto, em palavras curtas: no celular são três cartas por linha, e cabem
umas dez letras em cada linha da carta. Palavra maior é dividida em sílabas, ou no meio onde o navegador não sabe dividir.

## Pontos e níveis

- Cada acerto vale 100 pontos (par da memória, 200; carta separada, 60), vezes o combo, que vai até 3, vezes o nível:
  fácil 0,75, médio 1, difícil 1,5. No quiz, responder depressa soma até 50. Na palavra secreta, cada luz acesa soma 10.
- A tela conta os pontos e o servidor limita: `GameScoreCeiling.cs` calcula o máximo possível de cada jogo, e um pedido que
  diga mais fica só com isso. `tests/shared/game-points.json` é lido pelos testes dos dois lados.
- O nível muda o jogo, e não só os pontos. O que muda em cada um está em `src/games/difficulty.tsx`.
- No fim, "Vale rever" mostra o que a pessoa errou, com a resposta certa. Isso fica na tela e não vai para o servidor.
- Só o jogo marcado para o ranking conta no ranking, com o melhor resultado da pessoa.

## Câmera

Quatro jogos também se jogam com a câmera: inclinar a cabeça, mostrar os dedos ou cortar o ar com a mão. É uma opção na
abertura do jogo, e quem joga tocando na tela ganha os mesmos pontos.

- **A imagem não sai do aparelho.** Ela é lida ali mesmo, por um modelo do Google MediaPipe servido pelo nosso endereço.
  Nada é gravado nem enviado. A câmera desliga no fim do jogo, ao sair e em "Desligar a câmera".
- O primeiro uso baixa cerca de 6 MB (cabeça) ou 8 MB (mão), e a tela diz isso antes. Quem não usa a câmera não baixa nada.
- Antes de o navegador pedir a câmera, uma tela mostra o gesto desenhado, com o que ele responde, e diz o que acontece
  com a imagem (`CameraAbout.tsx`, `GestureDrawing.tsx`). O texto e os desenhos de cada jogo ficam em `cameraUses.ts`.
- Antes de valer, a pessoa testa o gesto uma vez, com o desenho dele no canto do quadro. Inclinar a cabeça e mostrar os
  dedos só contam quando mantidos por um instante, e perder o rosto ou a mão de vista não conta como erro.
- A câmera só aparece onde funciona: endereço com HTTPS e navegador recente (no iPhone, iOS 17 ou mais novo). Aparelho que
  não acompanha volta para o toque.
- A biblioteca fica presa na versão 0.10.35; o motivo e a origem dos modelos estão em `src/games/camera/models/README.md`.

## A tela de quem joga

Quem joga é gente simples, no celular, e muitas vezes com a barra do navegador à mostra (360 × 672). Todo tabuleiro segue
as mesmas regras:

- **A moldura não muda de tamanho.** Ela ocupa a tela do celular do começo ao fim, e o tabuleiro se arruma dentro dela
  (`flex-1`). O que avança o jogo fica no pé, largo, sempre no mesmo lugar (`boardFoot` e `footButton`, em
  `stageLooks.ts`).
- **Tudo à vista sem rolar** em 360 × 672, enquanto o conteúdo deixar: a memória e o quebra-cabeça medem a altura da
  tela para caber.
- **Um contador e um relógio por tela.** O tabuleiro que já diz "Pergunta 2 de 5" marca `counted` no progresso, e o que
  tem relógio próprio marca `timed` (`HudProgress`, em `gameKit.ts`).
- **Nada escrito com menos de 14 px**, e as instruções em palavras do dia a dia: "vale mais pontos", e não "multiplica"
  nem "combo".
- **O que se toca tem pelo menos 44 px** e responde ao toque (`active:scale`).

## Para criar um tipo novo

1. Servidor: `GamificationGameType.cs`, `GameKinds.cs`, `GameContentRules.cs` e `GameScoreCeiling.cs`.
2. Tela do jogo: o tipo em `src/api/games.ts`, o tabuleiro em `src/games/`, a entrada em `GamePlayer.tsx`, `isPlayable.ts`,
   `gameTypes.ts` (as instruções), `gamificationGames.ts` (a biblioteca) e `difficulty.tsx`.
3. Editor: `GameContentEditor.tsx`, `useGameDraft.ts` e o desenho em `GameTypeGrid.tsx`.
4. Casos de pontos em `tests/shared/game-points.json` e as frases novas em `src/i18n/es.ts`.

No banco, o tipo é um número e o conteúdo é um JSON: tipo novo não precisa de migração, e os números já usados não mudam.

## Pesquisa de dezembro de 2026

- As plataformas de curso repetem os mesmos formatos com o conteúdo do cliente:
  [SC Training](https://support.edapp.com/game-templates), [Educaplay](https://www.educaplay.com/) e
  [ELB Learning](https://products.elblearning.com/create-learning/the-training-arcade). Daí vieram separar em grupos,
  completar a frase, caça-palavras e palavra secreta.
- Com câmera, os jogos que as pessoas já conhecem são o quiz de inclinar a cabeça
  ([exemplo aberto](https://awesome.ecosyste.ms/projects/github.com%2Fmichaelszilagyi%2FTikTok-Interactive-Quiz-Filter)) e
  o de cortar com a mão ([jogos de webcam](https://itch.io/games/input-webcam)). Não encontramos plataforma de SIPAT com
  jogo de câmera.
- Lembrar a resposta ensina mais do que reler:
  [Karpicke, 2025](https://learninglab.psych.purdue.edu/downloads/2025/2025_Karpicke_Retrieval_Based_Learning_Review.pdf).

# Filme da marca SIPAT Online

Um vídeo curto, feito em código, para a página inicial e a página de vendas: as letras embaralhadas se organizam em
SIPAT, cada letra abre a sua palavra (Semana Interna de Prevenção de Acidentes do Trabalho) e tudo fecha na marca do
site (a engrenagem e o nome "SIPAT Online").

## Arquivos

- `filme.html` e `filme.js`: o filme. Usa as fontes e as cores do site e a engrenagem de `public/favicon.svg`.
  Tudo o que aparece é função do tempo (`window.__quadro(t)`), então cada quadro sai igual toda vez.
- `render.mjs`: fotografa o filme quadro a quadro no Chrome sem janela e monta o MP4 com o ffmpeg.
- `saida/`: o que o render produz. Não vai para o repositório.

## Como gerar

Precisa do Chrome instalado e do `ffmpeg` no PATH.

```
npm install
npm run filme                          # o filme inteiro (uns 5 minutos)
node render.mjs --quadros 2.7,8.9,14   # só esses instantes, em PNG, para conferir um ajuste
```

Saem em `saida/`:

- `sipat-online-marca.mp4`: 1920×1080, 60 quadros por segundo, sem som, termina apagando para tocar em laço;
- `sipat-online-marca-uma-vez.mp4`: o mesmo, parando na marca pronta, para tocar uma vez e ficar no último quadro;
- `capa.png`: a marca pronta, para usar de imagem de espera do vídeo.

Para ver no navegador, sirva a pasta (`npx serve .` ou parecido) e abra `filme.html`: toca em laço no tamanho da
janela. `filme.html?t=6.2` mostra um instante parado.

## Onde mexer

Os tempos do roteiro estão no bloco "roteiro" do `filme.js`, em segundos, cada trecho com um comentário. As medidas
(tamanho das letras, posição da coluna, tamanho da marca) estão no bloco "medidas".

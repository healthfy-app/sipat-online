# SipatLibras

O boneco de Libras (VLibras, Governo Federal e UFPB, LGPL-3.0) servido pela própria plataforma. É um serviço à parte do
site, como o player é um pacote à parte: uma imagem Docker pequena (nginx) com duas funções.

| Endereço | O que entrega |
| --- | --- |
| `/libras/avatar/` | Os arquivos do boneco (Unity WebGL, 20 MB). O navegador baixa uma vez e guarda. |
| `/libras/sinais/…` | Cada sinal que o boneco pede. Vem do dicionário do governo na primeira vez e fica guardado no disco (volume `libras-signs`, até 1 GB). |
| `/health` | `ok` |

## Por que existe

Cada sinal levava de 0,5 a 1,1 s para vir do dicionário do governo, sem cache, no meio da frase. Daqui ele sai do disco
da VM, e o player ainda busca os sinais dos próximos 45 segundos antes de precisar deles.

## De onde vêm os arquivos

Nada do VLibras fica neste repositório. O `Dockerfile` baixa os sete arquivos do boneco do repositório oficial
(`spbgovbr-vlibras/vlibras-web-browsers`) numa revisão fixa (`VLIBRAS_REVISION`) e confere a soma de cada um com
`avatar.sha256`. Para trocar de versão: mudar a revisão, baixar os arquivos, refazer as somas.

## Deploy

A imagem leva no nome a soma dos arquivos desta pasta. O `deploy/scripts/deploy-vm.sh` pergunta à VM se ela já tem essa
imagem; se tem, não monta nem envia de novo. Ou seja: vai uma vez, e só volta a ir quando algo desta pasta mudar.

O site chega aqui pelo nginx do `web` (`location /libras/`). Se este serviço estiver parado, o site funciona igual e o
player usa o boneco do governo.

## Rodar sozinho

```sh
docker network create libras
docker run --rm --network libras -p 8089:8080 $(docker build -q src/Web/SipatLibras)
curl -I http://localhost:8089/libras/avatar/index.html
curl -I http://localhost:8089/libras/sinais/2018.3.1/WEBGL/CASA   # X-Libras-Cache: MISS, depois HIT
```

## Bancada

Para ver e medir o boneco no player, sem subir o site: com este serviço rodando sozinho (acima), no pacote do player
(`src/Web/SipatVideoPlayer`):

```sh
LIBRAS_LAB_MEDIA=/pasta/com/os/arquivos npm run libras-lab   # http://127.0.0.1:5197/libras-lab.html?w=1100
```

A pasta tem `teste.mp4`, `legendas.pt-BR.vtt` e `libras.vtt` (os sinais de cada frase, como o servidor os guarda). A
página guarda em `window.__lab.log` tudo o que o player e o boneco dizem um ao outro, com o relógio e o tempo do vídeo.

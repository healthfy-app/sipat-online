/*
 * Fotografa o filme.html quadro a quadro no Chrome sem janela e junta os quadros em vídeo com o ffmpeg.
 *
 *   node render.mjs                      o filme inteiro: saida/sipat-online-marca.mp4, a versão sem o apagar do fim e a capa
 *   node render.mjs --quadros 1,2.5,6    só esses instantes (em segundos), em PNG, para conferir
 *   node render.mjs --fps 30             outra cadência (o padrão é 60)
 *
 * Precisa do Chrome instalado (ou CHROME=caminho) e do ffmpeg no PATH.
 */
import { spawn } from 'node:child_process';
import { once } from 'node:events';
import fs from 'node:fs';
import http from 'node:http';
import path from 'node:path';
import { fileURLToPath } from 'node:url';
import puppeteer from 'puppeteer-core';

const raiz = path.dirname(fileURLToPath(import.meta.url));
const saida = path.join(raiz, 'saida');
const args = process.argv.slice(2);
const opcao = (nome, padrao) => { const i = args.indexOf('--' + nome); return i < 0 ? padrao : args[i + 1]; };
const fps = Number(opcao('fps', 60));
const chrome = process.env.CHROME || ['C:/Program Files/Google/Chrome/Application/chrome.exe', 'C:/Program Files (x86)/Google/Chrome/Application/chrome.exe', '/usr/bin/google-chrome', '/Applications/Google Chrome.app/Contents/MacOS/Google Chrome'].find(caminho => fs.existsSync(caminho));
if (!chrome) throw new Error('Chrome não encontrado: informe o caminho em CHROME.');

// o filme é servido por http porque as fontes e os scripts não carregam de file://
const tipos = { '.html': 'text/html; charset=utf-8', '.js': 'text/javascript; charset=utf-8', '.woff2': 'font/woff2' };
const servidor = http.createServer((pedido, resposta) => {
  const arquivo = path.normalize(path.join(raiz, decodeURIComponent(new URL(pedido.url, 'http://local').pathname)));
  if (!arquivo.startsWith(raiz)) { resposta.writeHead(403).end(); return; }
  fs.readFile(arquivo, (erro, dados) => {
    if (erro) { resposta.writeHead(404).end(); return; }
    resposta.writeHead(200, { 'Content-Type': tipos[path.extname(arquivo)] ?? 'application/octet-stream' }).end(dados);
  });
});
await new Promise(pronto => servidor.listen(0, '127.0.0.1', pronto));

const navegador = await puppeteer.launch({
  executablePath: chrome, headless: true, defaultViewport: { width: 1920, height: 1080, deviceScaleFactor: 1 },
  args: ['--hide-scrollbars', '--force-color-profile=srgb', '--disable-lcd-text', '--font-render-hinting=none', '--force-device-scale-factor=1'],
});

function ffmpeg(parametros, entrada = 'ignore') {
  const processo = spawn('ffmpeg', ['-loglevel', 'error', '-y', ...parametros], { stdio: [entrada, 'inherit', 'inherit'] });
  const fim = once(processo, 'close').then(([codigo]) => { if (codigo !== 0) throw new Error('ffmpeg saiu com ' + codigo); });
  return { processo, fim };
}

try {
  const pagina = await navegador.newPage();
  pagina.on('pageerror', erro => console.error('[erro na página]', erro.message));
  pagina.on('console', mensagem => { if (mensagem.type() === 'error') console.error('[página]', mensagem.text()); });
  await pagina.goto(`http://127.0.0.1:${servidor.address().port}/filme.html?render`, { waitUntil: 'load' });
  await pagina.waitForFunction('window.__pronto === true', { timeout: 30000 });
  const filme = await pagina.evaluate(() => window.__filme), protocolo = await pagina.createCDPSession();
  // o quadro só é fotografado depois de o navegador desenhar o instante pedido
  const foto = async t => {
    await pagina.evaluate(instante => new Promise(desenhado => { window.__quadro(instante); requestAnimationFrame(() => requestAnimationFrame(desenhado)); }), t);
    return Buffer.from((await protocolo.send('Page.captureScreenshot', { format: 'png', optimizeForSpeed: true })).data, 'base64');
  };
  fs.mkdirSync(saida, { recursive: true });

  const pedidos = opcao('quadros');
  if (pedidos) {
    const pasta = path.join(saida, 'quadros');
    fs.mkdirSync(pasta, { recursive: true });
    for (const t of pedidos.split(',').map(Number)) fs.writeFileSync(path.join(pasta, `q-${t.toFixed(2).padStart(5, '0')}.png`), await foto(t));
    console.log(JSON.stringify(filme));
  } else {
    const total = Math.round(filme.duracao * fps), mestre = path.join(saida, 'mestre.mkv'), inicio = Date.now();
    console.log(`${filme.duracao} s · ${total} quadros a ${fps} por segundo`);
    // primeiro um mestre sem perda e leve de gravar; os arquivos finais saem dele, com o Chrome já fechado
    const grava = ffmpeg(['-f', 'image2pipe', '-framerate', String(fps), '-c:v', 'png', '-i', '-', '-c:v', 'libx264rgb', '-preset', 'ultrafast', '-qp', '0', mestre], 'pipe');
    for (let quadro = 0; quadro < total; quadro++) {
      if (!grava.processo.stdin.write(await foto(quadro / fps))) await once(grava.processo.stdin, 'drain');
      if (quadro % 120 === 0) console.log(`quadro ${quadro} de ${total}`);
    }
    grava.processo.stdin.end();
    await grava.fim;
    fs.writeFileSync(path.join(saida, 'capa.png'), await foto(filme.capa));
    await navegador.close();
    console.log(`quadros prontos em ${Math.round((Date.now() - inicio) / 1000)} s; gerando os vídeos`);

    // H.264 que toca em todo navegador: 4:2:0, cores em BT.709 ditas no arquivo, índice no começo, sem faixa de som.
    // O fundo é chapado e parado: os quadros-chave custam pouco e o que não se mexe não gasta nada.
    const h264 = ['-vf', 'scale=in_range=pc:out_range=tv:out_color_matrix=bt709:flags=accurate_rnd+full_chroma_int,format=yuv420p,setparams=color_primaries=bt709:color_trc=bt709:colorspace=bt709:range=tv',
      '-c:v', 'libx264', '-preset', 'slow', '-crf', opcao('crf', '18'), '-profile:v', 'high', '-x264-params', 'aq-mode=3', '-g', String(fps * 5), '-threads', '4', '-movflags', '+faststart', '-an'];
    await ffmpeg(['-i', mestre, ...h264, path.join(saida, 'sipat-online-marca.mp4')]).fim;
    // a mesma coisa parando na marca pronta, para tocar uma vez só e ficar no último quadro
    await ffmpeg(['-i', mestre, '-t', String(filme.fimDaMarca), ...h264, path.join(saida, 'sipat-online-marca-uma-vez.mp4')]).fim;
    for (const nome of ['sipat-online-marca.mp4', 'sipat-online-marca-uma-vez.mp4']) console.log(nome, (fs.statSync(path.join(saida, nome)).size / 1048576).toFixed(2) + ' MB');
  }
} finally {
  await navegador.close().catch(() => {});
  servidor.close();
}

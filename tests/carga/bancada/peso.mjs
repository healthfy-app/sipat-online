// Do que é feito o que o navegador baixa: node peso.mjs <pasta dist construída com --sourcemap --manifest> [arquivo.js ...]
// Sem nomes de arquivo, olha o que a primeira tela baixa (o JavaScript e o CSS que index.html pede); com o manifesto, diz
// também quanto cada tela soma a isso.
import { existsSync, readFileSync } from 'node:fs';
import { join } from 'node:path';
import { brotliCompressSync, gzipSync } from 'node:zlib';

const [pasta, ...pedidos] = process.argv.slice(2);
const html = readFileSync(join(pasta, 'index.html'), 'utf8');
const iniciais = [...html.matchAll(/(?:src|href)="\/([^"]+\.(?:js|css))"/g)].map(achado => achado[1]);
const letras = 'ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789+/';

/** Quantos bytes do arquivo gerado vêm de cada fonte, pelo mapa. */
function porFonte(codigo, mapa) {
  const linhas = codigo.split('\n'), soma = new Map();
  let fonte = 0;
  mapa.mappings.split(';').forEach((linha, n) => {
    let coluna = 0;
    const trechos = [];
    for (const trecho of linha.split(',')) {
      if (!trecho) continue;
      const valores = [];
      let valor = 0, passo = 0;
      for (const letra of trecho) {
        const bits = letras.indexOf(letra);
        valor += (bits & 31) << passo;
        if (bits & 32) passo += 5; else { valores.push(valor & 1 ? -(valor >> 1) : valor >> 1); valor = passo = 0; }
      }
      coluna += valores[0];
      if (valores.length > 1) fonte += valores[1];
      trechos.push([coluna, valores.length > 1 ? mapa.sources[fonte] : '(sem fonte)']);
    }
    trechos.forEach(([inicio, nome], i) => soma.set(nome, (soma.get(nome) ?? 0) + (trechos[i + 1]?.[0] ?? linhas[n]?.length ?? inicio) - inicio));
  });
  return soma;
}

const kb = bytes => (bytes / 1024).toFixed(0).padStart(5);
const tamanhos = nome => {
  const bytes = readFileSync(join(pasta, nome));
  return [bytes.length, gzipSync(bytes, { level: 5 }).length, brotliCompressSync(bytes).length];
};
const manifesto = join(pasta, '.vite/manifest.json');
if (existsSync(manifesto)) {
  const partes = JSON.parse(readFileSync(manifesto, 'utf8'));
  const com = (chave, vistos = new Set()) => {
    if (!vistos.has(chave)) { vistos.add(chave); (partes[chave].imports ?? []).forEach(outra => com(outra, vistos)); }
    return vistos;
  };
  const entrada = Object.keys(partes).find(chave => partes[chave].isEntry), primeira = com(entrada);
  console.log('\n### Cada tela, além da primeira: arquivos, KB, gzip, brotli');
  const somar = (nome, chaves) => {
    const total = [...chaves].map(chave => tamanhos(partes[chave].file)).reduce((a, b) => a.map((v, i) => v + b[i]), [0, 0, 0]);
    return { nome, chaves, total };
  };
  const telas = [somar('(a primeira)', primeira), ...Object.keys(partes).filter(chave => partes[chave].isDynamicEntry)
    .map(chave => somar(chave.replace('src/', ''), new Set([...com(chave)].filter(outra => !primeira.has(outra)))))];
  for (const { nome, chaves, total } of telas.sort((a, b) => b.total[2] - a.total[2])) {
    if (total[2] > 1500) console.log(`${String(chaves.size).padStart(4)} ${total.map(kb).join(' ')}  ${nome}`);
  }
}

const grupo = fonte => {
  const pacote = /node_modules\/((?:@[^/]+\/)?[^/]+)/.exec(fonte);
  if (pacote) return pacote[1];
  const nossa = /(?:SipatOnline\.Web|SipatVideoPlayer)\/src\/([^/]+)/.exec(fonte) ?? /^(?:\.\.\/)*src\/([^/]+)/.exec(fonte);
  return nossa ? `src/${nossa[1]}` : fonte;
};
for (const nome of pedidos.length ? pedidos : iniciais) {
  const bytes = readFileSync(join(pasta, nome));
  console.log(`\n### ${nome}: ${(bytes.length / 1024).toFixed(0)} KB, gzip ${(gzipSync(bytes, { level: 5 }).length / 1024).toFixed(0)} KB, brotli ${(brotliCompressSync(bytes).length / 1024).toFixed(0)} KB`);
  if (!nome.endsWith('.js') || !existsSync(join(pasta, `${nome}.map`))) continue;
  const fontes = porFonte(bytes.toString(), JSON.parse(readFileSync(join(pasta, `${nome}.map`), 'utf8')));
  const grupos = new Map();
  for (const [fonte, tamanho] of fontes) {
    const g = grupos.get(grupo(fonte)) ?? { tamanho: 0, fontes: [] };
    g.tamanho += tamanho;
    g.fontes.push([tamanho, fonte]);
    grupos.set(grupo(fonte), g);
  }
  for (const [g, { tamanho, fontes: dele }] of [...grupos].sort((a, b) => b[1].tamanho - a[1].tamanho).slice(0, 60)) {
    if (tamanho < 700) continue;
    const maiores = dele.sort((a, b) => b[0] - a[0]).slice(0, 5).map(([t, f]) => `${f.split('/').slice(-2).join('/')} ${(t / 1024).toFixed(1)}`).join(', ');
    console.log(`${(tamanho / 1024).toFixed(1).padStart(7)} KB  ${g}  (${maiores})`);
  }
}

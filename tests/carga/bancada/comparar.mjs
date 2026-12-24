// Põe duas medições lado a lado, em Markdown: node comparar.mjs <antes.json> <depois.json>
import { readFileSync } from 'node:fs';

const [antes, depois] = process.argv.slice(2).map(arquivo => JSON.parse(readFileSync(arquivo, 'utf8')));
const par = (a, b, casas = 1) => a === undefined || b === undefined ? `${a ?? '–'} → ${b ?? '–'}`
  : Math.abs(a - b) < 0.05 * Math.max(a, b) ? `${b.toFixed(casas)}` : `${a.toFixed(casas)} → **${b.toFixed(casas)}**`;
const linhas = [];
const tabela = (titulo, colunas, dados) => linhas.push(`\n### ${titulo}\n`, `| ${colunas.join(' | ')} |`, `|${colunas.map((_, i) => i ? '--:' : '---').join('|')}|`,
  ...dados.map(linha => `| ${linha.join(' | ')} |`));

linhas.push('Um número só: a diferença ficou abaixo de 5%. CPU em ms por chamada (API + banco + nginx).');
const velhas = new Map(antes.rotas.map(rota => [rota.nome, rota]));
const soma = rota => rota?.cpu && rota.cpu.api + rota.cpu.postgres + rota.cpu.web;
tabela('Por rota, uma chamada de cada vez', ['rota', 'p50 ms', 'p95 ms', 'consultas', 'banco ms', 'CPU ms', 'KB na rede', 'KB inteiro'],
  depois.rotas.map(rota => {
    const velha = velhas.get(rota.nome) ?? {};
    if (rota.erro || velha.erro) return [rota.nome, rota.erro ?? velha.erro, '', '', '', '', '', ''];
    return [rota.nome, par(velha.p50, rota.p50), par(velha.p95, rota.p95), par(velha.consultas, rota.consultas), par(velha.banco, rota.banco, 2),
      par(soma(velha), soma(rota)), par(velha.kb, rota.kb), par(velha.kbInteiro, rota.kbInteiro)];
  }));
const cheias = new Map(antes.vazao.map(item => [item.nome, item]));
tabela('Muita gente ao mesmo tempo', ['rota', 'simultâneos', 'por segundo', 'p50 ms', 'p95 ms', 'p99 ms', 'CPU ms por chamada', 'falhas'],
  depois.vazao.map(item => {
    const velha = cheias.get(item.nome) ?? {};
    return [item.nome, item.simultaneos, par(velha.porSegundo, item.porSegundo, 0), par(velha.p50, item.p50), par(velha.p95, item.p95), par(velha.p99, item.p99),
      par(soma(velha), soma(item), 2), JSON.stringify(item.falhas)];
  }));
tabela('Começo do turno: 600 logins, 100 de cada vez', ['medida', 'valor'], Object.keys(depois.turno).map(nome => [nome, par(antes.turno[nome], depois.turno[nome])]));
tabela('Memória no fim (MB)', ['serviço', 'valor'], Object.keys(depois.memoria).map(nome => [nome, par(antes.memoria[nome], depois.memoria[nome], 0)]));
for (const tela of depois.telas ?? []) {
  const velha = antes.telas?.find(item => item.nome === tela.nome) ?? {};
  tabela(`Tela: ${tela.nome}`, ['medida', 'valor'], Object.keys(tela.medidas).map(nome => [nome, par(velha.medidas?.[nome], tela.medidas[nome], 0)]));
}
linhas.push('\n### As consultas mais caras de cada rota (depois)\n');
for (const rota of [...depois.rotas].filter(item => item.piores).sort((a, b) => b.banco - a.banco).slice(0, 25)) {
  linhas.push(`- **${rota.nome}** (${rota.banco} ms)`, ...rota.piores.slice(0, 3).map(item => `  - ${item.ms} ms, ${item.vezes}×, ${item.linhas} linhas: \`${item.texto.slice(0, 260).replaceAll('`', '')}\``));
}
console.log(linhas.join('\n'));

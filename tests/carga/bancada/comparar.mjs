// Põe duas medições lado a lado, em Markdown: node comparar.mjs <antes.json> <depois.json>. Cada parte só sai se foi medida.
import { readFileSync } from 'node:fs';

const [antes, depois] = process.argv.slice(2).map(arquivo => JSON.parse(readFileSync(arquivo, 'utf8')));
const par = (a, b, casas = 1) => a === undefined || b === undefined ? `${a ?? '–'} → ${b ?? '–'}`
  : Math.abs(a - b) <= 0.05 * Math.max(a, b) ? `${b.toFixed(casas)}` : `${a.toFixed(casas)} → **${b.toFixed(casas)}**`;
const linhas = ['Um número só: a diferença ficou abaixo de 5%. CPU em ms por chamada (API + banco + nginx + painel da telemetria).'];
const tabela = (titulo, colunas, dados) => linhas.push(`\n### ${titulo}\n`, `| ${colunas.join(' | ')} |`, `|${colunas.map((_, i) => i ? '--:' : '---').join('|')}|`,
  ...dados.map(linha => `| ${linha.join(' | ')} |`));
const medida = (titulo, velha, nova, casas) => nova && tabela(titulo, ['medida', 'valor'], Object.keys(nova).map(nome => [nome, par(velha?.[nome], nova[nome], casas)]));
/** Cada item novo com o velho do mesmo nome. */
const pares = parte => (depois[parte] ?? []).map(novo => [antes[parte]?.find(item => item.nome === novo.nome) ?? {}, novo]);
const soma = item => item.cpu && Object.values(item.cpu).reduce((total, ms) => total + ms, 0);

if (depois.rotas) {
  tabela('Por rota, uma chamada de cada vez', ['rota', 'p50 ms', 'p95 ms', 'consultas', 'banco ms', 'CPU ms', 'KB na rede', 'KB inteiro'], pares('rotas').map(([velha, rota]) =>
    rota.erro || velha.erro ? [rota.nome, rota.erro ?? velha.erro, '', '', '', '', '', '']
      : [rota.nome, par(velha.p50, rota.p50), par(velha.p95, rota.p95), par(velha.consultas, rota.consultas), par(velha.banco, rota.banco, 2),
        par(soma(velha), soma(rota)), par(velha.kb, rota.kb), par(velha.kbInteiro, rota.kbInteiro)]));
  tabela('Muita gente ao mesmo tempo', ['rota', 'simultâneos', 'por segundo', 'p50 ms', 'p95 ms', 'p99 ms', 'CPU ms por chamada', 'falhas'], pares('vazao').map(([velha, item]) =>
    [item.nome, item.simultaneos, par(velha.porSegundo, item.porSegundo, 0), par(velha.p50, item.p50), par(velha.p95, item.p95), par(velha.p99, item.p99),
      par(soma(velha), soma(item), 2), JSON.stringify(item.falhas)]));
  medida('Começo do turno: 600 logins, 100 de cada vez', antes.turno, depois.turno);
  medida('6.000 pessoas com a página aberta', antes.conexoes, depois.conexoes, 0);
  medida('Memória no fim (MB)', antes.memoria, depois.memoria, 0);
}
if (depois.toques?.length) {
  const nomes = Object.keys(depois.toques[0].medidas);
  tabela('Toques, dentro da mesma visita', ['toque', ...nomes], pares('toques').map(([velho, toque]) => [toque.nome, ...nomes.map(nome => par(velho.medidas?.[nome], toque.medidas[nome], 0))]));
}
for (const [velha, tela] of pares('telas')) medida(`Tela: ${tela.nome}`, velha.medidas, tela.medidas, 0);
if (depois.rotas) {
  linhas.push('\n### As consultas mais caras de cada rota (depois)\n');
  for (const rota of depois.rotas.filter(item => item.piores).sort((a, b) => b.banco - a.banco).slice(0, 25)) {
    linhas.push(`- **${rota.nome}** (${rota.banco} ms)`, ...rota.piores.slice(0, 3).map(item => `  - ${item.ms} ms, ${item.vezes}×, ${item.linhas} linhas: \`${item.texto.slice(0, 260).replaceAll('`', '')}\``));
  }
}
console.log(linhas.join('\n'));

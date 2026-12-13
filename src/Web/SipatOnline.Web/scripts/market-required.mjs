// Counts, state by state and city by city, the establishments the NR-5 obliges to keep a CIPA (and so to hold a SIPAT),
// among the small and medium ones. Run: node scripts/market-required.mjs <data dir> <out market.ts> <out cidades-mercado.json>
//
// What it reads in <data dir>:
//   g<band>.json  SIDRA table 9529 (CEMPRE), local units of business entities, every CNAE group, by state, one file for
//                 each size band: 101226 (20-29), 96894 (30-49), 7827 (50-99), 7828 (100-249), 99734 (250-499)
//   mun/m<uf>.json SIDRA table 9582, companies by CNAE section and size band, by city, one file for each state
// The addresses of both queries are in src/finance/map/sources.json. nr04-risk.json, beside this file, is the risk
// grade of each CNAE class, read from the NR-4's Quadro I (gov.br).
//
// The rule (NR-5, Quadro I): grades 3 and 4 need a CIPA from 20 employees, grade 2 from 51, grade 1 from 81. The IBGE's
// bands do not stop at 51 or 81, so grade 2 counts from the 50-99 band and grade 1 from the 100-249 band: the count is
// a little short for grade 1 (81 to 99 stay out). A CNAE group whose classes have more than one grade takes the grade
// most of them have, the lower one in a tie. People at work are not all employees: the count is an estimate.
import fs from 'node:fs';
import path from 'node:path';
import { fileURLToPath } from 'node:url';

const [dataDir, outModule, outCities] = process.argv.slice(2);
const here = path.dirname(fileURLToPath(import.meta.url));
const risk = JSON.parse(fs.readFileSync(path.join(here, 'nr04-risk.json'), 'utf8'));
const bands = { 101226: 20, 96894: 30, 7827: 50, 7828: 100, 99734: 250 };
const ufOf = { 11: 'RO', 12: 'AC', 13: 'AM', 14: 'RR', 15: 'PA', 16: 'AP', 17: 'TO', 21: 'MA', 22: 'PI', 23: 'CE', 24: 'RN', 25: 'PB', 26: 'PE', 27: 'AL', 28: 'SE', 29: 'BA', 31: 'MG', 32: 'ES', 33: 'RJ', 35: 'SP', 41: 'PR', 42: 'SC', 43: 'RS', 50: 'MS', 51: 'MT', 52: 'GO', 53: 'DF' };

const gradesOf = {};
for (const [code, grade] of Object.entries(risk)) (gradesOf[code.slice(0, 3)] ??= []).push(grade);
const gradeOfGroup = Object.fromEntries(Object.entries(gradesOf).map(([group, grades]) => {
  const times = {};
  for (const grade of grades) times[grade] = (times[grade] ?? 0) + 1;
  return [group, Number(Object.entries(times).sort((a, b) => b[1] - a[1] || a[0] - b[0])[0][0])];
}));
/** From how many people a grade needs a CIPA, as the IBGE's bands let it be counted. */
const obliged = (grade, from) => (grade >= 3 ? from >= 20 : grade === 2 ? from >= 50 : from >= 100);

const states = {};
const divisions = {};   // uf -> division name -> obliged count
const sections = {};    // uf -> section letter -> band -> { all, obliged }
let section = '';
let division = '';
for (const [band, from] of Object.entries(bands)) {
  const rows = JSON.parse(fs.readFileSync(path.join(dataDir, `g${band}.json`), 'utf8')).slice(1);
  for (const row of rows) {
    const uf = ufOf[row.D1C];
    const [code, ...name] = row.D4N.split(' ');
    if (/^[A-U]$/.test(code)) { section = code; continue; }
    if (/^\d\d$/.test(code)) { division = name.join(' '); continue; }
    if (!/^\d\d\.\d$/.test(code)) continue;
    const count = /^\d+$/.test(row.V) ? Number(row.V) : 0;
    if (count === 0) continue;
    const grade = gradeOfGroup[code.replace('.', '')];
    if (!grade) throw new Error(`no risk grade for the CNAE group ${code}`);
    const state = (states[uf] ??= { small: 0, medium: 0, obligedSmall: 0, obligedMedium: 0 });
    const size = from >= 100 ? 'medium' : 'small';
    state[size] += count;
    const share = ((sections[uf] ??= {})[section] ??= {})[band] ??= { all: 0, obliged: 0 };
    share.all += count;
    if (!obliged(grade, from)) continue;
    state[size === 'small' ? 'obligedSmall' : 'obligedMedium'] += count;
    share.obliged += count;
    (divisions[uf] ??= {})[division] = ((divisions[uf] ??= {})[division] ?? 0) + count;
  }
}
const year = JSON.parse(fs.readFileSync(path.join(dataDir, 'g7827.json'), 'utf8'))[1].D3N;

// city by city the IBGE only says the section of the activity, so each section and band of a city takes the share of
// obliged establishments that the same section and band has in its state
const cities = [];
for (const [ufCode, uf] of Object.entries(ufOf)) {
  const file = path.join(dataDir, 'mun', `m${ufCode}.json`);
  const found = {};
  for (const row of JSON.parse(fs.readFileSync(file, 'utf8')).slice(1)) {
    const count = /^\d+$/.test(row.V) ? Number(row.V) : 0;
    if (count === 0) continue;
    const share = sections[uf]?.[row.D4N.split(' ')[0]]?.[row.D5C];
    if (!share || share.all === 0) continue;
    const city = (found[row.D1C] ??= { small: 0, medium: 0 });
    city[bands[row.D5C] >= 100 ? 'medium' : 'small'] += count * (share.obliged / share.all);
  }
  for (const [code, city] of Object.entries(found)) {
    const small = Math.round(city.small), medium = Math.round(city.medium);
    if (small + medium > 0) cities.push([Number(code), small, medium]);
  }
}
cities.sort((a, b) => a[0] - b[0]);
fs.writeFileSync(outCities, JSON.stringify(cities));

const short = name => name.replace(/^Fabricação de /, '').replace(/^Comércio /, 'Comércio ').replace(/; .*$/, '').replace(/, exceto .*$/, '');
const lines = Object.keys(states).sort().map(uf => {
  const state = states[uf];
  const top = Object.entries(divisions[uf] ?? {}).sort((a, b) => b[1] - a[1]).slice(0, 3)
    .map(([name, count]) => `{ name: ${JSON.stringify(short(name).replace(/^./, letter => letter.toUpperCase()))}, count: ${count} }`).join(', ');
  return `  ${uf}: { small: ${state.small}, medium: ${state.medium}, obliged: { small: ${state.obligedSmall}, medium: ${state.obligedMedium} }, top: [${top}] },`;
});
fs.writeFileSync(outModule, `// Made by scripts/market-required.mjs: do not edit by hand. The IBGE's count of business establishments by size, state by
// state (Cadastro Central de Empresas, SIDRA table 9529, "unidades locais", "entidades empresariais", year ${year}), and
// how many of them the NR-5 obliges to keep a CIPA, by the risk grade the NR-4 gives each activity. The addresses of
// the queries are in sources.json. The IBGE publishes a new year once a year: run the script again.

/** The year the numbers are of. */
export const marketYear = ${year};

/** One state's market. Small has 20 to 99 people at work, medium 100 to 499. */
export interface StateMarket {
  small: number; medium: number;
  /** The ones the NR-5 obliges to keep a CIPA: grades 3 and 4 from 20 people, grade 2 from 50, grade 1 from 100. */
  obliged: { small: number; medium: number };
  /** The three activities with the most obliged establishments. */
  top: { name: string; count: number }[];
}

export const market: Record<string, StateMarket> = {
${lines.join('\n')}
};
`);
const total = Object.values(states).reduce((sum, state) => ({ all: sum.all + state.small + state.medium, obliged: sum.obliged + state.obligedSmall + state.obligedMedium }), { all: 0, obliged: 0 });
console.log(`year ${year}: ${total.all} establishments, ${total.obliged} obliged; ${cities.length} cities`);

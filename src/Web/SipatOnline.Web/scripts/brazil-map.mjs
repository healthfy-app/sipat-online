// Draws Brazil once, here, so the app carries no map library: the states' outlines as SVG paths in a fixed frame, and
// the numbers of the same Mercator projection so the app can place a city from its latitude and longitude.
// Sources: IBGE (malhas v3, BR por UF, qualidade mínima) and kelvins/municipios-brasileiros (MIT).
import fs from 'node:fs';
import { geoMercator, geoPath } from 'd3-geo';
import { feature } from 'topojson-client';

const [, , data, outTs, outJson] = process.argv;
const topology = JSON.parse(fs.readFileSync(`${data}/uf.json`, 'utf8'));
const brazil = feature(topology, topology.objects.BRUF);
const names = { 11: ['RO', 'Rondônia'], 12: ['AC', 'Acre'], 13: ['AM', 'Amazonas'], 14: ['RR', 'Roraima'], 15: ['PA', 'Pará'], 16: ['AP', 'Amapá'], 17: ['TO', 'Tocantins'],
  21: ['MA', 'Maranhão'], 22: ['PI', 'Piauí'], 23: ['CE', 'Ceará'], 24: ['RN', 'Rio Grande do Norte'], 25: ['PB', 'Paraíba'], 26: ['PE', 'Pernambuco'], 27: ['AL', 'Alagoas'], 28: ['SE', 'Sergipe'], 29: ['BA', 'Bahia'],
  31: ['MG', 'Minas Gerais'], 32: ['ES', 'Espírito Santo'], 33: ['RJ', 'Rio de Janeiro'], 35: ['SP', 'São Paulo'], 41: ['PR', 'Paraná'], 42: ['SC', 'Santa Catarina'], 43: ['RS', 'Rio Grande do Sul'],
  50: ['MS', 'Mato Grosso do Sul'], 51: ['MT', 'Mato Grosso'], 52: ['GO', 'Goiás'], 53: ['DF', 'Distrito Federal'] };

const width = 1000;
const projection = geoMercator().fitWidth(width, brazil);
const path = geoPath(projection);
const [[, ], [, bottom]] = path.bounds(brazil);
const height = Math.ceil(bottom);
const round = value => Math.round(value * 10) / 10;
const states = brazil.features.map(item => {
  const code = Number(item.properties.codarea);
  const [[x0, y0], [x1, y1]] = path.bounds(item);
  const d = path(item).replace(/-?\d+\.\d+/g, number => String(round(Number(number))));
  return { code, uf: names[code][0], name: names[code][1], box: [x0, y0, x1, y1].map(round), d };
}).sort((a, b) => a.name.localeCompare(b.name, 'pt-BR'));
const [tx, ty] = projection.translate();
const k = projection.scale();
// d3's Mercator: x = tx + k·λ, y = ty − k·ln(tan(π/4 + φ/2)), with the centre and rotation left at zero
const check = projection([-47.06, -22.9]);
const mine = [tx + k * (-47.06 * Math.PI / 180), ty - k * Math.log(Math.tan(Math.PI / 4 + (-22.9 * Math.PI / 180) / 2))];
if (Math.abs(check[0] - mine[0]) > 0.01 || Math.abs(check[1] - mine[1]) > 0.01) throw new Error('the formula does not match d3');

fs.writeFileSync(outTs, `// Written by scripts/brazil-map.mjs out of the IBGE's outline of the states (malhas v3, qualidade mínima). Do not edit.

/** A state as the map draws it: its outline and the box around it, in the frame below. */
export interface MapState { code: number; uf: string; name: string; box: [number, number, number, number]; d: string }

/** The frame every outline is drawn in. */
export const frame = { width: ${width}, height: ${height} } as const;

/** The Mercator projection the outlines were drawn with: x = tx + k·λ and y = ty − k·ln(tan(π/4 + φ/2)), angles in radians. */
export const projection = { k: ${k.toFixed(4)}, tx: ${tx.toFixed(4)}, ty: ${ty.toFixed(4)} } as const;

export const states: MapState[] = ${JSON.stringify(states).replace(/"(code|uf|name|box|d)":/g, '$1:')};
`);

const rows = fs.readFileSync(`${data}/municipios.csv`, 'utf8').trim().split(/\r?\n/).slice(1).map(line => {
  const [code, name, latitude, longitude, , state] = line.split(',');
  return [Number(code), name, names[Number(state)][0], Number(Number(latitude).toFixed(3)), Number(Number(longitude).toFixed(3))];
}).sort((a, b) => a[1].localeCompare(b[1], 'pt-BR'));
if (rows.some(row => row.length !== 5 || !row[0] || Number.isNaN(row[3]) || Number.isNaN(row[4]))) throw new Error('a city came out wrong');
fs.writeFileSync(outJson, JSON.stringify(rows));
console.log(states.length, 'states', height, 'high;', rows.length, 'cities');

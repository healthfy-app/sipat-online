import type { Choice, HairColor } from './choice';

/** The colours of a hair. Who dyes it keeps the eyebrows and the beard as they grow. */

export const hairColors: HairColor[] = [
  { id: 'preto', label: 'Preto', group: 'natural', color: '#231c1e' },
  { id: 'azulado', label: 'Preto azulado', group: 'natural', color: '#1e2233' },
  { id: 'cafe', label: 'Café', group: 'natural', color: '#38231c' },
  { id: 'castanho', label: 'Castanho', group: 'natural', color: '#5a3522' },
  { id: 'avela', label: 'Avelã', group: 'natural', color: '#7d4d2e' },
  { id: 'mel', label: 'Mel', group: 'natural', color: '#a87238' },
  { id: 'dourado', label: 'Dourado', group: 'natural', color: '#c2954e', brow: '#9b773e' },
  { id: 'loiro', label: 'Loiro', group: 'natural', color: '#dfb663', brow: '#b2924f' },
  { id: 'platinado', label: 'Platinado', group: 'natural', color: '#eedfba', brow: '#beb295' },
  { id: 'ruivo', label: 'Ruivo', group: 'natural', color: '#b04a20' },
  { id: 'cobre', label: 'Cobre', group: 'natural', color: '#c96c30' },
  { id: 'acaju', label: 'Acaju', group: 'natural', color: '#6d2922' },
  { id: 'chumbo', label: 'Chumbo', group: 'grisalho', color: '#77757a' },
  { id: 'grisalho', label: 'Grisalho', group: 'grisalho', color: '#a5a1a0', brow: '#848180' },
  { id: 'prateado', label: 'Prateado', group: 'grisalho', color: '#cbc7c4', brow: '#a29f9d' },
  { id: 'branco', label: 'Branco', group: 'grisalho', color: '#efebe4', brow: '#bfbcb6' },
  { id: 'rosa', label: 'Rosa', group: 'fantasia', color: '#e27c9f', brow: '#3a2520', beard: '#3a2520' },
  { id: 'vinho', label: 'Vinho', group: 'fantasia', color: '#7d2744', brow: '#3a2520', beard: '#3a2520' },
  { id: 'roxo', label: 'Roxo', group: 'fantasia', color: '#7b51a3', brow: '#3a2520', beard: '#3a2520' },
  { id: 'azul', label: 'Azul', group: 'fantasia', color: '#3a78bd', brow: '#3a2520', beard: '#3a2520' },
  { id: 'turquesa', label: 'Turquesa', group: 'fantasia', color: '#2f9c9c', brow: '#3a2520', beard: '#3a2520' },
  { id: 'verde', label: 'Verde', group: 'fantasia', color: '#479a62', brow: '#3a2520', beard: '#3a2520' },
];

/** where the second colour goes; what each one is, vertex by vertex, is in the hair itself */
export const streaks: Choice[] = [
  { id: 'nenhum', label: 'Nenhuma' },
  { id: 'pontas', label: 'Pontas' },
  { id: 'mechas', label: 'Mechas' },
  { id: 'raiz', label: 'Raiz' },
  { id: 'frente', label: 'Frente' },
];

export const irises: Choice[] = [
  { id: 'escura', label: 'Quase preta', color: '#35211a' },
  { id: 'cafe', label: 'Café', color: '#553220' },
  { id: 'castanha', label: 'Castanha', color: '#8a5228' },
  { id: 'mel', label: 'Mel', color: '#b57a30' },
  { id: 'ambar', label: 'Âmbar', color: '#d09a32' },
  { id: 'verde', label: 'Verde', color: '#4a9a6a' },
  { id: 'oliva', label: 'Oliva', color: '#7f9a4a' },
  { id: 'azul', label: 'Azul', color: '#4f86b8' },
  { id: 'azul-clara', label: 'Azul-clara', color: '#83bade' },
  { id: 'cinza', label: 'Cinza', color: '#8f9da8' },
];

export const lipsticks: Choice[] = [
  { id: 'nenhum', label: 'Sem batom' },
  { id: 'nude', label: 'Nude', color: '#b8705c' },
  { id: 'rosa', label: 'Rosa', color: '#d9607e' },
  { id: 'coral', label: 'Coral', color: '#e0694f' },
  { id: 'vermelho', label: 'Vermelho', color: '#c2303a' },
  { id: 'vinho', label: 'Vinho', color: '#7d2338' },
  { id: 'ameixa', label: 'Ameixa', color: '#6d3a6b' },
];

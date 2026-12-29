import type { Choice } from './choice';

/** The colours of what is worn. `empresa` is the one of the person's company, known only when the character is shown. */

const company: Choice = { id: 'empresa', label: 'Cor da empresa' };

export const vests: Choice[] = [
  company,
  { id: 'verde', label: 'Verde', color: '#1f8f6b' },
  { id: 'azul', label: 'Azul', color: '#35589a' },
  { id: 'ameixa', label: 'Ameixa', color: '#7a3f68' },
  { id: 'azul-claro', label: 'Azul-claro', color: '#3f7fc4' },
  { id: 'vermelho', label: 'Vermelho', color: '#a8322f' },
  { id: 'roxo', label: 'Roxo', color: '#5d4a8a' },
  { id: 'marinho', label: 'Marinho', color: '#2f4a7a' },
  { id: 'musgo', label: 'Musgo', color: '#4a6a3a' },
  { id: 'laranja', label: 'Laranja', color: '#d9822b' },
  { id: 'grafite', label: 'Grafite', color: '#2f3b52' },
  { id: 'petroleo', label: 'Petróleo', color: '#2f9088' },
  { id: 'caramelo', label: 'Caramelo', color: '#8a5a3a' },
  { id: 'creme', label: 'Creme', color: '#e9dcc3' },
  { id: 'mostarda', label: 'Mostarda', color: '#d9a441' },
  { id: 'rosa', label: 'Rosa', color: '#d98aa2' },
  { id: 'preto', label: 'Preto', color: '#2b2f38' },
  { id: 'branco', label: 'Branco', color: '#f4efe6' },
  { id: 'cinza', label: 'Cinza', color: '#9aa0a8' },
  { id: 'vinho', label: 'Vinho', color: '#6b2737' },
  { id: 'coral', label: 'Coral', color: '#e07a5f' },
  { id: 'menta', label: 'Menta', color: '#8fc7ae' },
  { id: 'lilas', label: 'Lilás', color: '#a893c9' },
];

export const ties: Choice[] = [
  company,
  { id: 'amarela', label: 'Amarela', color: '#f5b32c' },
  { id: 'vermelha', label: 'Vermelha', color: '#d8343a' },
  { id: 'limao', label: 'Limão', color: '#86c04a' },
  { id: 'creme', label: 'Creme', color: '#f0d9a8' },
  { id: 'petroleo', label: 'Petróleo', color: '#2f9088' },
  { id: 'laranja', label: 'Laranja', color: '#e8702e' },
  { id: 'verde', label: 'Verde', color: '#1f8f6b' },
  { id: 'azul', label: 'Azul', color: '#3f7fc4' },
  { id: 'rosa', label: 'Rosa', color: '#e27c9f' },
  { id: 'branca', label: 'Branca', color: '#fbf5ea' },
  { id: 'preta', label: 'Preta', color: '#2b2f38' },
];

export const trousers: Choice[] = [
  { id: 'jeans', label: 'Jeans', color: '#33405c' },
  { id: 'chumbo', label: 'Chumbo', color: '#3a3f4a' },
  { id: 'cafe', label: 'Café', color: '#4a3a35' },
  { id: 'terra', label: 'Terra', color: '#5a4a3a' },
  { id: 'preta', label: 'Preta', color: '#2f3540' },
  { id: 'caqui', label: 'Cáqui', color: '#6b5a48' },
  { id: 'vinho', label: 'Vinho', color: '#5c2a36' },
  { id: 'musgo', label: 'Musgo', color: '#46573c' },
  { id: 'cinza', label: 'Cinza', color: '#878d96' },
  { id: 'creme', label: 'Creme', color: '#cbbb9d' },
  { id: 'telha', label: 'Telha', color: '#8f4a36' },
];

/** The colours of safety are known by sight. The light of the characters makes a paint paler: each of these is the one that comes out in its colour (paintFor of light.ts). */
export const hats: Choice[] = [
  { id: 'nenhum', label: 'Nenhum' },
  { id: 'amarelo', label: 'Amarelo', color: '#c99a00' },
  { id: 'branco', label: 'Branco', color: '#fffff8' },
  { id: 'azul', label: 'Azul', color: '#26396b' },
  { id: 'vermelho', label: 'Vermelho', color: '#832325' },
  { id: 'verde', label: 'Verde', color: '#15573d' },
  { id: 'laranja', label: 'Laranja', color: '#ab4509' },
];

export const frames: Choice[] = [
  { id: 'vinho', label: 'Vinho', color: '#8f2f3c' },
  { id: 'preta', label: 'Preta', color: '#23202a' },
  { id: 'azul', label: 'Azul', color: '#3f7fc4' },
  { id: 'tartaruga', label: 'Tartaruga', color: '#7a4a26' },
  { id: 'verde', label: 'Verde', color: '#1f8f6b' },
  { id: 'transparente', label: 'Clara', color: '#d9cfc4' },
];

export const metals: Choice[] = [
  { id: 'dourado', label: 'Dourado', color: '#e0b04a' },
  { id: 'prateado', label: 'Prateado', color: '#cfd3d8' },
];

export const ornamentColors: Choice[] = [
  { id: 'vermelho', label: 'Vermelho', color: '#d8343a' },
  { id: 'amarelo', label: 'Amarelo', color: '#f5b32c' },
  { id: 'limao', label: 'Limão', color: '#86c04a' },
  { id: 'verde', label: 'Verde', color: '#1f8f6b' },
  { id: 'azul', label: 'Azul', color: '#3f7fc4' },
  { id: 'rosa', label: 'Rosa', color: '#e27c9f' },
  { id: 'creme', label: 'Creme', color: '#f0d9a8' },
  { id: 'preto', label: 'Preto', color: '#2b2530' },
];

export const cloths: Choice[] = [
  { id: 'petroleo', label: 'Petróleo', color: '#2f9088' },
  { id: 'telha', label: 'Telha', color: '#b5483a' },
  { id: 'azul', label: 'Azul', color: '#35589a' },
  { id: 'mostarda', label: 'Mostarda', color: '#d9a441' },
  { id: 'ameixa', label: 'Ameixa', color: '#7a3f68' },
  { id: 'areia', label: 'Areia', color: '#e7dccb' },
  { id: 'preto', label: 'Preto', color: '#2b2f38' },
  { id: 'rosa', label: 'Rosa', color: '#d98aa2' },
];

export const prints: Choice[] = [
  { id: 'creme', label: 'Creme', color: '#f0d9a8' },
  { id: 'laranja', label: 'Laranja', color: '#e8702e' },
  { id: 'branca', label: 'Branca', color: '#ffffff' },
  { id: 'noite', label: 'Noite', color: '#1f3a4a' },
];

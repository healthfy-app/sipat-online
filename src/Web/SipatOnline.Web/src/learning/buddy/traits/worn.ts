import type { Worn } from './choice';

/** What is worn on the head. The place of a choice in its list is what is kept of it (look.ts): a new one goes at the end. */

export const glasses: Worn[] = [
  { id: 'nenhum', label: 'Nenhum' },
  { id: 'redondo', label: 'Óculos redondos', fits: 'temples', uses: ['frame'] },
  { id: 'quadrado', label: 'Óculos quadrados', fits: 'temples', uses: ['frame'] },
  { id: 'gatinho', label: 'Óculos gatinho', fits: 'temples', uses: ['frame'] },
  { id: 'fino', label: 'Óculos finos', fits: 'temples' },
  { id: 'leitura', label: 'Óculos de leitura', fits: 'temples', uses: ['frame'] },
  { id: 'aviador', label: 'Óculos aviador', fits: 'temples' },
  { id: 'escuros', label: 'Óculos escuros', fits: 'temples' },
  { id: 'protecao', label: 'Óculos de proteção', fits: 'temples', uses: ['frame'] },
  { id: 'tapa-olho', label: 'Tapa-olho', fits: 'hair' },
];

export const earrings: Worn[] = [
  { id: 'nenhum', label: 'Nenhum' },
  { id: 'argolas', label: 'Argolas', fits: 'side', uses: ['metal'] },
  { id: 'pontinhos', label: 'Brincos pequenos', fits: 'side', uses: ['metal'] },
  { id: 'gotas', label: 'Brincos compridos', fits: 'side', uses: ['metal', 'ornamentColor'] },
  { id: 'alargador', label: 'Alargadores', fits: 'side' },
];

export const piercings: Worn[] = [
  { id: 'nenhum', label: 'Nenhum' },
  { id: 'argola-nariz', label: 'Argola no nariz', fits: 'nose', uses: ['metal'] },
  { id: 'septo', label: 'Piercing no septo', fits: 'nose', uses: ['metal'] },
  { id: 'pontinho-nariz', label: 'Pontinho no nariz', fits: 'nose', uses: ['metal'] },
];

export const bands: Worn[] = [
  { id: 'nenhum', label: 'Nenhum' },
  { id: 'tiara', label: 'Tiara', fits: 'hair', uses: ['ornamentColor'], grip: 0 },
  { id: 'faixa', label: 'Faixa', fits: 'hair', uses: ['ornamentColor'], grip: 1 },
  { id: 'quipa', label: 'Quipá', fits: 'hair', uses: ['ornamentColor'] },
  { id: 'headset', label: 'Headset', fits: 'hair', uses: ['ornamentColor'], grip: 2, hidesEars: true },
  { id: 'abafador', label: 'Abafador de ruído', fits: 'hair', grip: 3, hidesEars: true },
];

export const ornaments: Worn[] = [
  { id: 'nenhum', label: 'Nenhum' },
  { id: 'laco', label: 'Laço', fits: 'hair', uses: ['ornamentColor'] },
  { id: 'flor', label: 'Flor', fits: 'hair', uses: ['ornamentColor'] },
  { id: 'presilhas', label: 'Presilhas', fits: 'hair', uses: ['metal', 'ornamentColor'] },
];

export const hearing: Worn[] = [
  { id: 'nenhum', label: 'Nenhum' },
  { id: 'aparelho', label: 'Aparelho auditivo', fits: 'itself' },
  { id: 'implante', label: 'Implante coclear', fits: 'hair' },
];

export const pencils: Worn[] = [
  { id: 'nenhum', label: 'Nenhum' },
  { id: 'lapis', label: 'Lápis na orelha', fits: 'itself' },
];

export const plasters: Worn[] = [
  { id: 'nenhum', label: 'Nenhum' },
  { id: 'curativo', label: 'Curativo', fits: 'itself' },
];

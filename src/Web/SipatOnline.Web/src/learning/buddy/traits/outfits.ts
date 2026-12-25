import type { Outfit } from './choice';

/** The clothes. The place of each in the list is what is kept of it (look.ts): a new one goes at the end. */

export const outfits: Outfit[] = [
  { id: 'escritorio', label: 'Escritório', uses: ['trousers'] },
  { id: 'fabrica', label: 'Fábrica', uses: ['trousers'] },
  { id: 'treino', label: 'Treino', uses: ['vest', 'tie', 'trousers'], names: { vest: 'Camiseta', tie: 'Listras', trousers: 'Bermuda' } },
  { id: 'moletom', label: 'Moletom', uses: ['vest', 'tie', 'trousers'], names: { vest: 'Moletom', tie: 'Cordão e forro', trousers: 'Calça' } },
  { id: 'pijama', label: 'Pijama', uses: ['vest', 'tie'], names: { vest: 'Pijama', tie: 'Punhos e pantufas' } },
  { id: 'macacao', label: 'Macacão', uses: ['vest', 'tie', 'trousers'], names: { vest: 'Camiseta', tie: 'Tênis', trousers: 'Macacão' } },
  { id: 'vestido', label: 'Vestido', uses: ['vest', 'tie', 'trousers'], names: { vest: 'Vestido', tie: 'Laço e barra', trousers: 'Legging' } },
  { id: 'jaleco', label: 'Jaleco', uses: ['tie', 'trousers'], names: { tie: 'Gravata', trousers: 'Calça' } },
  { id: 'blazer', label: 'Blazer', uses: ['vest', 'tie', 'trousers'], names: { vest: 'Blazer', tie: 'Gravata e lenço', trousers: 'Calça' } },
  { id: 'capivara', label: 'Capivara', uses: [] },
];

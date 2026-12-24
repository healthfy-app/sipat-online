import { limits } from '@/lib/limits';

export type Slot = 'cover' | 'emblem' | 'footer';
/** What the person chose for one picture and has not saved yet. */
export interface Draft { base64: string | null; type: string; remove: boolean; name: string }

export const untouched: Draft = { base64: null, type: 'image/png', remove: false, name: '' };
/** The biggest file a person may pick; the page then redraws it to what the certificate takes. */
export const MAX_PICKED_BYTES = 15 * 1024 * 1024;
export interface SlotDefinition { slot: Slot; title: string; description: string; pick: string; hint: string; maxBytes: number; maxSide: number; limit: string; frame: string }
export const slots: SlotDefinition[] = [
  {
    slot: 'cover', title: 'Imagem de capa', pick: 'Escolher capa',
    description: 'Faixa no topo do certificado, no lugar das logos. Ocupa toda a largura; o que passar da altura é cortado.',
    hint: 'PNG, JPEG ou WebP · recomendado 1600 × 220 px · ajustamos o tamanho para você', maxBytes: limits.certificateCoverBytes, maxSide: 2400, limit: '1 MB', frame: 'aspect-[774/106] sm:col-span-2',
  },
  {
    slot: 'emblem', title: 'Emblema do certificado', pick: 'Escolher emblema',
    description: 'Selo redondo no centro, sobre a borda da capa. Sem capa, fica no topo, entre as logos.',
    hint: 'PNG, JPEG ou WebP · quadrado, recomendado 360 × 360 px · ajustamos o tamanho para você', maxBytes: limits.certificatePictureBytes, maxSide: 720, limit: '256 KB', frame: 'aspect-square',
  },
  {
    slot: 'footer', title: 'Imagem de rodapé', pick: 'Escolher imagem',
    description: 'Fica no centro do rodapé: a logo da empresa, um selo ou uma assinatura.',
    hint: 'PNG, JPEG ou WebP · recomendado 400 × 84 px, fundo transparente · ajustamos o tamanho para você', maxBytes: limits.certificatePictureBytes, maxSide: 1200, limit: '256 KB', frame: 'aspect-[200/42]',
  },
];

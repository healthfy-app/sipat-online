import type { Field } from '@/learning/buddy/traits/fields';

/** The marks of the face are chosen like a field, only that there may be several. */
export type Chosen = Field | 'marks';

/** What there is to choose, by subject. Opening one turns the character to the side where that is seen best. */
export interface Subject {
  id: 'skin' | 'hair' | 'face' | 'beard' | 'glasses' | 'clothes';
  label: string;
  /** what is asked first, and what only who touches "Mais opções" sees */
  fields: Chosen[];
  more: Chosen[];
  /** the side of the character that is shown, in degrees */
  turn: number;
  /** the whole character is seen, and not only the face */
  whole?: boolean;
}

export const subjects: Subject[] = [
  { id: 'skin', label: 'Pele', fields: ['skin'], more: [], turn: -14 },
  { id: 'hair', label: 'Cabelo', fields: ['hair', 'hairColor', 'cloth'], more: ['print', 'band', 'ornament', 'ornamentColor', 'streak', 'secondColor'], turn: -24 },
  { id: 'face', label: 'Rosto', fields: ['eyes', 'mouth'], more: ['lips', 'iris', 'nose', 'brows', 'shape', 'ears', 'marks'], turn: -8 },
  { id: 'beard', label: 'Barba', fields: ['beard'], more: [], turn: -20 },
  { id: 'glasses', label: 'Óculos', fields: ['glasses', 'frame', 'earring'], more: ['metal', 'piercing', 'hearing', 'pencil', 'plaster'], turn: -24 },
  { id: 'clothes', label: 'Roupa', fields: ['outfit', 'hat'], more: ['trousers', 'vest', 'tie'], turn: -16, whole: true },
];

/** Of the longest lists, what is seen at first: the most usual. The rest comes with "Ver mais". */
export const usual: Partial<Record<Chosen, string[]>> = {
  hair: [
    'careca', 'raspado', 'social', 'topete', 'pixie', 'entradas', 'cacheado-curto', 'degrade',
    'black', 'cortininha', 'chanel', 'cachos', 'abacaxi', 'coque-alto', 'coque-baixo', 'nago-coque',
    'liso', 'liso-franja', 'ondulado', 'cacheado', 'rabo-alto', 'tranca-lateral', 'box-braids', 'nago-solto',
    'lenco', 'bandana', 'turbante', 'turbante-sikh', 'hijab', 'hijab-solto',
  ],
  hairColor: [
    'preto', 'azulado', 'cafe', 'castanho', 'avela', 'mel', 'dourado', 'loiro', 'platinado', 'ruivo', 'cobre', 'acaju',
    'chumbo', 'grisalho', 'prateado', 'branco',
  ],
  eyes: ['redondo', 'cilios', 'amendoado', 'puxado', 'delineado'],
  mouth: ['leve', 'largo', 'serena', 'cheia', 'fina'],
  beard: ['sem', 'por-fazer', 'cheia', 'cavanhaque', 'bigode'],
  glasses: ['nenhum', 'redondo', 'quadrado', 'gatinho', 'leitura'],
};

export const fieldLabels: Record<Chosen, string> = {
  skin: 'Cor da pele', marks: 'Marcas do rosto', shape: 'Formato do rosto', ears: 'Orelhas', eyes: 'Olhos', iris: 'Cor dos olhos', brows: 'Sobrancelhas', nose: 'Nariz',
  mouth: 'Boca', lips: 'Batom', hair: 'Cabelo', hairColor: 'Cor do cabelo', streak: 'Mechas', secondColor: 'Cor das mechas', cloth: 'Cor do lenço', print: 'Estampa',
  beard: 'Barba ou bigode', glasses: 'Óculos', frame: 'Cor dos óculos', band: 'Tiara ou fone', ornament: 'Enfeite de cabelo', earring: 'Brincos', piercing: 'Piercing', hearing: 'Aparelho auditivo',
  pencil: 'Lápis na orelha', plaster: 'Curativo', ornamentColor: 'Cor do enfeite', metal: 'Dourado ou prateado', outfit: 'Roupa', vest: 'Colete', tie: 'Gravata', trousers: 'Calça', hat: 'Capacete',
};

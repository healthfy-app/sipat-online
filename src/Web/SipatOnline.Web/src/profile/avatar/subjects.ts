import type { Field } from '@/learning/buddy/traits/fields';

/** The marks of the face are chosen like a field, only that there may be several. */
export type Chosen = Field | 'marks';

/** What there is to choose, by subject. Opening one turns the character to the side where that is seen best. */
export interface Subject {
  id: string;
  label: string;
  fields: Chosen[];
  /** the side of the character that is shown, in degrees */
  turn: number;
  /** the whole character is seen, and not only the face */
  whole?: boolean;
}

export const subjects: Subject[] = [
  { id: 'skin', label: 'Pele', fields: ['skin', 'marks'], turn: -14 },
  { id: 'hair', label: 'Cabelo', fields: ['hair', 'hairColor', 'streak', 'secondColor', 'cloth', 'print'], turn: -24 },
  { id: 'face', label: 'Rosto', fields: ['shape', 'ears'], turn: -14 },
  { id: 'eyes', label: 'Olhos', fields: ['eyes', 'iris', 'brows'], turn: -6 },
  { id: 'nose', label: 'Nariz', fields: ['nose'], turn: -28 },
  { id: 'mouth', label: 'Boca', fields: ['mouth', 'lips'], turn: -8 },
  { id: 'beard', label: 'Barba', fields: ['beard'], turn: -20 },
  { id: 'glasses', label: 'Óculos', fields: ['glasses', 'frame'], turn: -20 },
  { id: 'worn', label: 'Acessórios', fields: ['band', 'ornament', 'earring', 'piercing', 'hearing', 'pencil', 'plaster', 'ornamentColor', 'metal'], turn: -32 },
  { id: 'clothes', label: 'Roupa', fields: ['outfit', 'vest', 'tie', 'trousers', 'hat'], turn: -16, whole: true },
];

export const fieldLabels: Record<Chosen, string> = {
  skin: 'Tom de pele', marks: 'Marcas', shape: 'Formato do rosto', ears: 'Orelhas', eyes: 'Olhos', iris: 'Cor dos olhos', brows: 'Sobrancelhas', nose: 'Nariz',
  mouth: 'Boca', lips: 'Batom', hair: 'Cabelo', hairColor: 'Cor do cabelo', streak: 'Segunda cor', secondColor: 'Qual cor', cloth: 'Cor do pano', print: 'Estampa',
  beard: 'Barba', glasses: 'Óculos', frame: 'Armação', band: 'Na cabeça', ornament: 'No cabelo', earring: 'Brincos', piercing: 'Piercing', hearing: 'Aparelho auditivo',
  pencil: 'Na orelha', plaster: 'Curativo', ornamentColor: 'Cor do enfeite', metal: 'Metal', outfit: 'Roupa', vest: 'Colete', tie: 'Gravata', trousers: 'Calça', hat: 'Capacete',
};

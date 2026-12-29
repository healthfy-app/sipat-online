/** Something a person picks for the character: its id is the end of the name of its file in the library. */
export interface Choice {
  id: string;
  label: string;
  /** for what is picked by its colour */
  color?: string;
}

/** The colours that only show with something else on: the one of the frame, with glasses; the one of the tie, with a tie. */
export type ColorField = 'frame' | 'metal' | 'ornamentColor' | 'cloth' | 'print' | 'vest' | 'tie' | 'trousers';

export interface FaceShape extends Choice {
  /** how much further out the ears are on it, in metres */
  sideways?: number;
}

export interface Eyes extends Choice {
  /** how low the lid already is, from 0 to 1 */
  lid?: number;
}

export interface SkinTone extends Choice {
  color: string;
  blush: string;
  lip: string;
  freckle: string;
  pale: string;
  birthmark: string;
  scar: string;
  hearing: string;
}

export interface HairColor extends Choice {
  color: string;
  group: 'natural' | 'grisalho' | 'fantasia';
  /** when they are not the colour of the hair */
  brow?: string;
  beard?: string;
}

export type Side = -1 | 1;

export interface Hair extends Choice {
  group: 'curto' | 'medio' | 'longo' | 'pano';
  /** the ears it leaves in sight, when they are not both */
  ears?: Side[];
  /** a cloth: it covers what goes on the head */
  covers?: boolean;
  /** it leaves the top of the head in sight */
  bare?: boolean;
  uses?: ColorField[];
}

export interface Worn extends Choice {
  /** what its form depends on: the hair, the nose, each ear in sight, or nothing (it is the same on anybody) */
  fits?: 'hair' | 'nose' | 'side' | 'temples' | 'itself';
  uses?: ColorField[];
  /** which of the four ways of pressing the hair down is this one's */
  grip?: 0 | 1 | 2 | 3;
  hidesEars?: boolean;
}

export interface Outfit extends Choice {
  /** the colours the person picks; the ones left out are the company's */
  uses: ColorField[];
  /** what each colour is called on these clothes, when it is not what its name says */
  names?: Partial<Record<ColorField, string>>;
}

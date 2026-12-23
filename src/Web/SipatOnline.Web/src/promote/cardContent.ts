/** Whose card it is, and where it leads. */
export interface PromotedCompany {
  name: string;
  /** The logo the company's portal shows; null when it shows none (the plans without their own identity get none). */
  logo: string | null;
  color: string | null;
  /** The company's own address, where its people sign in. */
  address: string;
}

/**
 * The card is a page of A4, drawn in pixels: the same picture goes on the phone, in the e-mail and on the wall. It has
 * the look of the signup's poster: the badge on its strap, the company's colour and logo, the code in yellow.
 */
export const CARD_WIDTH = 1080;
export const CARD_HEIGHT = 1527;

export const cardTitle = 'Seus treinamentos estão aqui';
export const cardSteps = ['Aponte a câmera do celular', 'Entre com o seu login e senha', 'Assista e conclua os treinamentos'] as const;
export const footer = 'Uso exclusivo de quem trabalha na empresa · SIPAT Online';

/** The address as people type it. */
export const shownAddress = (address: string): string => address.replace(/^https?:\/\//, '').replace(/\/$/, '');

/** A name for the file, from the company's: letters and numbers only. */
export const cardFileName = (company: string): string =>
  `divulgacao-${company.normalize('NFD').replace(/[̀-ͯ]/g, '').replace(/[^\w]+/g, '-').replace(/^-|-$/g, '').toLowerCase() || 'empresa'}.png`;

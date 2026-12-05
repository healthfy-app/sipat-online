import { createContext, type CSSProperties } from 'react';

export const BrandThemeContext = createContext<CSSProperties>({});

export function isBrandColor(value: string): boolean {
  return /^#[0-9a-f]{6}$/i.test(value);
}

export function colorContrast(first: string, second: string): number {
  const luminance = (color: string) => {
    const values = [1, 3, 5].map(index => parseInt(color.slice(index, index + 2), 16) / 255)
      .map(value => value <= 0.04045 ? value / 12.92 : ((value + 0.055) / 1.055) ** 2.4);
    return values[0] * 0.2126 + values[1] * 0.7152 + values[2] * 0.0722;
  };
  const left = luminance(first);
  const right = luminance(second);
  return (Math.max(left, right) + 0.05) / (Math.min(left, right) + 0.05);
}

/** Cor padrão do backend para empresas que não escolheram uma; no front vira o verde da marca SIPAT. */
const backendDefaultPrimary = /^#1f2937$/i;
export const sipatPrimary = '#14694B';

/** The primary colour the portal really shows: a company that never chose one gets the SIPAT green. */
export function shownPrimary(chosenPrimary: string): string {
  return backendDefaultPrimary.test(chosenPrimary) ? sipatPrimary : chosenPrimary;
}

export function tenantTheme(chosenPrimary: string, secondary: string): CSSProperties {
  const primary = shownPrimary(chosenPrimary);
  let accent = primary;
  while (colorContrast(accent, '#FFFFFF') < 4.5) {
    accent = `#${[1, 3, 5].map(index => Math.floor(parseInt(accent.slice(index, index + 2), 16) * 0.85)
      .toString(16).padStart(2, '0')).join('')}`;
  }
  return {
    '--brand-primary': primary,
    '--brand-secondary': secondary,
    '--green': accent,
    '--green-soft': `color-mix(in srgb, ${primary} 8%, white)`,
    '--green-tint': `color-mix(in srgb, ${primary} 10%, white)`,
    '--green-line': `color-mix(in srgb, ${primary} 22%, white)`,
    // the participant's stages (banners, the ranking) are painted in the company's colour everywhere
    ...stageColors(chosenPrimary),
  } as CSSProperties;
}

/** The company's colour as the stage uses it: the SIPAT green for a company that chose none. */
export function stagePrimary(chosenPrimary: string | null | undefined): string {
  return shownPrimary(chosenPrimary && isBrandColor(chosenPrimary) ? chosenPrimary : '#1f2937');
}

/** The company's colour, dark enough to read on white: for text, bars and marks on the white of the lists. */
export function stageStrong(chosenPrimary: string | null | undefined): string {
  let strong = stagePrimary(chosenPrimary);
  while (colorContrast(strong, '#FFFFFF') < 4.5) {
    strong = `#${[1, 3, 5].map(index => Math.floor(parseInt(strong.slice(index, index + 2), 16) * 0.85).toString(16).padStart(2, '0')).join('')}`;
  }
  return strong;
}

/** The platform the 3D character stands on, in the company's colour: its base, and a light rim. */
export function stagePlatform(chosenPrimary: string | null | undefined): { base: string; rim: string } {
  const primary = stagePrimary(chosenPrimary);
  const rim = `#${[1, 3, 5].map(index => Math.round(parseInt(primary.slice(index, index + 2), 16) * 0.55 + 255 * 0.45).toString(16).padStart(2, '0')).join('')}`;
  return { base: stageStrong(chosenPrimary), rim };
}

/**
 * What a company puts on the character of each of its people: its colours on the uniform, and its logo on the hard hat
 * of the factory and on the badge of the office. It is not part of the character a person chose: it comes from the
 * company whenever a character is drawn, so a new logo or a new colour is on every character at once.
 */
export interface BuddyBrand {
  /** the uniform (CSS hex) */
  primary: string;
  /** what stands out against it: the tie (CSS hex) */
  accent: string;
  /** the address of the company's logo; null for a company with none, which wears the mark of SIPAT Online */
  logo: string | null;
}

/** The company whose characters are on the screen; where there is none, they are the characters of SIPAT Online. */
export const BuddyBrandContext = createContext<BuddyBrand | null>(null);

export function buddyBrand(chosenPrimary: string | null | undefined, secondary: string | null | undefined, logo: string | null | undefined): BuddyBrand {
  const primary = stagePrimary(chosenPrimary);
  // the second colour goes on the tie, over a white shirt: one that would not show there (white is what a company that
  // chose none has), or that is the first one again, gives way to a deeper shade of the first
  const shows = !!secondary && isBrandColor(secondary) && colorContrast(secondary, '#FFFFFF') >= 1.5 && secondary.toLowerCase() !== primary.toLowerCase();
  const deeper = `#${[1, 3, 5].map(index => Math.round(parseInt(primary.slice(index, index + 2), 16) * 0.62).toString(16).padStart(2, '0')).join('')}`;
  return { primary, accent: shows ? secondary : deeper, logo: logo || null };
}

/**
 * The colours of the stage, all made from the company's own colour: a deep shade of it for the background, a light one
 * for what stands out on it, and a dark one for text on white. Whatever the colour, the white text stays readable.
 * The gold of the medals is not the company's: first place is gold everywhere.
 */
export function stageColors(chosenPrimary: string | null | undefined): CSSProperties {
  const primary = stagePrimary(chosenPrimary);
  const strong = stageStrong(chosenPrimary);
  return {
    '--rank-deep': `color-mix(in oklab, ${primary} 30%, #050807)`,
    '--rank-mid': `color-mix(in oklab, ${primary} 46%, #070b0a)`,
    '--rank-glow': `color-mix(in oklab, ${primary} 72%, #0b100f)`,
    '--rank-tint': `color-mix(in oklab, ${primary} 34%, white)`,
    '--rank-ink': `color-mix(in oklab, ${primary} 38%, #04070a)`,
    '--rank-strong': strong,
    '--rank-soft': `color-mix(in oklab, ${primary} 9%, white)`,
  } as CSSProperties;
}

/** What a character wears where no company is on the screen: the green and the mark of SIPAT Online. */
export const sipatBrand = buddyBrand(null, null, null);

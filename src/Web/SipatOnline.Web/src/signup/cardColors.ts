import type { CSSProperties } from 'react';
import { colorContrast, isBrandColor, shownPrimary, sipatPrimary } from '@/branding';

const parts = (color: string) => [1, 3, 5].map(index => parseInt(color.slice(index, index + 2), 16));
/** `share` of the colour, the rest of the other. */
function mixed(color: string, other: string, share: number): string {
  const second = parts(other);
  return `#${parts(color).map((value, index) => Math.round(value * share + second[index] * (1 - share)).toString(16).padStart(2, '0')).join('')}`;
}

/** The company's colours on the signup's cards: the badge, the form, the poster. The page behind them is always SIPAT's green. */
export interface CardColors {
  /** The company's own colour, darkened only as far as white written over it needs. */
  solid: string;
  light: string; deep: string;
  /** Barely there, under what is chosen. */
  soft: string;
  /** Text over the soft one. */
  ink: string;
}

export function cardColors(chosen: string | null | undefined): CardColors {
  let solid = chosen && isBrandColor(chosen) ? shownPrimary(chosen) : sipatPrimary;
  while (colorContrast(solid, '#ffffff') < 4.6) solid = mixed(solid, '#000000', 0.9);
  return { solid: solid.toLowerCase(), light: mixed(solid, '#ffffff', 0.86), deep: mixed(solid, '#000000', 0.78), soft: mixed(solid, '#ffffff', 0.09), ink: mixed(solid, '#000000', 0.62) };
}

/** The same, as variables for whatever is inside. */
export function cardTheme(chosen: string | null | undefined): CSSProperties {
  const { solid, light, deep, soft, ink } = cardColors(chosen);
  return { '--company': solid, '--company-light': light, '--company-deep': deep, '--company-soft': soft, '--company-ink': ink } as CSSProperties;
}

/** The band of the company's colour, with the light coming from the corner. */
export const cardBand = 'bg-[linear-gradient(160deg,var(--company-light),var(--company)_48%,var(--company-deep))]';

import type { PlanName } from '../plans';

/** The site's light colours (site.css) and the green of the logo: a PDF does not read the page's CSS, and it is printed on white. */
export const quoteColors = {
  ink: '#0e2a22', soft: '#3f524a', muted: '#52635b', brand: '#14694b', leaf: '#00a650', line: '#d5dbd8', faint: '#e7ecea', mint: '#edf7f0', white: '#ffffff',
} as const;

/** The metal of each plan (site.css), flat: the middle of its gradient, and its darker end for the edge. */
export const metalColors: Record<PlanName, { fill: string; edge: string }> = {
  Bronze: { fill: '#e0a672', edge: '#c38450' },
  Prata: { fill: '#d6dde3', edge: '#aab6c0' },
  Ouro: { fill: '#ffd166', edge: '#eab02a' },
  Diamante: { fill: '#a6e1fb', edge: '#4fb9ea' },
};

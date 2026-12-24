/**
 * Colours of palette.css for what is drawn away from the page and cannot read its CSS: a canvas, a printed document, a
 * file. On a screen a colour is asked for by its class (bg-forest) or by its variable (var(--color-forest)).
 */
export const colors = {
  white: '#ffffff',
  black: '#000000',
  forest: '#12332c',
  forestDeep: '#0b241f',
  mint: '#7fe0a6',
  signal: '#ffd166',
  ink: '#0e2a22',
  inkMuted: '#52635b',
  moss102: '#cfe3d8',
  moss630: '#30453d',
  moss815: '#0b1512',
  copper552: '#784800',
} as const;

/** The same colour, letting through what is behind it: `percent` of it is left. */
export const faded = (color: string, percent: number): string => `${color}${Math.round(percent * 2.55).toString(16).padStart(2, '0')}`;

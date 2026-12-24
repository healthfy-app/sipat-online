import type { CSSProperties } from 'react';
import { colors, faded } from '@/ui/colors';
import { steelShade } from './cardColors';

/*
 * What the signup is made of: the checker plate of a factory floor on the green, the woven fabric and the steel of a
 * badge's strap, and the fine lines an identity card is printed with. All of it is drawn here, a few hundred bytes each:
 * nothing to download, and it stays sharp on any screen and on paper.
 */
const image = (markup: string) => `url("data:image/svg+xml,${encodeURIComponent(markup)}")`;
const svg = (width: number, height: number, inside: string) =>
  `<svg xmlns="http://www.w3.org/2000/svg" width="${width}" height="${height}" viewBox="0 0 ${width} ${height}">${inside}</svg>`;

/** Checker plate: raised lozenges, each one across the next, with the light on their upper edge. */
const lozenge = (x: number, y: number, turn: number) =>
  `<g transform="translate(${x} ${y}) rotate(${turn})"><path d="M-8 0Q0 -3.6 8 0Q0 3.6 -8 0Z" fill="white" fill-opacity=".5"/><path d="M-8 0Q0 -3.6 8 0" fill="none" stroke="white" stroke-width=".9"/><path d="M-8 0Q0 3.6 8 0" fill="none" stroke="black" stroke-opacity=".8" stroke-width=".9"/></g>`;
const plateTile = svg(40, 40, [lozenge(10, 10, -45), lozenge(30, 10, 45), lozenge(10, 30, 45), lozenge(30, 30, -45)].join(''));
/** Barely there, and gone before the text: the light falls on it from above. */
export const plate: CSSProperties = {
  backgroundImage: image(plateTile), backgroundSize: '40px 40px',
  maskImage: 'linear-gradient(to bottom, black 0%, rgb(0 0 0 / 55%) 38%, transparent 92%)', WebkitMaskImage: 'linear-gradient(to bottom, black 0%, rgb(0 0 0 / 55%) 38%, transparent 92%)',
};

/** A braid of fine waves, as on a banknote or an identity card: each line a little flatter than the one before. */
function braid(color: string, lines: number, height: number, rows: number, width = 0.6): string {
  const middle = height / 2;
  const row = (top: number, shift: number) => Array.from({ length: lines }, (_, index) => {
    const swing = Math.cos((Math.PI * index) / (lines - 1)) * height * 0.95;
    return `<path d="M${-60 + shift} ${top + middle}q15 ${(-swing).toFixed(1)} 30 0t30 0t30 0t30 0t30 0"/>`;
  }).join('');
  const tall = height * rows;
  // the rows above and below are drawn too, so the tiles meet without a seam
  const all = Array.from({ length: rows + 2 }, (_, index) => row((index - 1) * height, index % 2 === 0 ? 0 : 15)).join('');
  return svg(60, tall, `<g fill="none" stroke="${color}" stroke-width="${width}">${all}</g>`);
}
export const guillocheOnColor: CSSProperties = { backgroundImage: image(braid('white', 11, 26, 2, 0.55)), backgroundSize: '60px 52px' };
/** On the white of the badge the lines are of the company's colour: the drawing is the stencil, and the colour comes through it. */
const lines = image(braid('black', 9, 30, 2, 0.5));
export const guillocheOnWhite: CSSProperties = { backgroundColor: 'var(--company)', maskImage: lines, maskSize: '60px 60px', WebkitMaskImage: lines, WebkitMaskSize: '60px 60px' };
/** The same lines for the printed poster, which is a page of its own. */
export const guillocheForPrint = (): string => image(braid('white', 11, 26, 2, 0.55)).replace(/"/g, "'");
export const plateForPrint = (): string => image(plateTile).replace(/"/g, "'");

/** Woven ribbon: the twill of the threads, a seam along each edge, and the roundness of the fabric in the light. */
const thread = (percent: number) => faded(colors.copper552, percent);
export const ribbon: CSSProperties = {
  background: [
    'linear-gradient(90deg, rgb(0 0 0 / 22%) 0 1px, transparent 1px calc(100% - 1px), rgb(0 0 0 / 28%) calc(100% - 1px))',
    `repeating-linear-gradient(0deg, ${thread(42)} 0 2px, transparent 2px 5px) 3px 0 / 1px 100% no-repeat`,
    `repeating-linear-gradient(0deg, ${thread(42)} 0 2px, transparent 2px 5px) calc(100% - 3px) 0 / 1px 100% no-repeat`,
    `repeating-linear-gradient(45deg, ${thread(13)} 0 1px, transparent 1px 3px)`,
    'repeating-linear-gradient(-45deg, rgb(255 255 255 / 20%) 0 1px, transparent 1px 3px)',
    `linear-gradient(90deg, ${faded(colors.white, 32)}, transparent 40%, ${thread(20)}) var(--color-signal)`,
  ].join(', '),
};

/** Brushed steel, for the clasp. */
export const steel: CSSProperties = {
  backgroundImage: [
    'repeating-linear-gradient(90deg, rgb(255 255 255 / 10%) 0 1px, transparent 1px 2px)',
    steelShade,
  ].join(', '),
};

/** Light on the laminate: a soft shine from the corner, over everything printed on the card. */
export const laminate: CSSProperties = {
  backgroundImage: 'linear-gradient(128deg, rgb(255 255 255 / 12%) 0%, rgb(255 255 255 / 5%) 20%, transparent 38%, transparent 74%, rgb(255 255 255 / 7%) 100%)',
};

/** The seal's edge: a circle with teeth, as one is stamped on a document. */
export const sealPath = (() => {
  const teeth = 16;
  const points = Array.from({ length: teeth * 2 }, (_, index) => {
    const angle = (Math.PI * index) / teeth;
    const radius = index % 2 === 0 ? 24 : 21;
    return [24 + radius * Math.sin(angle), 24 - radius * Math.cos(angle)];
  });
  return `${points.map(([x, y], index) => `${index === 0 ? 'M' : 'L'}${x.toFixed(1)} ${y.toFixed(1)}`).join('')}Z`;
})();

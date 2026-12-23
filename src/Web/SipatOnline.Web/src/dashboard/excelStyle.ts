// Colors and cell styles of the Excel report.
import type { Borders, Fill, Font } from 'exceljs';

export const INK = '1F2A24';
export const MUTED = '6B7A72';
export const HAIRLINE = 'E1E6E3';
export const ZEBRA = 'F6F8F7';
export const PAPER = 'FFFFFF';
export const FALLBACK_BRAND = '14694B';
export const FONT = 'Calibri';

export function font(options: { size?: number; bold?: boolean; italic?: boolean; color?: string }): Partial<Font> {
  return {
    name: FONT,
    size: options.size ?? 11,
    bold: options.bold,
    italic: options.italic,
    color: { argb: `FF${options.color ?? INK}` },
  };
}

export function solid(color: string): Fill {
  return { type: 'pattern', pattern: 'solid', fgColor: { argb: `FF${color}` }, bgColor: { argb: `FF${color}` } };
}

export function thin(color: string, style: 'thin' | 'double'): Borders['top'] {
  return { style, color: { argb: `FF${color}` } };
}

export function hairlineBottom(): Partial<Borders> {
  return { bottom: thin(HAIRLINE, 'thin') };
}

export function hex(color: string): string {
  return color.replace('#', '').toUpperCase();
}

/** Mistura `color` com `other` (peso de `other` entre 0 e 1). */
export function mix(color: string, other: string, weight: number): string {
  const a = parse(color);
  const b = parse(other);
  return a.map((channel, index) => Math.round(channel * (1 - weight) + b[index] * weight)
    .toString(16).padStart(2, '0')).join('').toUpperCase();
}

function parse(color: string): number[] {
  const value = hex(color);
  return [0, 2, 4].map((start) => Number.parseInt(value.slice(start, start + 2), 16));
}

/** Cor da marca só se texto branco tiver contraste ≥ 4.5:1 sobre ela. */
export function readableBrand(color: string | undefined): string {
  const value = color?.trim().replace('#', '');
  if (!value || !/^[0-9a-f]{6}$/i.test(value)) return FALLBACK_BRAND;
  const [r, g, b] = parse(value).map((channel) => {
    const c = channel / 255;
    return c <= 0.03928 ? c / 12.92 : ((c + 0.055) / 1.055) ** 2.4;
  });
  const luminance = 0.2126 * r + 0.7152 * g + 0.0722 * b;
  return 1.05 / (luminance + 0.05) >= 4.5 ? value.toUpperCase() : FALLBACK_BRAND;
}

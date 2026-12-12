import type { jsPDF } from 'jspdf';
import { encode } from 'uqr';
import { metal, type PlanName } from '../plans';

/**
 * What the quote's PDF is drawn with: the page, its colors and type, and the few marks it repeats. jsPDF writes with the
 * standard Helvetica, which has every letter of Portuguese but no symbols, so checks, numbers in circles and the QR code
 * are drawn as shapes, sharp at any zoom and on paper.
 */

/** The site's light colors (site.css) and the green of the logo: a PDF does not read the page's CSS, and it is printed on white. */
export const color = {
  ink: '#0e2a22', soft: '#3f524a', muted: '#52635b', brand: '#14694b', leaf: '#00a650', line: '#d5dbd8', faint: '#e7ecea', mint: '#edf7f0', white: '#ffffff',
};

/** The plan's metal (plans.ts), flat: the middle of its gradient, and its darker end for the edge. */
export function metalOf(plan: PlanName) {
  const hex = (stop: string) => new RegExp(`${stop}-\\[(#[0-9a-f]{6})\\]`, 'i').exec(metal[plan])?.[1];
  return { fill: hex('via') ?? color.mint, edge: hex('to') ?? color.brand };
}

/** A4, in millimetres, and the column the text keeps to. */
export const page = { width: 210, height: 297, margin: 20 };
export const left = page.margin;
export const right = page.width - page.margin;
export const width = right - left;
/** Where the footer's room begins: nothing else is drawn below it. */
export const bottom = page.height - 21;
export const lineHeightFactor = 1.35;

export type Style = { size: number; bold?: boolean; italic?: boolean; color?: string };

/** The height of a line of text of a size in points, in millimetres. */
export const lineOf = (size: number) => (size * lineHeightFactor * 25.4) / 72;

export function setStyle(doc: jsPDF, style: Style) {
  doc.setFont('helvetica', style.bold ? 'bold' : style.italic ? 'italic' : 'normal');
  doc.setFontSize(style.size);
  doc.setTextColor(style.color ?? color.ink);
}

export function write(doc: jsPDF, text: string, x: number, y: number, style: Style, align: 'left' | 'right' | 'center' = 'left') {
  setStyle(doc, style);
  doc.text(text, x, y, { align });
}

/** Writes a text wrapped to a width and gives the baseline of the line after it. */
export function paragraph(doc: jsPDF, text: string, x: number, y: number, maxWidth: number, style: Style): number {
  setStyle(doc, style);
  const lines: string[] = doc.splitTextToSize(text, maxWidth);
  doc.text(lines, x, y);
  return y + lines.length * lineOf(style.size);
}

/** The small capitals over each part and each column. */
export const label = (doc: jsPDF, text: string, x: number, y: number, align: 'left' | 'right' | 'center' = 'left') =>
  write(doc, text.toUpperCase(), x, y, { size: 7, bold: true, color: color.brand }, align);

/** A name and its value flush with the right margin, as "Válido até 10/01/2027": the name light, the value in its style. */
export function pairRight(doc: jsPDF, name: string, value: string, y: number, style: Style) {
  write(doc, value, right, y, style, 'right');
  write(doc, `${name} `, right - doc.getTextWidth(value), y, { size: style.size, color: color.muted }, 'right');
}

export function rule(doc: jsPDF, y: number, from = left, to = right, weight = 0.3) {
  doc.setDrawColor(color.line);
  doc.setLineWidth(weight);
  doc.line(from, y, to, y);
}

/** Where the next part starts: here, or at the top of a new page when it does not fit above the footer. */
export function room(doc: jsPDF, y: number, needed: number): number {
  if (y + needed <= bottom) return y;
  doc.addPage();
  return 20;
}

/** A check in the logo's green, its foot on the baseline of the text beside it. */
export function check(doc: jsPDF, x: number, y: number) {
  doc.setDrawColor(color.leaf);
  doc.setLineWidth(0.5);
  doc.setLineCap('round');
  doc.setLineJoin('round');
  doc.lines([[0.9, 0.9], [1.7, -2.2]], x, y - 1.25, [1, 1], 'S', false);
  doc.setLineCap('butt');
  doc.setLineJoin('miter');
}

/** A short grey line centred on x, where a plan lacks what the row says. */
export function dash(doc: jsPDF, x: number, y: number) {
  doc.setDrawColor(color.line);
  doc.setLineWidth(0.45);
  doc.line(x - 1.2, y, x + 1.2, y);
}

/** A filled circle with a thin edge: the plan's metal beside its name. */
export function disc(doc: jsPDF, x: number, y: number, radius: number, fill: string, edge: string) {
  doc.setFillColor(fill);
  doc.setDrawColor(edge);
  doc.setLineWidth(0.25);
  doc.circle(x, y, radius, 'FD');
}

/** A step's number in a green circle centred on x, y. */
export function badge(doc: jsPDF, number: number, x: number, y: number) {
  doc.setFillColor(color.brand);
  doc.circle(x, y, 2.2, 'F');
  write(doc, String(number), x, y + 0.9, { size: 7, bold: true, color: color.white }, 'center');
}

/**
 * The QR code of a text, a square of a size with its corner at x, y, in the ink of the page. Each row's dark modules are
 * one rectangle, a hair taller than the row so no light seam shows between rows; the quiet zone is the caller's.
 */
export function qrCode(doc: jsPDF, text: string, x: number, y: number, size: number) {
  const { data } = encode(text, { ecc: 'M', border: 0 });
  const cell = size / data.length;
  doc.setFillColor(color.ink);
  data.forEach((row, index) => {
    let start = -1;
    for (let column = 0; column <= row.length; column++) {
      const dark = column < row.length && row[column];
      if (dark && start < 0) start = column;
      if (!dark && start >= 0) {
        doc.rect(x + start * cell, y + index * cell, (column - start) * cell, cell + 0.02, 'F');
        start = -1;
      }
    }
  });
}

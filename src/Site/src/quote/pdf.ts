import type { jsPDF } from 'jspdf';
import { contactEmail, whatsappNumber } from '../lib/contact';
import { plans } from '../plans';
import { buyAddress, clientLines, conditions, dateText, included, issuer, money, peopleText, type Quote } from './quote';

/** The site's light colors (site.css): a PDF does not read the page's CSS, and it is printed on white. */
const color = { ink: '#0e2a22', soft: '#3f524a', muted: '#52635b', brand: '#14694b', line: '#d5dbd8', mint: '#edf7f0' };

/** A4, in millimetres. */
const page = { width: 210, height: 297, margin: 18 };
const left = page.margin;
const right = page.width - page.margin;
const width = right - left;
const lineHeightFactor = 1.35;

type Style = { size: number; bold?: boolean; color?: string };

/** Loads jsPDF ahead of the click. */
export const preload = () => import('jspdf');

/**
 * The quote as an A4 PDF: who issues it and to whom, the plan and its price, what it includes, the terms and how to buy.
 * jsPDF draws it in the browser with its standard Helvetica, which has every letter of Portuguese, and loads only now,
 * so the page does not carry it.
 */
export async function quotePdf(quote: Quote): Promise<Blob> {
  const [{ jsPDF }, logo] = await Promise.all([import('jspdf'), logoPng()]);
  // compressed, the file is a few dozen kilobytes instead of a few hundred, most of them the logo's pixels
  const doc = new jsPDF({ unit: 'mm', format: 'a4', compress: true });
  doc.setLineHeightFactor(lineHeightFactor);
  doc.setProperties({ title: `Orçamento SIPAT Online ${quote.number}`, subject: `Plano ${quote.plan}, ${peopleText(quote.top)}`, author: 'SIPAT Online', creator: window.location.host });
  let y = letterhead(doc, quote, logo);
  y = parties(doc, quote, y);
  y = item(doc, quote, y);
  y = features(doc, quote, y);
  y = terms(doc, quote, y);
  howToBuy(doc, quote, y);
  footer(doc, quote);
  return doc.output('blob');
}

/**
 * The site's mark, the gear of favicon.svg that the header shows (components/Logo.tsx), as a PNG: jsPDF does not draw
 * SVG, so the browser paints it on a canvas first. A file that is not an image (the server answers a missing one with
 * the page) fails to decode here, and the quote goes on with the name alone.
 */
async function logoPng(): Promise<string | null> {
  try {
    const image = new Image();
    image.src = '/favicon.svg';
    await image.decode();
    const canvas = document.createElement('canvas');
    canvas.width = canvas.height = 256;
    const context = canvas.getContext('2d');
    if (!context) return null;
    context.drawImage(image, 0, 0, canvas.width, canvas.height);
    return canvas.toDataURL('image/png');
  } catch {
    return null;
  }
}

function setStyle(doc: jsPDF, style: Style) {
  doc.setFont('helvetica', style.bold ? 'bold' : 'normal');
  doc.setFontSize(style.size);
  doc.setTextColor(style.color ?? color.ink);
}

function write(doc: jsPDF, text: string, x: number, y: number, style: Style, align: 'left' | 'right' = 'left') {
  setStyle(doc, style);
  doc.text(text, x, y, { align });
}

/** Writes a text wrapped to a width and gives the baseline of the line after it. */
function paragraph(doc: jsPDF, text: string, x: number, y: number, maxWidth: number, style: Style): number {
  setStyle(doc, style);
  const lines: string[] = doc.splitTextToSize(text, maxWidth);
  doc.text(lines, x, y);
  return y + (lines.length * style.size * lineHeightFactor * 25.4) / 72;
}

/** The small capitals over each part. */
const label = (doc: jsPDF, text: string, x: number, y: number, align: 'left' | 'right' = 'left') =>
  write(doc, text.toUpperCase(), x, y, { size: 7.5, bold: true, color: color.brand }, align);

function rule(doc: jsPDF, y: number) {
  doc.setDrawColor(color.line);
  doc.setLineWidth(0.3);
  doc.line(left, y, right, y);
}

/** Where the next part starts: here, or at the top of a new page when it does not fit above the footer. */
function room(doc: jsPDF, y: number, needed: number): number {
  if (y + needed <= page.height - 19) return y;
  doc.addPage();
  return 20;
}

function letterhead(doc: jsPDF, quote: Quote, logo: string | null): number {
  const top = 15;
  let x = left;
  if (logo) {
    try {
      doc.addImage(logo, 'PNG', left, top, 17, 17, 'logo', 'FAST');
      x = left + 21;
    } catch {
      // an image jsPDF cannot read leaves the name alone, never the quote undone
    }
  }
  write(doc, 'SIPAT Online', x, top + 8, { size: 17, bold: true });
  write(doc, 'Plataforma on-line para a SIPAT da sua empresa', x, top + 13.5, { size: 8.5, color: color.muted });
  label(doc, 'Orçamento', right, top + 3, 'right');
  write(doc, `Nº ${quote.number}`, right, top + 8.5, { size: 10.5, bold: true }, 'right');
  write(doc, `Emitido em ${dateText(quote.issued)}`, right, top + 13.5, { size: 8.5, color: color.muted }, 'right');
  write(doc, `Válido até ${dateText(quote.validUntil)}`, right, top + 17.5, { size: 8.5, color: color.muted }, 'right');
  rule(doc, top + 23);
  return top + 30;
}

/** Who issues the quote and, when the buyer wrote it, to whom: two columns under the letterhead. */
function parties(doc: jsPDF, quote: Quote, y: number): number {
  const column = (heading: string, [first, ...rest]: string[], x: number) => {
    label(doc, heading, x, y);
    let next = paragraph(doc, first, x, y + 6, width / 2 - 6, { size: 11, bold: true });
    for (const line of rest) next = paragraph(doc, line, x, next, width / 2 - 6, { size: 9, color: color.soft });
    return next;
  };
  const from = column('Emitido por', ['SIPAT Online', ...issuer()], left);
  const client = clientLines(quote.client);
  const to = client.length ? column('Para', client, left + width / 2 + 6) : y;
  return Math.max(from, to) + 7;
}

/** The plan, its line in the table and the total. */
function item(doc: jsPDF, quote: Quote, y: number): number {
  const pitch = plans.find(plan => plan.name === quote.plan)?.pitch ?? '';
  write(doc, `Plano ${quote.plan}`, left, y + 4, { size: 20, bold: true });
  y = paragraph(doc, `${pitch} Uma SIPAT para ${peopleText(quote.top)}, com 30 dias de acesso à plataforma.`.trim(), left, y + 11, width, { size: 10, color: color.soft }) + 2;
  const people = right - 46;
  doc.setFillColor(color.mint);
  doc.roundedRect(left, y, width, 9, 2, 2, 'F');
  label(doc, 'Descrição', left + 4, y + 5.9);
  label(doc, 'Pessoas', people, y + 5.9, 'right');
  label(doc, 'Valor', right - 4, y + 5.9, 'right');
  y += 9;
  write(doc, `SIPAT Online, plano ${quote.plan}`, left + 4, y + 7, { size: 10.5, bold: true });
  write(doc, 'Uma SIPAT, com 30 dias de acesso à plataforma', left + 4, y + 12, { size: 8.5, color: color.muted });
  write(doc, `até ${quote.top.toLocaleString('pt-BR')}`, people, y + 7, { size: 10 }, 'right');
  write(doc, money(quote.value), right - 4, y + 7, { size: 10.5, bold: true }, 'right');
  y += 15;
  rule(doc, y);
  write(doc, 'Total', people, y + 9, { size: 11, bold: true }, 'right');
  write(doc, money(quote.value), right - 4, y + 9.5, { size: 17, bold: true, color: color.brand }, 'right');
  return y + 18;
}

/** Everything the plan includes, in two columns. */
function features(doc: jsPDF, quote: Quote, y: number): number {
  const items = included(quote.plan);
  const half = Math.ceil(items.length / 2);
  const columnWidth = (width - 10) / 2;
  y = room(doc, y, 12 + half * 5.6);
  write(doc, 'O que está incluído', left, y, { size: 11.5, bold: true });
  let bottom = y;
  [items.slice(0, half), items.slice(half)].forEach((column, index) => {
    const x = left + index * (columnWidth + 10);
    let line = y + 7;
    for (const text of column) {
      doc.setFillColor(color.brand);
      doc.circle(x + 1, line - 1.1, 0.75, 'F');
      line = paragraph(doc, text, x + 4, line, columnWidth - 4, { size: 9 }) + 1;
    }
    bottom = Math.max(bottom, line);
  });
  return bottom + 4;
}

function terms(doc: jsPDF, quote: Quote, y: number): number {
  y = room(doc, y, 40);
  write(doc, 'Condições', left, y, { size: 11.5, bold: true });
  y += 7;
  for (const [name, text] of conditions(quote)) {
    write(doc, name, left, y, { size: 9, bold: true });
    y = paragraph(doc, text, left + 25, y, width - 25, { size: 9, color: color.soft }) + 1.5;
  }
  return y + 3;
}

/** The way to buy: the checkout with the plan and the bracket of the quote, a link in the PDF, and the contacts. */
function howToBuy(doc: jsPDF, quote: Quote, y: number) {
  y = room(doc, y, 26);
  const address = buyAddress(quote);
  doc.setFillColor(color.mint);
  doc.roundedRect(left, y, width, 25, 3, 3, 'F');
  write(doc, 'Como contratar', left + 5, y + 7, { size: 10.5, bold: true });
  write(doc, 'Pelo site, com este plano e esta faixa já escolhidos:', left + 5, y + 12, { size: 9, color: color.soft });
  setStyle(doc, { size: 9, bold: true, color: color.brand });
  doc.textWithLink(address.text, left + 5, y + 16.5, { url: address.url });
  write(doc, `Ou fale com a gente: WhatsApp ${whatsappNumber} · ${contactEmail}`, left + 5, y + 21, { size: 9, color: color.soft });
}

function footer(doc: jsPDF, quote: Quote) {
  const time = quote.issued.toLocaleTimeString('pt-BR', { hour: '2-digit', minute: '2-digit' });
  const pages = doc.getNumberOfPages();
  for (let index = 1; index <= pages; index++) {
    doc.setPage(index);
    rule(doc, page.height - 15);
    write(doc, `Orçamento nº ${quote.number}, gerado em ${window.location.host} em ${dateText(quote.issued)}, às ${time}. Valores em reais.`, left, page.height - 10, { size: 7.5, color: color.muted });
    if (pages > 1) write(doc, `${index}/${pages}`, right, page.height - 10, { size: 7.5, color: color.muted }, 'right');
  }
}

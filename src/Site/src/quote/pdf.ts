import type { jsPDF } from 'jspdf';
import { company } from '../lib/company';
import { contactEmail, whatsappNumber } from '../lib/contact';
import { plans } from '../plans';
import { comparison } from './compare';
import { badge, bottom, check, disc, label, left, lineHeightFactor, lineOf, page, pairRight, paragraph, qrCode, right, room, rule, setStyle, width, write } from './draw';
import logoUrl from './logo-sipat-online.png';
import { buyAddress, clientLines, conditions, dateText, included, issuer, money, peopleText, type Quote } from './quote';
import { metalColors, quoteColors as color } from './quoteColors';
import { inWords } from './words';

/** Loads jsPDF ahead of the click. */
export const preload = () => import('jspdf');

/**
 * The quote as an A4 PDF, made to be printed and passed around a committee: the letterhead with the number and the
 * dates, to whom, the plan in a table with the total also in words, what it includes, the terms and how to buy, with a
 * QR code for the paper; then a page with the four plans side by side. jsPDF draws it in the browser and loads only now,
 * so the page does not carry it. The one that goes by e-mail is drawn by the server (QuotePdf.cs): a change here goes there.
 */
export async function quotePdf(quote: Quote): Promise<Blob> {
  const [{ jsPDF }, logo] = await Promise.all([import('jspdf'), logoPng()]);
  // compressed, the file is a few dozen kilobytes instead of a few hundred, most of them the logo's pixels
  const doc = new jsPDF({ unit: 'mm', format: 'a4', compress: true });
  doc.setLineHeightFactor(lineHeightFactor);
  doc.setProperties({ title: `Orçamento SIPAT Online ${quote.number}`, subject: `Plano ${quote.plan}, ${peopleText(quote.top)}`, author: 'SIPAT Online', creator: window.location.host });
  let y = letterhead(doc, quote, logo);
  y = recipient(doc, quote, y);
  y = item(doc, quote, y);
  const heading = { page: 0, y: 0 };
  y = features(doc, quote, y, heading);
  y = terms(doc, quote, y);
  howToBuy(doc, quote, y);
  pointTo(doc, heading, comparison(doc, quote, logo));
  footer(doc, quote);
  return doc.output('blob');
}

/**
 * The round logo of SIPAT Online without its background, in a file beside this one, so the build fails if it goes: the
 * one the quote used in public/ left with another change, and the server answered it with the page. The browser decodes
 * it first, and an image that does not load leaves the letterhead with the name alone.
 */
async function logoPng(): Promise<string | null> {
  try {
    const image = new Image();
    image.src = logoUrl;
    await image.decode();
    const canvas = document.createElement('canvas');
    canvas.width = image.naturalWidth;
    canvas.height = image.naturalHeight;
    const context = canvas.getContext('2d');
    if (!context) return null;
    context.drawImage(image, 0, 0);
    return canvas.toDataURL('image/png');
  } catch {
    return null;
  }
}

/** The logo and who issues the quote on the left; on the right what the document is, its number and its dates. */
function letterhead(doc: jsPDF, quote: Quote, logo: string | null): number {
  const top = 16;
  const size = 22;
  let x = left;
  if (logo) {
    try {
      doc.addImage(logo, 'PNG', left, top, size, size, 'logo', 'SLOW');
      x = left + size + 5;
    } catch {
      // an image jsPDF cannot read leaves the name alone, never the quote undone
    }
  }
  write(doc, 'SIPAT Online', x, top + 6.5, { size: 15, bold: true });
  write(doc, 'Plataforma on-line para a SIPAT da sua empresa', x, top + 11.5, { size: 8.5, color: color.soft });
  let line = top + 16;
  for (const text of issuer()) line = paragraph(doc, text, { x, y: line, width: 80 }, { size: 8, color: color.muted });
  write(doc, 'Orçamento', right, top + 7.5, { size: 22, bold: true, align: 'right' });
  write(doc, `Nº ${quote.number}`, right, top + 13.5, { size: 9, bold: true, color: color.soft, align: 'right' });
  pairRight(doc, 'Emitido em', dateText(quote.issued), top + 18.5, { size: 8.5, bold: true });
  pairRight(doc, 'Válido até', dateText(quote.validUntil), top + 22.5, { size: 8.5, bold: true, color: color.brand });
  const end = Math.max(top + 29, line + 1.5);
  rule(doc, end);
  return end + 8;
}

/** To whom, when the buyer wrote it: the company in bold, then its CNPJ, who it is for and the e-mail on one line. */
function recipient(doc: jsPDF, quote: Quote, y: number): number {
  const [first, ...rest] = clientLines(quote.client);
  if (!first) return y;
  label(doc, 'Para', left, y);
  let next = paragraph(doc, first, { x: left, y: y + 5.5, width }, { size: 10.5, bold: true });
  if (rest.length) next = paragraph(doc, rest.join(' · '), { x: left, y: next - 0.6, width }, { size: 8.5, color: color.soft });
  return next + 5;
}

/** The plan in a table, as a purchasing department reads an item, and the total in a box, with its value in words. */
function item(doc: jsPDF, quote: Quote, y: number): number {
  const people = right - 44;
  const price = right - 4;
  doc.setFillColor(color.mint);
  doc.roundedRect(left, y, width, 7.5, 1.5, 1.5, 'F');
  label(doc, 'Descrição', left + 4, y + 4.9);
  label(doc, 'Pessoas', people, y + 4.9, 'right');
  label(doc, 'Valor', price, y + 4.9, 'right');
  const base = y + 14.5;
  disc(doc, left + 5.6, base - 1.4, 1.6, metalColors[quote.plan]);
  write(doc, `Plano ${quote.plan}`, left + 9.5, base, { size: 11, bold: true });
  write(doc, `até ${quote.top.toLocaleString('pt-BR')}`, people, base, { size: 10, align: 'right' });
  write(doc, money(quote.value), price, base, { size: 10.5, bold: true, align: 'right' });
  const pitch = plans.find(plan => plan.name === quote.plan)?.pitch ?? '';
  const text = `SIPAT Online para ${peopleText(quote.top)}, com 30 dias de acesso à plataforma. ${pitch}`.trim();
  y = paragraph(doc, text, { x: left + 9.5, y: base + 4.8, width: people - 28 - (left + 9.5) }, { size: 8.5, color: color.soft }) + 0.5;
  rule(doc, y);
  const box = { x: right - 82, y: y + 4, width: 82, height: 18 };
  doc.setFillColor(color.mint);
  doc.roundedRect(box.x, box.y, box.width, box.height, 2, 2, 'F');
  write(doc, 'Total', box.x + 5, box.y + 8.6, { size: 9.5, bold: true, color: color.soft });
  write(doc, money(quote.value), price, box.y + 8.6, { size: 17, bold: true, color: color.brand, align: 'right' });
  const words = inWords(quote.value);
  if (words) write(doc, words, price, box.y + 13.9, { size: 7.5, italic: true, color: color.muted, align: 'right' });
  return box.y + box.height + 9;
}

/** Everything the plan includes, checked, in two columns; where its heading went is kept in heading. */
function features(doc: jsPDF, quote: Quote, y: number, heading: { page: number; y: number }): number {
  const items = included(quote.plan);
  const half = Math.ceil(items.length / 2);
  const gap = 8;
  const columnWidth = (width - gap) / 2;
  y = room(doc, y, 10 + half * 5.6);
  write(doc, `O que o plano ${quote.plan} inclui`, left, y, { size: 11, bold: true });
  Object.assign(heading, { page: doc.getCurrentPageInfo().pageNumber, y });
  let end = y;
  [items.slice(0, half), items.slice(half)].forEach((column, index) => {
    const x = left + index * (columnWidth + gap);
    let line = y + 7;
    for (const text of column) {
      check(doc, x + 0.3, line);
      line = paragraph(doc, text, { x: x + 5, y: line, width: columnWidth - 5 }, { size: 9 }) + 1.3;
    }
    end = Math.max(end, line);
  });
  return end + 4;
}

/**
 * Beside the heading of what the plan includes, flush right, a link to the page of the four plans: written once that
 * page exists, so its number is the real one.
 */
function pointTo(doc: jsPDF, heading: { page: number; y: number }, pageNumber: number) {
  doc.setPage(heading.page);
  const text = `Compare com os outros planos na página ${pageNumber}`;
  setStyle(doc, { size: 8.5, bold: true, color: color.brand });
  doc.textWithLink(text, right - doc.getTextWidth(text), heading.y, { pageNumber });
}

/** The terms, one to a row, between hairlines. */
function terms(doc: jsPDF, quote: Quote, y: number): number {
  y = room(doc, y, 28);
  write(doc, 'Condições', left, y, { size: 11, bold: true });
  let top = y + 2;
  conditions(quote).forEach(([name, text], index) => {
    if (index > 0) rule(doc, top, left, right, 0.2);
    const base = top + 4.8;
    write(doc, name, left, base, { size: 8.5, bold: true });
    top = paragraph(doc, text, { x: left + 24, y: base, width: width - 24 }, { size: 8.5, color: color.soft }) - lineOf(8.5) + 2.6;
  });
  return top + 6;
}

/**
 * How to buy, above the footer: three steps, the checkout's address with this plan and this bracket chosen (a link in
 * the PDF) with its QR code for the paper, and the contacts.
 */
function howToBuy(doc: jsPDF, quote: Quote, y: number) {
  const height = 35;
  y = Math.max(room(doc, y, height), bottom - height);
  const address = buyAddress(quote);
  doc.setFillColor(color.mint);
  doc.roundedRect(left, y, width, height, 3, 3, 'F');
  const code = 24;
  const tile = code + 5;
  const tileX = right - 5 - tile;
  const tileY = y + (height - tile) / 2;
  doc.setFillColor(color.white);
  doc.roundedRect(tileX, tileY, tile, tile, 1.5, 1.5, 'F');
  qrCode(doc, address.url, tileX + 2.5, tileY + 2.5, code);
  const x = left + 6;
  write(doc, 'Como contratar', x, y + 8.5, { size: 11, bold: true });
  const steps = ['Aponte a câmera para o código ou abra o link', 'O plano e a faixa já vêm escolhidos', quote.boleto ? 'Pague com Pix, cartão ou boleto' : 'Pague com Pix ou cartão'];
  const step = (tileX - 6 - x) / steps.length;
  steps.forEach((text, index) => {
    badge(doc, index + 1, x + index * step + 2.2, y + 14.8);
    paragraph(doc, text, { x: x + index * step + 6.5, y: y + 15.7, width: step - 9 }, { size: 8, color: color.soft });
  });
  setStyle(doc, { size: 8.5, bold: true, color: color.brand });
  doc.textWithLink(address.text, x, y + 26, { url: address.url });
  write(doc, `Dúvidas? WhatsApp ${whatsappNumber} · ${contactEmail}`, x, y + 30.5, { size: 8, color: color.muted });
}

function footer(doc: jsPDF, quote: Quote) {
  const time = quote.issued.toLocaleTimeString('pt-BR', { hour: '2-digit', minute: '2-digit' });
  const pages = doc.getNumberOfPages();
  for (let index = 1; index <= pages; index++) {
    doc.setPage(index);
    rule(doc, page.height - 15);
    write(doc, `Orçamento nº ${quote.number} · gerado em ${window.location.host} em ${dateText(quote.issued)}, às ${time}`, left, page.height - 10, { size: 7, color: color.muted });
    write(doc, `${company.legalName} · CNPJ ${company.cnpj} · ${company.address}`, left, page.height - 6.5, { size: 6.5, color: color.muted });
    if (pages > 1) write(doc, `Página ${index} de ${pages}`, right, page.height - 10, { size: 7, color: color.muted, align: 'right' });
  }
}

import type { jsPDF } from 'jspdf';
import { contactEmail, whatsappNumber } from '../lib/contact';
import { planNames, plans, priceOf } from '../plans';
import { check, dash, disc, label, left, pairRight, paragraph, right, rule, width, write } from './draw';
import { buyAddress, dateText, money, peopleText, type Quote } from './quote';
import { metalColors, quoteColors as color } from './quoteColors';

/** Each plan's column, in millimetres, and where the first one begins: the names of the features have the rest. */
const column = 24;
const first = right - planNames.length * column;
const center = (index: number) => first + index * column + column / 2;
/** The heights of the table's head, of the line over each plan's features and of a feature. */
const head = 24;
const groupHeight = 7;
const rowHeight = 5.8;

/**
 * The page of the four plans side by side for the quote's bracket: their prices, what each one adds, and the quote's plan
 * marked. Rafael Palma sends his quotes like this (11/12/2026): the buyer asks for one plan, but the manager who approves
 * may choose a fuller one, and the prices are close. Gives the number of the page.
 */
export function comparison(doc: jsPDF, quote: Quote, logo: string | null): number {
  doc.addPage();
  let y = runningHead(doc, quote, logo);
  write(doc, 'Compare os planos', left, y, { size: 18, bold: true });
  const lead = `Os quatro planos para ${peopleText(quote.top)}, cada um uma SIPAT com 30 dias de acesso à plataforma. O ${quote.plan}, em destaque, é o plano deste orçamento.`;
  y = paragraph(doc, lead, { x: left, y: y + 6.5, width }, { size: 9, color: color.soft });
  y = table(doc, quote, y + 4);
  notes(doc, quote, y + 7);
  return doc.getCurrentPageInfo().pageNumber;
}

/** The top of the pages after the first: the logo small, the name, and the number and the validity of the quote. */
function runningHead(doc: jsPDF, quote: Quote, logo: string | null): number {
  const top = 14;
  let x = left;
  if (logo) {
    try {
      doc.addImage(logo, 'PNG', left, top, 12, 12, 'logo', 'SLOW');
      x = left + 15;
    } catch {
      // the name alone
    }
  }
  write(doc, 'SIPAT Online', x, top + 5.3, { size: 11, bold: true });
  write(doc, 'Plataforma on-line para a SIPAT da sua empresa', x, top + 9.7, { size: 7.5, color: color.muted });
  write(doc, `Orçamento nº ${quote.number}`, right, top + 5.3, { size: 8.5, bold: true, color: color.soft, align: 'right' });
  pairRight(doc, 'Válido até', dateText(quote.validUntil), top + 9.7, { size: 7.5, bold: true, color: color.brand });
  rule(doc, top + 17);
  return top + 30;
}

/**
 * The plans in columns with their metal, name and price, each one a link to its checkout with the bracket chosen; under
 * them every feature, in a row under the plan it comes from, checked in that plan and in the fuller ones.
 */
function table(doc: jsPDF, quote: Quote, y: number): number {
  const chosen = planNames.indexOf(quote.plan);
  const rows = plans.reduce((sum, plan) => sum + plan.features.length, 0);
  doc.setFillColor(color.mint);
  doc.roundedRect(first + chosen * column + 0.6, y, column - 1.2, head + plans.length * groupHeight + rows * rowHeight + 2, 2, 2, 'F');
  write(doc, `Valor para ${peopleText(quote.top)}`, left, y + 20.5, { size: 8.5, bold: true, color: color.soft });
  planNames.forEach((plan, index) => {
    const x = center(index);
    if (index === chosen) label(doc, 'Orçado', x, y + 4.8, 'center');
    else if (index === planNames.length - 1) write(doc, 'MAIS COMPLETO', x, y + 4.8, { size: 6, bold: true, color: color.muted, align: 'center' });
    disc(doc, x, y + 9, 1.8, metalColors[plan]);
    write(doc, plan, x, y + 15.5, { size: 10, bold: true, align: 'center' });
    const price = priceOf(plan, quote.top);
    write(doc, price.kind === 'value' ? money(price.value) : 'Sob consulta', x, y + 20.5, { size: 9, bold: true, color: index === chosen ? color.brand : color.ink, align: 'center' });
    doc.link(first + index * column, y, column, head, { url: buyAddress({ ...quote, plan }).url });
  });
  let line = y + head;
  rule(doc, line);
  plans.forEach((plan, from) => {
    label(doc, from === 0 ? 'Em todos os planos' : from === plans.length - 1 ? `Só no ${plan.name}` : `A partir do ${plan.name}`, left + 1, line + 5);
    line += groupHeight;
    for (const feature of plan.features) {
      write(doc, feature.text, left + 1, line + 4, { size: 8.5 });
      planNames.forEach((_, index) => (index >= from ? check(doc, center(index) - 1.3, line + 4.2) : dash(doc, center(index), line + 2.9)));
      line += rowHeight;
      doc.setDrawColor(color.faint);
      doc.setLineWidth(0.2);
      doc.line(left, line, right, line);
    }
  });
  return line;
}

/** Under the table: what every plan has, and how to take another plan than the quote's. */
function notes(doc: jsPDF, quote: Quote, y: number) {
  const style = { size: 8.5, color: color.soft };
  y = paragraph(doc, 'Todos os planos abrem no navegador do celular e do computador, sem instalar aplicativo.', { x: left, y, width }, style) + 1;
  paragraph(doc, `Valores para uma SIPAT de ${peopleText(quote.top)}, com 30 dias de acesso, válidos até ${dateText(quote.validUntil)}. Para ficar com outro plano, clique no nome dele na tabela ou fale com a gente: WhatsApp ${whatsappNumber} · ${contactEmail}.`, { x: left, y, width }, style);
}

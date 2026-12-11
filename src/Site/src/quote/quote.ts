import { contactEmail, whatsappNumber } from '../lib/contact';
import { bracketOf, planNames, plans, priceOf, type Bracket, type PlanName } from '../plans';

/**
 * The quote a buyer takes to the company's approval. Medium and large companies compare at least three before a
 * committee decides, and a print of the screen looks amateur (Rafael Palma, 10/12/2026: RAFA-0004). It is made in the
 * browser from the price table; the name and the e-mail of who asked go to SIPAT Online as well (register.ts).
 */

/** What the buyer writes on the quote: the name and the e-mail are required by the dialog, the company is optional. */
export interface Client { company: string; cnpj: string; name: string; email: string }

export const noClient: Client = { company: '', cnpj: '', name: '', email: '' };

/** How long a quote holds its price, in days. */
export const validDays = 30;

export interface Quote {
  /** The reference the buyer quotes back: the day, the plan, the bracket and three letters, as 20261211-OURO-200-K7M. */
  number: string;
  issued: Date;
  validUntil: Date;
  plan: PlanName;
  top: Bracket;
  value: number;
  client: Client;
}

const letters = 'ABCDEFGHJKLMNPQRSTUVWXYZ23456789';
const pad = (value: number) => String(value).padStart(2, '0');

/** The quote of a plan for a number of people, or null where the page has no price (above the largest bracket). */
export function makeQuote(plan: PlanName, people: number, client: Client, issued = new Date()): Quote | null {
  const top = bracketOf(people);
  const price = priceOf(plan, people);
  if (!top || price.kind !== 'value') return null;
  const suffix = Array.from(crypto.getRandomValues(new Uint8Array(3)), byte => letters[byte % letters.length]).join('');
  const day = `${issued.getFullYear()}${pad(issued.getMonth() + 1)}${pad(issued.getDate())}`;
  const validUntil = new Date(issued);
  validUntil.setDate(validUntil.getDate() + validDays);
  return { number: `${day}-${plan.toUpperCase()}-${top}-${suffix}`, issued, validUntil, plan, top, value: price.value, client };
}

/**
 * "R$ 1.186,00": the page writes whole reais (priceText), a quote writes the cents, as a purchasing department reads a
 * price; with a plain space, which the PDF's standard font writes as the page does.
 */
export const money = (value: number) => value.toLocaleString('pt-BR', { style: 'currency', currency: 'BRL' }).replace(/\s/g, ' ');

export const dateText = (date: Date) => date.toLocaleDateString('pt-BR');

export const peopleText = (top: Bracket) => `até ${top.toLocaleString('pt-BR')} pessoas`;

/** Everything a plan includes: each plan has all of the one before (plans.ts), so the quote lists them together. */
export function included(plan: PlanName): string[] {
  const chosen = plans.slice(0, planNames.indexOf(plan) + 1);
  return [...chosen.flatMap(item => item.features.map(feature => feature.text)), 'Sem instalar aplicativo: abre no navegador do celular e do computador'];
}

/**
 * The terms under the price, as the checkout and the questions of the home page state them: how to pay, when the access
 * comes and until when the price holds. The 30 days of access are in the item, beside the price.
 */
export const conditions = (quote: Quote): [string, string][] => [
  ['Pagamento', 'Pix, cartão de crédito (à vista ou parcelado) ou boleto.'],
  ['Liberação', 'O acesso chega por e-mail assim que o pagamento é confirmado: Pix e cartão na hora, boleto quando o banco confirmar.'],
  ['Validade', `Este orçamento vale até ${dateText(quote.validUntil)}.`],
];

/**
 * Who issues the quote, under the name in the letterhead: the legal name and the CNPJ once the .env has them
 * (VITE_COMPANY_LEGAL_NAME and VITE_COMPANY_CNPJ), since a purchasing department asks for both, the ways to reach SIPAT
 * Online and the site.
 */
export function issuer(): string[] {
  const legal = import.meta.env.VITE_COMPANY_LEGAL_NAME?.trim();
  const cnpj = import.meta.env.VITE_COMPANY_CNPJ?.trim();
  const registry = [legal, cnpj && `CNPJ ${cnpj}`].filter(Boolean).join(' · ');
  return [registry, `${contactEmail} · WhatsApp ${whatsappNumber}`, window.location.host].filter(Boolean);
}

/** The buyer's lines, in the order a quote addresses a company: name, CNPJ, to whom, e-mail. */
export function clientLines({ company, cnpj, name, email }: Client): string[] {
  return [company.trim(), cnpj.trim() && `CNPJ ${cnpj.trim()}`, name.trim() && `A/C ${name.trim()}`, email.trim()].filter(Boolean);
}

/** The checkout with this plan and bracket already chosen: the address the quote prints and its text. */
export function buyAddress(quote: Quote): { url: string; text: string } {
  const path = `/contratar?plano=${quote.plan}&pessoas=${quote.top}`;
  return { url: `${window.location.origin}${path}`, text: `${window.location.host}${path}` };
}

export const fileName = (quote: Quote) => `Orcamento-SIPAT-Online-${quote.plan}-${quote.top}-pessoas.pdf`;

export const mailSubject = (quote: Quote) => `Orçamento SIPAT Online: plano ${quote.plan}, ${peopleText(quote.top)}`;

/** The message that goes with the PDF, written for the people who approve the purchase. */
export const mailBody = (quote: Quote) => [
  'Olá,',
  '',
  'Segue o orçamento da SIPAT Online para a nossa SIPAT:',
  '',
  `Plano ${quote.plan}, ${peopleText(quote.top)}: ${money(quote.value)}`,
  'Uma SIPAT, com 30 dias de acesso à plataforma.',
  `Orçamento nº ${quote.number}, válido até ${dateText(quote.validUntil)}.`,
  '',
  `O PDF vai em anexo, com os quatro planos lado a lado na página 2. Para contratar: ${buyAddress(quote).url}`,
].join('\r\n');

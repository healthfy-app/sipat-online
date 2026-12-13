import type { CardTerms } from '../checkout/payment';
import { binOf } from './rules';

/**
 * The card goes from this page straight to PicPay, which gives back a token that stands for it for a few minutes and
 * pays one charge. That token is all the site's server ever sees. The two calls are the ones PicPay's own checkout
 * script makes (checkout-transparent), written here so that the page where a card is typed runs no code but the site's.
 */

/** A card as the buyer typed it, already checked (rules.ts). It lives in the page's memory while the form is open, and nowhere else. */
export interface TypedCard {
  /** Only the digits. */
  number: string;
  holder: string;
  /** The holder's CPF or CNPJ, without punctuation. */
  document: string;
  /** "02" and "2029", as PicPay takes them. */
  month: string;
  year: string;
  code: string;
}

/** PicPay was asked and the card did not become a token; the message is for the buyer. */
export class CardError extends Error {}

const silent = 'Não foi possível falar com o PicPay, que processa o cartão. Confira a internet e tente de novo, ou pague com Pix.';
const away = 'O PicPay não respondeu agora. Tente de novo em instantes ou pague com Pix.';
const refused = 'O PicPay não aceitou os dados do cartão. Confira o número, a validade e o código de segurança.';
const off = 'O pagamento com cartão não está disponível agora. Pague com Pix ou fale com a gente no WhatsApp.';
const unknown = 'Não reconhecemos a bandeira deste cartão. Confira o número, use outro cartão ou pague com Pix.';

/** How long PicPay is waited for. */
const patience = 20_000;

/** What PicPay answered, or the reason it did not, in the site's own words: its texts are not written for a buyer. */
async function ask(address: string, request: RequestInit = {}): Promise<unknown> {
  const giveUp = new AbortController();
  const timer = window.setTimeout(() => giveUp.abort(), patience);
  let response: Response;
  let answer: unknown;
  try {
    // nothing of the site goes along, neither a cookie nor the address of the page; and a card is never sent on to
    // wherever an answer points
    response = await fetch(address, { ...request, signal: giveUp.signal, credentials: 'omit', referrerPolicy: 'no-referrer', redirect: 'error' });
    // read under the same clock: an answer that stops halfway is given up too
    answer = await response.json().catch(() => null);
  } catch {
    throw new CardError(silent);
  } finally {
    window.clearTimeout(timer);
  }
  // the token of the store was not taken: nothing the buyer types changes that
  if (response.status === 401 || response.status === 403) throw new CardError(off);
  if (response.status >= 500) throw new CardError(away);
  if (!response.ok) throw new CardError(refused);
  return answer;
}

/** One text of an answer, when it is there and looks like what it should be: an answer is not taken on trust. */
function textOf(answer: unknown, field: string, form: RegExp): string | null {
  const value = typeof answer === 'object' && answer !== null ? (answer as Record<string, unknown>)[field] : null;
  return typeof value === 'string' && form.test(value) ? value : null;
}

const brands = new Map<string, Promise<string | null>>();

/**
 * The brand of a card, as PicPay names it ("Visa"), by the first six digits; null when the number is too short or
 * PicPay does not know it. Each start of number is asked once.
 */
export function brandOf(number: string): Promise<string | null> {
  const bin = binOf(number);
  if (!bin) return Promise.resolve(null);
  const kept = brands.get(bin);
  if (kept) return kept;
  const asked = ask(`${import.meta.env.VITE_PICPAY_CARD_BRAND}${bin}`).then(answer => textOf(answer, 'cardBrand', /^[\p{L}\d .-]{1,30}$/u));
  brands.set(bin, asked);
  // a failure is not kept: the next one who asks tries again
  asked.catch(() => brands.delete(bin));
  return asked;
}

/** The alphabet and the size of PicPay's tokens (card_t/AIChh82EgN440hTW8vQq…), which the site's server asks for too. */
const tokenForm = /^[A-Za-z0-9./_+-]{1,200}$/;

/**
 * PicPay's test environment makes no tokens. Its documentation gives the two below, with the card number that stands
 * for each: the first is denied by the bank, the second fails inside PicPay. Any other card pays, with the token of the
 * documentation's own example. In test, nothing that is typed leaves the page.
 */
const testCards = new Map([
  ['4389355432185991', 'card_t/BIChj63GkO650jVX0xSsIeRD03GxDY'],
  ['4389355432185992', 'card_t/CIChk54HlP760kWY1yTtJfSE14HyEZ'],
]);
const testPaid = 'card_t/AIChh82EgN440hTW8vQqHcPC82EwBW';

/** PicPay's own test numbers do not pass the check of a real card's last digit; in test they are taken as they are. */
export const isTestCard = (number: string) => testCards.has(number);

/** The token that pays one charge with this card: asked of PicPay, or, in test, one of the documentation's. */
export async function tokenOf(terms: CardTerms, card: TypedCard, test: boolean): Promise<string> {
  if (test) return testCards.get(card.number) ?? testPaid;
  const brand = await brandOf(card.number);
  if (!brand) throw new CardError(unknown);
  const answer = await ask(import.meta.env.VITE_PICPAY_CARD_TOKEN, {
    method: 'POST',
    headers: { 'Content-Type': 'application/json', Authorization: terms.token, MerchantCredential: terms.merchant },
    body: JSON.stringify({
      brand,
      cardNumber: card.number,
      cardholderName: card.holder,
      cardholderDocument: card.document,
      expirationMonth: card.month,
      expirationYear: card.year,
      cvv: card.code,
    }),
  });
  const token = textOf(answer, 'cardToken', tokenForm);
  if (!token) throw new CardError(away);
  return token;
}

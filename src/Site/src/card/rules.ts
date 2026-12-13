import { cnpjKey, digitsOf, isCnpj, isCpf, maskCnpj, maskCpf } from '../lib/forms';

/**
 * What a card looks like, checked on the page before anybody is asked: a mistyped digit is caught here, and what leaves
 * the page is already in the form the gateway takes. Nothing here keeps or sends anything.
 */

/** The shortest and the longest a card's number gets (ISO/IEC 7812). */
const shortest = 13;
const longest = 19;

/** American Express writes fifteen digits as 4-6-5 and prints a code of four on the front. */
const amexLength = 15;
const isAmex = (digits: string) => /^3[47]/.test(digits);

/** "4111 1111 1111 1111" as it is typed; American Express as "3782 822463 10005". */
export function maskNumber(value: string): string {
  const all = digitsOf(value);
  if (!isAmex(all)) return all.slice(0, longest).replace(/(\d{4})(?=\d)/g, '$1 ');
  const d = all.slice(0, amexLength);
  return [d.slice(0, 4), d.slice(4, 10), d.slice(10)].filter(Boolean).join(' ');
}

/** Whether the last digit checks the others (Luhn): one wrong digit, or two swapped, do not pass. */
export function isNumber(value: string): boolean {
  const d = digitsOf(value);
  if (d.length < shortest || d.length > longest || (isAmex(d) && d.length !== amexLength)) return false;
  let sum = 0;
  for (let i = 0; i < d.length; i++) {
    const digit = Number(d[d.length - 1 - i]);
    sum += i % 2 === 0 ? digit : digit > 4 ? digit * 2 - 9 : digit * 2;
  }
  return sum % 10 === 0;
}

/**
 * "12/29" as it is typed. A first digit above 1 is a month by itself: "5" is "05", and so is a "1" followed by the bar.
 * The year may come with its century, typed or filled in by the browser ("12/2029", "122029"): the field waits for it and
 * writes "12/29". No card ends in 2020 any more, so a year that begins with 20 is one still being typed, and whoever stops
 * there is told the date is wrong. Other than that the digits run on, so that fixing one of them in place works: with the
 * "1" of "12/29" taken out, the "1" typed in its place makes "12/29" again.
 */
export function maskExpiry(value: string): string {
  const month = /^\s*(\d)\s*[/.\- ]\s*$/.exec(value);
  if (month) return `0${month[1]}/`;
  const typed = digitsOf(value);
  const led = typed.length === 1 && Number(typed) > 1 ? `0${typed}` : typed;
  const century = /^\d{2}20/.test(led);
  const d = century && led.length >= 6 ? led.slice(0, 2) + led.slice(4, 6) : led.slice(0, century ? 5 : 4);
  return d.length > 2 ? `${d.slice(0, 2)}/${d.slice(2)}` : d;
}

/** How far ahead a card may end: no bank gives one for longer, so a year beyond it is a typo. */
const farthest = 20;

/**
 * The month and the year of "12/29" as the gateway takes them ("12" and "2029"), or null when it is not a date or the
 * card has ended. A card is good until the last day of its month.
 */
export function expiryOf(value: string, today = new Date()): { month: string; year: string } | null {
  const d = digitsOf(value);
  if (d.length !== 4) return null;
  const month = Number(d.slice(0, 2));
  const year = 2000 + Number(d.slice(2));
  const thisYear = today.getFullYear();
  if (month < 1 || month > 12 || year > thisYear + farthest) return null;
  if (year < thisYear || (year === thisYear && month < today.getMonth() + 1)) return null;
  return { month: d.slice(0, 2), year: String(year) };
}

/** How many digits the security code of this card has. */
export const codeLength = (number: string) => (isAmex(digitsOf(number)) ? 4 : 3);

export const maskCode = (value: string, number: string) => digitsOf(value).slice(0, codeLength(number));

export const isCode = (value: string, number: string) => digitsOf(value).length === codeLength(number) && digitsOf(value) === value;

/** The name as the card prints it: letters, with the spaces and marks a name has. */
export const maskHolder = (value: string) => value.replace(/[^\p{L}\p{M} .'-]/gu, '').replace(/\s{2,}/g, ' ').slice(0, 60);

/** A name, at the least: what a card prints is not the site's to judge, and the bank is who compares it. */
export const isHolder = (value: string) => /^\p{L}[\p{L}\p{M} .'-]*\p{L}\.?$/u.test(value.trim());

/** The name as a card prints it and a bank keeps it: in capitals and without accents ("JOAO DA SILVA"). */
export const printedName = (value: string) => value.trim().normalize('NFD').replace(/\p{M}/gu, '').toUpperCase();

/** A CPF while it has up to eleven digits; with more, or with a letter, the CNPJ of a company's card. */
export function maskDocument(value: string): string {
  const typed = value.toUpperCase().replace(/[^0-9A-Z]/g, '');
  return typed.length > 11 || /[A-Z]/.test(typed) ? maskCnpj(value) : maskCpf(value);
}

/** The holder's CPF or CNPJ without its punctuation, or null when its check digits do not add up. */
export const documentOf = (value: string) => (isCpf(value) ? digitsOf(value) : isCnpj(value) ? cnpjKey(value) : null);

/** The first six digits, which tell the brand of a card, once the number has them. */
export const binOf = (number: string) => (digitsOf(number).length >= 6 ? digitsOf(number).slice(0, 6) : null);

/** The end of a number, as the buyer recognizes the card: "final 1111". */
export const endOf = (number: string) => digitsOf(number).slice(-4);

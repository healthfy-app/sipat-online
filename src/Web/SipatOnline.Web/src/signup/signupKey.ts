import { limits } from '@/lib/limits';

/**
 * The key of a link. A drawn one is three groups of five, without the letters taken for one another (I, L, O, U); the
 * company may write its own instead, 6 to 20 letters and numbers. O, I and L are read as 0, 1 and 1 either way, so a key
 * on a poster is never typed wrong. The server has the same rule.
 */
const KEY_LENGTH = 15;
export const KEY_MIN = limits.shortestKey;
export const KEY_MAX = limits.longestKey;
const ALPHABET = '0123456789ABCDEFGHJKMNPQRSTUVWXYZ';

/** What was typed or came in the address, as the characters of a key; what cannot be in one is left out. */
export function cleanKey(typed: string): string {
  return [...typed.toUpperCase()]
    .map(letter => (letter === 'O' ? '0' : letter === 'I' || letter === 'L' ? '1' : letter))
    .filter(letter => ALPHABET.includes(letter)).join('').slice(0, KEY_MAX);
}

/** A key as a person writes it: capitals, accents and symbols left out, spaces as dashes, at most 20 letters and numbers. */
export function writtenKey(typed: string): string {
  let count = 0;
  return [...typed.normalize('NFD').replace(/[̀-ͯ]/g, '').toUpperCase().replace(/[\s–—]+/g, '-')]
    .filter(letter => /[A-Z0-9-]/.test(letter) && (letter === '-' || ++count <= KEY_MAX)).join('')
    .replace(/-{2,}/g, '-').replace(/^-/, '');
}

/** Whether what was written can be a key: 6 to 20 letters and numbers. */
export const isWholeKey = (typed: string): boolean => cleanKey(typed).length >= KEY_MIN && cleanKey(typed).length <= KEY_MAX && writtenKey(typed).replace(/-/g, '').length <= KEY_MAX;

/** The key as it is read: 7K2M9-QXD4T-RB8WH. */
export const shownKey = (key: string): string => key.replace(/(.{5})(?=.)/g, '$1-');

/**
 * The key in the address of the page. It comes after the "#", which a browser never sends to a server: the key is in no
 * log and goes to no other site.
 */
export function keyInAddress(hash: string): string | null {
  let typed = hash.replace(/^#/, '');
  try { typed = decodeURIComponent(typed); } catch { /* a broken address: read as it came */ }
  return isWholeKey(typed) ? cleanKey(typed) : null;
}

/** The address of a link, at the company's own address: a drawn key in its three groups, one the company wrote as written. */
export function signupAddress(origin: string, key: string): string {
  const written = writtenKey(key).replace(/-$/, '');
  const drawn = !written.includes('-') && written.length === KEY_LENGTH && cleanKey(written) === written;
  return `${origin}/cadastro#${drawn ? shownKey(written) : written}`;
}

/** What the device draws for one person's form: 32 random bytes, as the server reads them. */
export function drawReceipt(): string {
  const bytes = crypto.getRandomValues(new Uint8Array(32));
  return btoa(String.fromCharCode(...bytes)).replace(/\+/g, '-').replace(/\//g, '_').replace(/=+$/, '');
}

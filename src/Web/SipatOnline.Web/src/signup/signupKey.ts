/** The key of a link: three groups of five, without the letters taken for one another (I, L, O, U). The server has the same rule. */
export const KEY_LENGTH = 15;
const ALPHABET = '0123456789ABCDEFGHJKMNPQRSTVWXYZ';

/** What was typed or came in the address, as the characters of a key; what cannot be in one is left out. */
export function cleanKey(typed: string): string {
  return [...typed.toUpperCase()]
    .map(letter => (letter === 'O' ? '0' : letter === 'I' || letter === 'L' ? '1' : letter))
    .filter(letter => ALPHABET.includes(letter)).join('').slice(0, KEY_LENGTH);
}

/** The key as it is read: 7K2M9-QXD4T-RB8WH. */
export const shownKey = (key: string): string => key.replace(/(.{5})(?=.)/g, '$1-');

/**
 * The key in the address of the page. It comes after the "#", which a browser never sends to a server: the key is in no
 * log and goes to no other site.
 */
export function keyInAddress(hash: string): string | null {
  let typed = hash.replace(/^#/, '');
  try { typed = decodeURIComponent(typed); } catch { /* a broken address: read as it came */ }
  const key = cleanKey(typed);
  return key.length === KEY_LENGTH ? key : null;
}

/** The address of a link, at the company's own address. */
export const signupAddress = (origin: string, key: string): string => `${origin}/cadastro#${shownKey(cleanKey(key))}`;

/** What the device draws for one person's form: 32 random bytes, as the server reads them. */
export function drawReceipt(): string {
  const bytes = crypto.getRandomValues(new Uint8Array(32));
  return btoa(String.fromCharCode(...bytes)).replace(/\+/g, '-').replace(/\//g, '_').replace(/=+$/, '');
}

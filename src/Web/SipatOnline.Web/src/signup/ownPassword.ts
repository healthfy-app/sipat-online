/**
 * The password a person chooses for themselves, as the server judges it (SignupPassword): the login is the registration
 * number, which colleagues know, so a password anyone would try first is as good as none.
 */
const RUNS = ['0123456789', '9876543210', 'abcdefghijklmnopqrstuvwxyz', 'zyxwvutsrqponmlkjihgfedcba', 'qwertyuiop', 'asdfghjkl', 'zxcvbnm', '1q2w3e4r5t6y', 'q1w2e3r4t5y6'];
const COMMON = new Set([
  'senha', 'password', 'mudar', 'trocar', 'brasil', 'sipat', 'sipatonline', 'empresa', 'trabalho', 'seguranca', 'acesso', 'entrar', 'usuario',
  'admin', 'teste', 'iloveyou', 'teamo', 'amor', 'jesus', 'jesuscristo', 'deus', 'deusefiel', 'familia', 'flamengo', 'corinthians', 'palmeiras',
  'saopaulo', 'santos', 'vasco', 'gremio', 'internacional', 'cruzeiro', 'atletico', 'botafogo', 'fluminense', 'bahia', 'futebol', 'princesa',
  'estrela', 'felicidade', 'welcome', 'qwerty', 'asdfgh', 'abc', 'abcd',
]);

/** Longer than what the platform asks of a password the HR gives out: this one is all there is between a known login and the account. */
export const OWN_PASSWORD_LENGTH = 8;

const fold = (value: string) => value.normalize('NFD').replace(/\p{Mn}/gu, '').toLowerCase();

export const isLongEnough = (password: string): boolean => password.length >= OWN_PASSWORD_LENGTH;

/** A password someone would guess: one key over and over, a run of the keyboard, a common word, the person's name or login. */
export function isEasyToGuess(password: string, login: string, name: string): boolean {
  const text = fold(password).replace(/\s/g, '');
  if (new Set(text).size <= 2) return true;
  if (RUNS.some(run => run.includes(text))) return true;
  if (/^(.+)\1+$/s.test(text)) return true;
  if (text.length % 2 === 0 && /^(?:(.)\1)+$/s.test(text)) return true;
  const account = fold(login).replace(/\s/g, '');
  if (account.length >= 4 && text.includes(account)) return true;
  const word = text.replace(/[^\p{L}]/gu, '');
  const names = fold(name).split(/\s+/).filter(Boolean);
  return word.length > 0 && (COMMON.has(word) || names.some(part => part.length >= 3 && part === word) || word === names.join('')
    || (names.length > 1 && word === names[0] + names[names.length - 1]));
}

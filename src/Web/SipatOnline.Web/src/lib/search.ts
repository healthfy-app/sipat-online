/** A text as a search compares it: without its accents and in small letters. */
export const plain = (text: string) => text.normalize('NFD').replace(/\p{M}/gu, '').toLowerCase();

type Found = string | null | undefined;

/**
 * What somebody typed in a search box, ready to be looked for in the words of a line and in its numbers: a CNPJ or a
 * telephone is found with its dots or without them. With nothing typed, every line is found.
 */
export function finder(typed: string): (words: Found[], numbers?: Found[]) => boolean {
  const wanted = plain(typed.trim());
  if (!wanted) return () => true;
  const digits = /^[\d\s./()-]{3,}$/.test(wanted) ? wanted.replace(/\D/g, '') : '';
  return (words, numbers = []) => plain(words.filter(Boolean).join(' ')).includes(wanted)
    || (digits !== '' && numbers.some(number => number?.replace(/\D/g, '').includes(digits) ?? false));
}

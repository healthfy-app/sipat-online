import es from '@/i18n/es';
import { createTranslator } from '@/i18n/translate';

const translate = createTranslator(es);

/**
 * What stays in Portuguese for who reads the site in Spanish: the dictionary looks for a whole text of the page, so a
 * sentence with a value in the middle has to be written as one text.
 */
export function leftInPortuguese(element: HTMLElement): string[] {
  const walker = document.createTreeWalker(element, NodeFilter.SHOW_TEXT);
  const left: string[] = [];
  for (let node = walker.nextNode(); node; node = walker.nextNode()) {
    const text = node.nodeValue ?? '';
    if (/\p{L}/u.test(text) && translate(text) === text) left.push(text);
  }
  return left;
}

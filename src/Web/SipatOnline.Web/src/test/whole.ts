/**
 * A sentence with somebody's name in the middle is in more than one element of the page, since the name is marked for the
 * translator (`data-no-translate`). This finds it by what a person reads: all of it.
 */
type Said = string | RegExp;
const says = (element: Element, said: Said): boolean => (typeof said === 'string' ? element.textContent === said : said.test(element.textContent ?? ''));

/** For `getByText`: the smallest element that says it. */
export const whole = (said: Said) => (_own: string, element: Element | null): boolean =>
  element !== null && says(element, said) && ![...element.children].some(child => says(child, said));

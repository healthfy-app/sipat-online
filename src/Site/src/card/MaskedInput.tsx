import { useLayoutEffect, useRef, type ChangeEvent, type InputHTMLAttributes } from 'react';

const counted = /[\p{L}\d]/u;

/** How many letters and digits a text has: what the person typed, apart from what the mask wrote around it. */
const typedIn = (text: string) => [...text].filter(character => counted.test(character)).length;

/**
 * A field written with a mask as it is typed: the spaces of a card number, the bar of a date, the dots of a CPF. The
 * caret stays where the person is typing, also in the middle of the text, so that fixing one digit of a card does not
 * throw it to the end.
 */
export function MaskedInput({ value, mask, onValue, ...rest }: Omit<InputHTMLAttributes<HTMLInputElement>, 'value' | 'onChange'> & {
  value: string; mask: (typed: string) => string; onValue: (masked: string) => void;
}) {
  const input = useRef<HTMLInputElement>(null);
  /** How many typed characters come before the caret, kept from the change until the new text is on the screen. */
  const before = useRef<number | null>(null);

  const place = () => {
    const element = input.current;
    if (!element || before.current === null) return;
    let index = 0;
    for (let seen = 0; index < element.value.length && seen < before.current; index++) if (counted.test(element.value[index])) seen++;
    element.setSelectionRange(index, index);
    before.current = null;
  };

  useLayoutEffect(place, [value]);

  const change = (event: ChangeEvent<HTMLInputElement>) => {
    const element = event.target;
    const next = mask(element.value);
    // through the mask itself, so that what it drops (a letter in a number) or adds (the 0 of "05") is counted right
    before.current = typedIn(mask(element.value.slice(0, element.selectionStart ?? element.value.length)));
    onValue(next);
    // what was typed changed nothing, as a letter in a number: React puts the old text back after this, caret at the end
    if (next === value) queueMicrotask(place);
  };

  return <input {...rest} ref={input} value={value} onChange={change} />;
}

import { readFileSync } from 'node:fs';
import { describe, expect, it } from 'vitest';
import { cn } from './utils';

const theme = readFileSync('src/ui/tailwind.css', 'utf8');

/** The names the theme gives to one kind of thing: `--shadow-card` is `card`. */
const namesOf = (kind: string) => [...theme.matchAll(new RegExp(`^\\s*--${kind}-([a-z-]+):`, 'gm'))].map(([, name]) => name);

describe('joining classes', () => {
  it('keeps the last of two that say the same', () => {
    expect(cn('px-3 text-sm', false, 'px-4')).toBe('text-sm px-4');
  });

  it('takes no name of the theme for a colour', () => {
    const [pictures, shadows] = [namesOf('background-image'), namesOf('shadow')];
    expect([pictures.length > 0, shadows.length > 0]).toEqual([true, true]);
    for (const name of pictures) expect(cn(`bg-${name}`, 'bg-accent')).toBe(`bg-${name} bg-accent`);
    for (const name of shadows) expect(cn(`shadow-${name}`, 'shadow-none')).toBe('shadow-none');
  });
});

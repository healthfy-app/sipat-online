import { describe, expect, it } from 'vitest';
import { colors } from './colors';
import palette from './palette.css?raw';

describe('the colours of a canvas and of a printed page', () => {
  it('are the ones of the theme', () => {
    const named = Object.fromEntries([...palette.matchAll(/--color-([\w-]+): (#[0-9a-f]{6});/g)].map(([, name, value]) => [name, value]));
    const { white, black, ...fixed } = colors;
    expect([white, black]).toEqual(['#ffffff', '#000000']);
    for (const [name, value] of Object.entries(fixed)) {
      expect(named[name.replace(/([A-Z])/g, '-$1').replace(/([a-z])(\d)/, '$1-$2').toLowerCase()], name).toBe(value);
    }
  });
});

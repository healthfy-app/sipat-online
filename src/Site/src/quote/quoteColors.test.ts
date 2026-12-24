import { expect, it } from 'vitest';
import { metal, planNames } from '../plans';
import site from '../site.css?raw';
import { metalColors, quoteColors } from './quoteColors';

const theme = Object.fromEntries([...site.matchAll(/--color-([\w-]+): (#[0-9a-f]{6});/g)].map(([, name, value]) => [name, value]));

it('draws the quote with the colours of the site', () => {
  const { ink, soft, muted, brand, line, mint } = quoteColors;
  expect([ink, soft, muted, brand, line, mint]).toEqual(['ink', 'ink-soft', 'muted', 'brand', 'line', 'mint-50'].map(name => theme[name]));
});

it('gives each plan in the quote the metal it has on the page', () => {
  for (const plan of planNames) {
    const stop = (place: string) => theme[new RegExp(` ${place}-([\\w-]+)`).exec(metal[plan])![1]];
    expect(metalColors[plan], plan).toEqual({ fill: stop('via'), edge: stop('to') });
  }
});

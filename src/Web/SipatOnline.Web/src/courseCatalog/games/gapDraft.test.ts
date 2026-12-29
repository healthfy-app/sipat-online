import { describe, expect, it } from 'vitest';
import { readGap, rewrite, tapWord, writeGap } from './gapDraft';

const tapped = (sentence: string, ...places: number[]) => writeGap(places.reduce(tapWord, readGap(sentence)));
const typed = (sentence: string, written: string) => writeGap(rewrite(readGap(sentence), written));

describe('choosing the word that will be missing', () => {
  it('takes a tap on it, joins the ones beside it and lets go of them', () => {
    expect(tapped('Use o cinto de segurança.', 2)).toBe('Use o [cinto] de segurança.');
    expect(tapped('Use o cinto de segurança.', 2, 3, 4)).toBe('Use o [cinto de segurança].');
    expect(tapped('Use o cinto de segurança.', 4, 3, 2, 4)).toBe('Use o [cinto de] segurança.');
    expect(tapped('Use o cinto de segurança.', 2, 2)).toBe('Use o cinto de segurança.');
    expect(tapped('Use o cinto de segurança.', 0, 2)).toBe('Use o [cinto] de segurança.');
  });

  it('keeps the gap on its word while the sentence is written', () => {
    expect(typed('Use o [cinto]', 'Use sempre o cinto')).toBe('Use sempre o [cinto]');
    expect(typed('Use o [cinto]', 'Use o cinto em altura')).toBe('Use o [cinto] em altura');
    expect(typed('Use o [cinto]', 'Use o cintos')).toBe('Use o [cintos]');
    expect(typed('Use o [cinnto] já', 'Use o cinto já')).toBe('Use o [cinto] já');
    expect(typed('Use o [cinto] já', 'Use o já')).toBe('Use o já');
    expect(typed('Use o [cinto]', '')).toBe('');
  });

  it('understands a sentence that comes with the brackets, and takes no loose one', () => {
    expect(typed('', 'Leia a [placa] antes')).toBe('Leia a [placa] antes');
    expect(typed('Leia a placa', 'Leia a [placa')).toBe('Leia a placa');
  });
});

import { describe, expect, it } from 'vitest';
import { refineGloss, signFor } from '../../src/core/gloss';

const signs = new Set(['UM', 'UMA', 'O', 'A', 'E', 'PESQUISA', 'QUE', 'FAZER', 'IR', 'JORNAL', 'PESSOA', 'MELHOR', 'FAMÍLIA', 'AMIGO',
  'TRABALHAR', 'EQUIPE', 'BONITO', 'CORAÇÃO', 'ANIMAL', 'ESTAR', 'FELIZ', 'COMER', 'RÁPIDO', 'VOCÊ', 'NÃO', 'CASA']);
const has = (name: string) => signs.has(name);

describe('the signs of a Portuguese sentence', () => {
  it('keeps a word that has a sign and leaves out the ones Libras does not sign', () => {
    expect(signFor('CASA', has)).toBe('CASA');
    expect(signFor('PELO', has)).toBe('');
    expect(signFor('UMA', has)).toBe('');
    expect(signFor('É', has)).toBe('');
  });

  it('gives a word without a sign the form the dictionary has', () => {
    expect(signFor('FEITA', has)).toBe('FAZER');
    expect(signFor('FOI', has)).toBe('IR');
    expect(signFor('PESSOAS', has)).toBe('PESSOA');
    expect(signFor('MELHORES', has)).toBe('MELHOR');
    expect(signFor('AMIGOS', has)).toBe('AMIGO');
    expect(signFor('AMIGA', has)).toBe('AMIGO');
    expect(signFor('BONITAS', has)).toBe('BONITO');
    expect(signFor('CORAÇÕES', has)).toBe('CORAÇÃO');
    expect(signFor('ANIMAIS', has)).toBe('ANIMAL');
    expect(signFor('TRABALHANDO', has)).toBe('TRABALHAR');
    expect(signFor('TRABALHOU', has)).toBe('TRABALHAR');
    expect(signFor('TRABALHAM', has)).toBe('TRABALHAR');
    expect(signFor('COMEU', has)).toBe('COMER');
    expect(signFor('ESTÁ', has)).toBe('ESTAR');
    expect(signFor('RAPIDAMENTE', has)).toBe('RAPIDAMENTE');
  });

  it('leaves alone what is not a plain word, and a word nothing reaches', () => {
    expect(signFor('TIMES', has)).toBe('TIMES');
    expect(signFor('COVID-19', has)).toBe('COVID-19');
    expect(signFor('[PONTO]', has)).toBe('[PONTO]');
    expect(signFor('2024', has)).toBe('2024');
  });

  it('turns a whole sentence, and never leaves it empty', () => {
    expect(refineGloss('UMA PESQUISA QUE FOI FEITA PELO JORNAL', has)).toBe('PESQUISA QUE IR FAZER JORNAL');
    expect(refineGloss('E MELHORES MEMBROS DA FAMÍLIA E AMIGOS', has)).toBe('MELHOR MEMBROS FAMÍLIA AMIGO');
    expect(refineGloss('É O', has)).toBe('É O');
  });
});

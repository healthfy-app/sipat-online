import { describe, expect, it } from 'vitest';
import { changeLook, defaultLook, findLook, looks, partsOf, pictureOf, stepBody } from './catalog';

describe('the library of characters', () => {
  it('has fifty different looks, each put together from the parts of the library', () => {
    expect(looks).toHaveLength(50);
    expect(new Set(looks.map(look => look.slug)).size).toBe(50);
    for (const look of looks) {
      const parts = partsOf(look.slug);
      // the body and the head, and in the factory the hard hat
      expect(parts?.meshes, look.slug).toHaveLength(look.outfit === 'fabrica' ? 3 : 2);
      expect(parts?.moves, look.slug).toBeTruthy();
      expect(parts?.palette, look.slug).toBeTruthy();
    }
    expect(partsOf('nao-existe')).toBeNull();
  });

  it('goes through the characters only with the arrows, around the ends, keeping the rest', () => {
    const chosen = changeLook(findLook('homem-escritorio-04-escuro'), { hair: 'loiro' });
    expect(stepBody(chosen, 1).slug).toBe('mulher-escritorio-04-escuro-cabelo-loiro');
    expect(stepBody(chosen, -1).slug).toBe('mulher-crespo-puff-escritorio-04-escuro-cabelo-loiro');
    expect(stepBody(stepBody(chosen, -1), 1).slug).toBe(chosen.slug);
  });

  it('changes one choice and keeps the others', () => {
    const start = findLook('homem-fabrica-03-moreno');
    expect(changeLook(start, { outfit: 'escritorio' }).slug).toBe('homem-escritorio-03-moreno');
    expect(changeLook(start, { tone: '05-retinto' }).slug).toBe('homem-fabrica-05-retinto');
    expect(changeLook(start, { body: 'sem-genero' }).slug).toBe('sem-genero-fabrica-03-moreno');
  });

  it('has the files its picture is painted from, and falls back to the first look', () => {
    for (const look of looks) {
      expect(pictureOf(look.slug, 'corpo'), look.slug).toBeTruthy();
    }
    expect(pictureOf('nao-existe', 'corpo')).toBeNull();
    expect(findLook('nao-existe').slug).toBe(defaultLook);
  });
});

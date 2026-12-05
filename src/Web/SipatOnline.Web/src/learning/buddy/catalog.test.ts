import { describe, expect, it } from 'vitest';
import { changeLook, defaultLook, faceOf, figureOf, findLook, looks, partsOf, stepLook } from './catalog';

describe('the library of characters', () => {
  it('has thirty different looks, each put together from the parts of the library', () => {
    expect(looks).toHaveLength(30);
    expect(new Set(looks.map(look => look.slug)).size).toBe(30);
    for (const look of looks) {
      const parts = partsOf(look.slug);
      // the body and the head, and in the factory the hard hat
      expect(parts?.meshes, look.slug).toHaveLength(look.outfit === 'fabrica' ? 3 : 2);
      expect(parts?.moves, look.slug).toBeTruthy();
      expect(parts?.palette, look.slug).toBeTruthy();
    }
    expect(partsOf('nao-existe')).toBeNull();
  });

  it('goes around when the arrows pass the first or the last', () => {
    expect(stepLook(looks[0].slug, -1).slug).toBe(looks[29].slug);
    expect(stepLook(looks[29].slug, 1).slug).toBe(looks[0].slug);
    expect(stepLook(looks[4].slug, 1).slug).toBe(looks[5].slug);
  });

  it('changes one choice and keeps the others', () => {
    const start = findLook('homem-fabrica-03-moreno');
    expect(changeLook(start, { outfit: 'escritorio' }).slug).toBe('homem-escritorio-03-moreno');
    expect(changeLook(start, { tone: '05-retinto' }).slug).toBe('homem-fabrica-05-retinto');
    expect(changeLook(start, { body: 'sem-genero' }).slug).toBe('sem-genero-fabrica-03-moreno');
  });

  it('has a face and a whole body drawn of each, and falls back to the first look', () => {
    for (const look of looks) {
      expect(faceOf(look.slug), look.slug).toBeTruthy();
      expect(figureOf(look.slug), look.slug).toBeTruthy();
    }
    expect(faceOf('nao-existe')).toBeNull();
    expect(findLook('nao-existe').slug).toBe(defaultLook);
  });
});

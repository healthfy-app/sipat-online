import { beforeEach, describe, expect, it } from 'vitest';
import { buddyFiles, changeLook, defaultLook, findLook, looks, readLook, stepLook, writeLook } from './catalog';

describe('the library of characters', () => {
  beforeEach(() => localStorage.clear());

  it('has thirty different looks and a file made in Blender for each', () => {
    expect(looks).toHaveLength(30);
    expect(new Set(looks.map(look => look.slug)).size).toBe(30);
    expect(Object.keys(buddyFiles)).toHaveLength(30);
    for (const look of looks) expect(buddyFiles[`./library/${look.slug}.glb`], look.slug).toBeTypeOf('function');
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

  it('remembers the choice of each person and falls back to the first one', () => {
    expect(readLook('ana').slug).toBe(defaultLook);
    writeLook('ana', findLook('homem-escritorio-02-claro-moreno'));
    expect(readLook('ana').slug).toBe('homem-escritorio-02-claro-moreno');
    expect(readLook('beto').slug).toBe(defaultLook);
    localStorage.setItem('sipat:buddy-look:caio', 'nao-existe');
    expect(readLook('caio').slug).toBe(defaultLook);
  });
});

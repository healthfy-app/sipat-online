import { readdirSync, readFileSync } from 'node:fs';
import { describe, expect, it } from 'vitest';
import { assemble } from './assembly';
import { readLibraryFile } from './pieces/libraryFormat';
import { changeLook, findLook, nameOf, plainLook, standIn } from './look';
import { randomLook } from './randomLook';
import { fields, marks, type Field, type Look } from './traits/fields';

const everyField = Object.keys(fields) as Field[];
const library = 'src/learning/buddy/library';
/** What the server takes as a name (AvatarLooks.cs). */
const taken = /^v2-[0-9a-z]{36,80}$/;
/** Every look with one thing changed from the plain one, whatever there is to choose; the hairs also over each clothes. */
const everyChoice: Look[] = [
  ...everyField.flatMap(field => fields[field].map(choice => changeLook(plainLook, field, choice.id))),
  ...marks.map(mark => ({ ...plainLook, marks: [mark.id] })),
];

describe('the name a character is kept by', () => {
  it('brings back every choice, and is one the server takes', () => {
    for (const look of [...everyChoice, ...Array.from({ length: 200 }, () => randomLook(plainLook))]) {
      const name = nameOf(look);
      expect(name).toMatch(taken);
      expect({ ...findLook(name), marks: [...findLook(name).marks].sort() }).toEqual({ ...look, marks: [...look.marks].sort() });
    }
    expect(new Set(everyChoice.map(nameOf)).size).toBe(everyChoice.length - (everyField.length - 1));
  });

  it('from before is still a character, a different one for each', () => {
    const before = ['homem', 'mulher', 'sem-genero', 'homem-crespo', 'mulher-crespo-puff'].flatMap(head => ['fabrica', 'escritorio'].flatMap(uniform =>
      ['01-claro', '02-claro-moreno', '03-moreno', '04-escuro', '05-retinto'].flatMap(tone =>
        ['loiro', 'castanho-claro', 'castanho', 'castanho-escuro', 'preto'].map(hair => ({ uniform, name: `${head}-${uniform}-${tone}-cabelo-${hair}` })))));
    expect(new Set(before.map(({ name }) => nameOf(findLook(name)))).size).toBe(before.length);
    for (const { uniform, name } of before) expect(findLook(name)).toMatchObject({ outfit: uniform, hat: uniform === 'fabrica' ? 'amarelo' : 'nenhum' });
    expect(findLook('mulher-fabrica-04-escuro')).toEqual(findLook('mulher-fabrica-04-escuro-cabelo-castanho-escuro'));
  });

  it('that says nothing, or not everything, leaves the plain one there', () => {
    for (const name of [null, undefined, '', 'dragao', 'v2-', 'v2-#', 'homem-praia-01-claro']) expect(findLook(name)).toEqual(plainLook);
    const look = randomLook(plainLook);
    expect(findLook(`${nameOf(look)}7`)).toEqual(findLook(nameOf(look)));
    expect(findLook(nameOf({ ...plainLook, skin: '14' }).slice(0, 7))).toEqual({ ...plainLook, skin: '14' });
  });
});

describe('a character', () => {
  it('has the hard hat with the clothes of the factory, and only with them unless it is chosen', () => {
    const office = changeLook(plainLook, 'outfit', 'escritorio');
    expect(office.hat).toBe('nenhum');
    expect(changeLook(office, 'outfit', 'fabrica').hat).toBe('amarelo');
    expect(changeLook(changeLook(plainLook, 'hat', 'branco'), 'outfit', 'fabrica').hat).toBe('branco');
    expect(changeLook(changeLook(plainLook, 'hat', 'branco'), 'skin', '3').hat).toBe('branco');
  });

  it('stands always the same for who chose none', () => {
    expect(standIn('Maria Souza')).toEqual(standIn('Maria Souza'));
    expect(new Set(['Ana', 'Bruno', 'Caio', 'Dora', 'Elis', 'Fábio', 'Gil', 'Hugo'].map(name => nameOf(standIn(name)))).size).toBeGreaterThan(4);
  });

  it('finds in the library every piece it is made of, and there is nothing else there', () => {
    const needed = new Map<string, Set<string>>();
    // what is worn is made for the hair, the nose and the ears it is over: each is asked with every one of them
    const dressed = fields.hair.flatMap(hair => (['ears', 'glasses', 'earring', 'band', 'ornament', 'hearing', 'pencil', 'plaster'] as Field[]).flatMap(field =>
      fields[field].map(choice => ({ ...plainLook, hat: 'nenhum', hair: hair.id, [field]: choice.id }))));
    const pierced = fields.nose.flatMap(nose => fields.piercing.map(choice => ({ ...plainLook, nose: nose.id, piercing: choice.id })));
    for (const look of [...everyChoice, ...dressed, ...pierced]) {
      const { parcels, shape } = assemble(look);
      for (const { file, names } of [...parcels, ...(shape ? [{ file: shape, names: undefined }] : [])]) {
        needed.set(file, new Set([...needed.get(file) ?? [], ...names ?? []]));
      }
    }
    expect([...needed.keys()].map(file => `${file}.buddy`).sort()).toEqual(readdirSync(library).filter(file => file.endsWith('.buddy')).sort());
    for (const [file, names] of needed) {
      const read = readLibraryFile(new Uint8Array(readFileSync(`${library}/${file}.buddy`)).buffer);
      const has = read.pieces.map(piece => piece.name);
      for (const name of names) expect(has, file).toContain(name);
      expect(read.pieces.length + (read.mask ? 1 : 0) + (read.shape ? 1 : 0), file).toBeGreaterThan(0);
    }
  });
});

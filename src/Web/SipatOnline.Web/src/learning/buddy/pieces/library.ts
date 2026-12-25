import { bring } from './bring';
import { readLibraryFile, type LibraryFile } from './libraryFormat';

/** The files of the library. Each is fetched once and stays: the characters on a page share what they have in common. */

const addresses = import.meta.glob('../library/*.buddy', { eager: true, query: '?url&no-inline', import: 'default' }) as Record<string, string>;
const files = new Map<string, Promise<LibraryFile>>();

/** A file of the library by its name; who needs next one that did not come asks for it again. */
export async function libraryFile(name: string): Promise<LibraryFile> {
  const address = addresses[`../library/${name}.buddy`];
  if (!address) throw new Error(`The library has no ${name}.`);
  const known = files.get(name);
  if (known) return known;
  const coming = bring(address).then(readLibraryFile);
  files.set(name, coming);
  coming.catch(() => files.delete(name));
  return coming;
}

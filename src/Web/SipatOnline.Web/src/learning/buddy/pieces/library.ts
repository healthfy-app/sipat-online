import { readLibraryFile, type LibraryFile } from './libraryFormat';

/** The files of the library. Each is fetched once and stays: the characters on a page share what they have in common. */

const addresses = import.meta.glob('../library/*.buddy', { eager: true, query: '?url&no-inline', import: 'default' }) as Record<string, string>;
const files = new Map<string, Promise<LibraryFile>>();

/** A file of the library by its name; asked for again if it did not come. */
export function libraryFile(name: string): Promise<LibraryFile> {
  const known = files.get(name);
  if (known) return known;
  const address = addresses[`../library/${name}.buddy`];
  const coming = fetch(address ?? name).then(async response => {
    if (!address || !response.ok) throw new Error(`The library has no ${name}.`);
    return readLibraryFile(await response.arrayBuffer());
  });
  files.set(name, coming);
  coming.catch(() => files.delete(name));
  return coming;
}

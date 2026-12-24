import { readFileSync } from 'node:fs';
import type { Plugin, Rollup } from 'vite';

/** By portal, the code each address of it needs: '' is every address; one that ends with '/' is all that is under it. */
export type PortalFiles = Record<string, Record<string, string[]>>;

const tag = '<script src="/boot.js"></script>';
const empty = 'var portals = {};';

/**
 * `public/boot.js` as the built page asks for it: under a name of its own version, which the browser keeps for good, and
 * with the files of each portal written in it, so that a portal's code comes with the page instead of after the session
 * says whose it is. `/boot.js` itself stays where it is, for a page that was open before.
 */
export function bootScript(portals: PortalFiles): Plugin {
  return {
    name: 'sipat-boot-script',
    apply: 'build',
    enforce: 'post',
    generateBundle(_, bundle) {
      const chunks = Object.values(bundle).filter((file): file is Rollup.OutputChunk => file.type === 'chunk');
      /** The file and every other it cannot start without. */
      const withImports = (name: string, found = new Set<string>()): Set<string> => {
        if (!found.has(name)) {
          found.add(name);
          const file = bundle[name];
          if (file?.type === 'chunk') file.imports.forEach(other => withImports(other, found));
        }
        return found;
      };
      const page = bundle['index.html'];
      const entry = chunks.find(chunk => chunk.isEntry);
      if (page?.type !== 'asset' || !entry) return this.error('the page or its first script is not in the build');
      const first = withImports(entry.fileName);
      const filesOf = (module: string): string[] => {
        const chunk = chunks.find(item => item.moduleIds.some(id => id.replaceAll('\\', '/').endsWith(`/src/${module}`)));
        return chunk ? [...withImports(chunk.fileName)].filter(name => !first.has(name)) : this.error(`${module} is not in the build`);
      };
      const lists = Object.fromEntries(Object.entries(portals).map(([portal, addresses]) => [portal,
        Object.fromEntries(Object.entries(addresses).map(([address, modules]) => [address, [...new Set(modules.flatMap(filesOf))].map(name => `/${name}`)]))]));

      const script = readFileSync(new URL('./public/boot.js', import.meta.url), 'utf8').replace(/^\s*\/\/.*\r?\n/gm, '');
      const html = String(page.source);
      if (!script.includes(empty) || !html.includes(tag)) return this.error('boot.js or its place in the page changed');
      const file = this.emitFile({ type: 'asset', name: 'boot.js', source: script.replace(empty, () => `var portals = ${JSON.stringify(lists)};`) });
      page.source = html.replace(tag, `<script src="/${this.getFileName(file)}"></script>`);
    },
  };
}

import type { BuddyBrand } from '@/branding';
import { latestOnly } from '@/lib/latestOnly';
import { gather, type Dress } from '../pieces/dress';
import type { Look } from '../traits/fields';

/**
 * What the character is to wear. A person goes through the options faster than their pieces come: it puts on what was
 * asked last, and what does not come leaves it in what was asked before. `onNothing` is for when none of it came.
 */
export function createWardrobe({ onDress, onNothing }: { onDress(dress: Dress): void; onNothing(reason: unknown): void }) {
  const looks = latestOnly();
  let wanted: Promise<Dress> | null = null;
  return {
    async ask(look: Look, brand: BuddyBrand) {
      const stillCounts = looks.ask();
      const before = wanted;
      const coming = wanted = gather(look, brand).catch((reason: unknown) => {
        if (!before) throw reason;
        console.warn('Uma peça do personagem não carregou.', reason);
        return before;
      });
      try {
        const dress = await coming;
        if (stillCounts()) onDress(dress);
      } catch (reason) {
        if (stillCounts()) onNothing(reason);
      }
    },
  };
}

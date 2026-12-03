import { useState } from 'react';
import { cn } from '@/lib/utils';

/** A number that is always the same for the same training. */
const seedOf = (id: string) => [...id].reduce((sum, letter) => (sum * 31 + letter.charCodeAt(0)) >>> 0, 7);

/**
 * The cover of a training, as its card in "Conteúdos" shows it. Without one (or when it does not load), the portal's
 * dark green with the training's first letter and rings around it, set a little differently for each training.
 */
export default function TrainingCover({ id, title, cover, eager = false, className }: {
  id: string; title: string; cover: string | null;
  /** On screen from the start: it does not wait to be scrolled to, and is painted with the page. */
  eager?: boolean;
  className?: string;
}) {
  const [broken, setBroken] = useState<string | null>(null);
  if (cover && broken !== cover) {
    return <img alt="" className={cn('block size-full object-cover', className)} decoding={eager ? 'sync' : 'async'}
      loading={eager ? 'eager' : 'lazy'} onError={() => setBroken(cover)} src={cover} />;
  }

  const seed = seedOf(id);
  const light = [[22, 0], [80, 8], [50, 100], [12, 88], [92, 78]][seed % 5];
  // three greens of the same family, so that trainings without a picture are not all the same box
  const [bright, middle, deep] = [['#2f846a', '#1a5646', '#0f2f28'], ['#237a76', '#125053', '#0b2c30'], ['#4d8050', '#275638', '#12301f']][Math.floor(seed / 5) % 3];
  return <span aria-hidden="true" className={cn('@container grid size-full place-items-center bg-forest-deep', className)}
    style={{ backgroundImage: `radial-gradient(105% 130% at ${light[0]}% ${light[1]}%, ${bright} 0%, ${middle} 46%, ${deep} 100%)` }}>
    <span className="col-start-1 row-start-1 font-['Schibsted_Grotesk'] text-[clamp(1.25rem,19cqi,6rem)] leading-none font-extrabold tracking-[-0.04em] text-white">
      {title.trim().charAt(0).toLocaleUpperCase('pt-BR')}
    </span>
  </span>;
}

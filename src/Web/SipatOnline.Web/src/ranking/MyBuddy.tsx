import { Pencil } from 'lucide-react';
import { useState } from 'react';
import { Link } from 'react-router-dom';
import { stagePlatform } from '@/branding';
import BuddyFigure from '@/learning/buddy/BuddyFigure';
import { defaultLook } from '@/learning/buddy/catalog';
import { cn } from '@/lib/utils';

/** Where a participant chooses the character that stands for them. */
export const avatarEditor = '/learning/avatar';

/**
 * Only the participant's own character: its picture, and where the company has the 3D on, alive on a step in the
 * company's colour, moving when tapped. Who chose none sees the first one of the library and is invited to choose.
 */
export function MyBuddy({ avatar, brandColor, compact = false, from, live = false }: {
  avatar: string | null; brandColor?: string | null;
  /** The company has the 3D character on. */
  live?: boolean;
  /** A fixed height, for where it stands among other things. */
  compact?: boolean;
  /** The page it is on, for the editor to lead back to it. */
  from?: string;
}) {
  const [platform] = useState(() => stagePlatform(brandColor));
  return <div className={cn('relative overflow-hidden rounded-[2rem] bg-white/6 ring-1 ring-white/12 ring-inset', !compact && 'grid h-full grid-rows-[minmax(24rem,1fr)_auto]')}>
    <div aria-hidden="true" className="pointer-events-none absolute inset-0 bg-[radial-gradient(70%_55%_at_50%_40%,var(--rank-glow)_0%,transparent_100%)] opacity-80" />
    <div className={cn('relative', compact && 'h-64 sm:h-72')}>
      <BuddyFigure className="absolute inset-0" live={live} look={avatar ?? defaultLook} platform={platform} storageKey="ranking" />
    </div>
    <Link className="relative flex min-h-12 items-center justify-center gap-2 border-t border-white/10 px-5 font-display text-[0.9375rem] font-bold text-white no-underline transition-colors hover:bg-white/8 focus-visible:outline-2 focus-visible:-outline-offset-2 focus-visible:outline-(--rank-tint)"
      state={from ? { from } : undefined} to={avatarEditor}>
      <Pencil aria-hidden="true" className="size-4 text-(--rank-tint)" />{avatar ? 'Editar avatar' : 'Escolha o seu avatar'}
    </Link>
  </div>;
}


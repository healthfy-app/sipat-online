import { Pencil, UserRound } from 'lucide-react';
import { useState } from 'react';
import { Link } from 'react-router-dom';
import { stagePlatform } from '@/branding';
import BuddyFigure from '@/learning/buddy/BuddyFigure';
import { findLook, standIn } from '@/learning/buddy/look';
import { cn } from '@/lib/utils';

/** Where a participant chooses the character that stands for them. */
const avatarEditor = '/learning/avatar';

/**
 * Only the participant's own character, on a step in the company's colour; where the company has the 3D on, it moves.
 * Who chose none sees the one that stands for them on the podium, and is invited to choose.
 */
export function MyBuddy({ avatar, name, brandColor, compact = false, from, live = false }: {
  avatar: string | null; name: string; brandColor?: string | null;
  /** The company has the 3D character on. */
  live?: boolean;
  /** A fixed height, for where it stands among other things. */
  compact?: boolean;
  /** The page it is on, for the editor to lead back to it. */
  from?: string;
}) {
  const [platform] = useState(() => stagePlatform(brandColor));
  const look = avatar ? findLook(avatar) : standIn(name);
  return <div className={cn('relative overflow-hidden rounded-[2rem] bg-white/6 ring-1 ring-white/12 ring-inset', !compact && 'grid h-full grid-rows-[minmax(24rem,1fr)_auto]')}>
    <div aria-hidden="true" className="pointer-events-none absolute inset-0 bg-[radial-gradient(70%_55%_at_50%_40%,var(--rank-glow)_0%,transparent_100%)] opacity-80" />
    <div className={cn('relative', compact && 'h-64 sm:h-72')}>
      <BuddyFigure className="absolute inset-0" live={live} look={look} platform={platform}>
        <UserRound className="absolute inset-0 m-auto size-24 text-white/25" strokeWidth={1.25} />
      </BuddyFigure>
    </div>
    <Link className="relative flex min-h-12 items-center justify-center gap-2 border-t border-white/10 px-5 font-display text-[0.9375rem] font-bold text-white no-underline transition-colors hover:bg-white/8 focus-visible:outline-2 focus-visible:-outline-offset-2 focus-visible:outline-(--rank-tint)"
      state={from ? { from } : undefined} to={avatarEditor}>
      <Pencil aria-hidden="true" className="size-4 text-(--rank-tint)" />{avatar ? 'Mudar meu boneco' : 'Escolha o seu boneco'}
    </Link>
  </div>;
}


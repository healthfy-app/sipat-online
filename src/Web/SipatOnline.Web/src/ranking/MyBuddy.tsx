import { Pencil } from 'lucide-react';
import { useEffect, useState } from 'react';
import { Link } from 'react-router-dom';
import { stagePlatform } from '@/branding';
import LearnerBuddy from '@/learning/buddy/LearnerBuddy';
import { defaultLook, modelUrl } from '@/learning/buddy/catalog';
import { cn } from '@/lib/utils';

/** Where a participant chooses the character that stands for them. */
export const avatarEditor = '/learning/avatar';

/**
 * Only the participant's own character, alive in 3D on a step in the company's colour: tapping it makes it move. Who
 * chose none sees the first one of the library and is invited to choose.
 */
export function MyBuddy({ avatar, brandColor, compact = false, from }: {
  avatar: string | null; brandColor?: string | null;
  /** A fixed height, for where it stands among other things. */
  compact?: boolean;
  /** The page it is on, for the editor to lead back to it. */
  from?: string;
}) {
  const [url, setUrl] = useState<string | null>(null);
  const [platform] = useState(() => stagePlatform(brandColor));
  const slug = avatar ?? defaultLook;
  useEffect(() => {
    let current = true;
    void modelUrl(slug).then(found => { if (current && found) setUrl(found); });
    return () => { current = false; };
  }, [slug]);
  return <div className={cn('relative overflow-hidden rounded-[2rem] bg-white/6 ring-1 ring-white/12 ring-inset', !compact && 'grid h-full grid-rows-[minmax(24rem,1fr)_auto]')}>
    <div aria-hidden="true" className="pointer-events-none absolute inset-0 bg-[radial-gradient(70%_55%_at_50%_40%,var(--rank-glow)_0%,transparent_100%)] opacity-80" />
    <div className={cn('relative', compact && 'h-64 sm:h-72')}>
      {url && <LearnerBuddy className="absolute inset-0" done={0} modelUrl={url} platform={platform} stage storageKey="ranking" total={0} />}
    </div>
    <Link className="relative flex min-h-12 items-center justify-center gap-2 border-t border-white/10 px-5 font-display text-[0.9375rem] font-bold text-white no-underline transition-colors hover:bg-white/8 focus-visible:outline-2 focus-visible:-outline-offset-2 focus-visible:outline-(--rank-tint)"
      state={from ? { from } : undefined} to={avatarEditor}>
      <Pencil aria-hidden="true" className="size-4 text-(--rank-tint)" />{avatar ? 'Editar avatar' : 'Escolha o seu avatar'}
    </Link>
  </div>;
}


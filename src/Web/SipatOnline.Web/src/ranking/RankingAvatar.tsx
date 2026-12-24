import { useState } from 'react';
import { cn } from '@/lib/utils';
import { initials } from '@/profile/profilePicture';

/** The picture the person chose, or the initials of their name. */
export function RankingAvatar({ name, picture, className }: { name: string; picture?: string | null; className?: string }) {
  const [broken, setBroken] = useState(false);
  if (picture && !broken) {
    return <img alt="" className={cn('shrink-0 rounded-full object-cover', className)} decoding="async" loading="lazy" onError={() => setBroken(true)} src={picture} />;
  }
  return <span aria-hidden="true" className={cn('grid shrink-0 place-items-center rounded-full font-display font-bold', className)}>{initials(name)}</span>;
}

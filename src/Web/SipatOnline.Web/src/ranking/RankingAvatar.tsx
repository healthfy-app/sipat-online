import { useState } from 'react';
import { cn } from '@/lib/utils';

/** The picture the person chose, or the initials of their name. */
export function RankingAvatar({ name, picture, className }: { name: string; picture?: string | null; className?: string }) {
  const [broken, setBroken] = useState(false);
  if (picture && !broken) {
    return <img alt="" className={cn('shrink-0 rounded-full object-cover', className)} decoding="async" loading="lazy" onError={() => setBroken(true)} src={picture} />;
  }
  const words = name.trim().split(/\s+/).filter(Boolean);
  const initials = `${words[0]?.[0] ?? ''}${words.length > 1 ? words[words.length - 1][0] : ''}`.toLocaleUpperCase('pt-BR');
  return <span aria-hidden="true" className={cn('grid shrink-0 place-items-center rounded-full font-display font-bold', className)}>{initials}</span>;
}

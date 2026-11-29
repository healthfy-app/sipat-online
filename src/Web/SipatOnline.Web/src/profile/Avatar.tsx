import { ShieldCheck } from 'lucide-react';
import { useState } from 'react';
import { cn } from '@/lib/utils';
import { initials } from './profilePicture';

/** The picture a person chose, or the initials of their name; the operation's team shows the shield. */
export function Avatar({ name, picture, operation = false, className }: { name: string; picture: string | null; operation?: boolean; className?: string }) {
  const [broken, setBroken] = useState(false);
  return picture && !broken
    ? <img alt="" className={cn('size-9 shrink-0 rounded-full object-cover', className)} loading="lazy" onError={() => setBroken(true)} src={picture} />
    : <span aria-hidden="true" className={cn('grid size-9 shrink-0 place-items-center rounded-full text-xs font-bold', operation ? 'bg-[#12332c] text-signal' : 'bg-accent text-accent-foreground', className)}>
        {operation ? <ShieldCheck className="size-4" /> : initials(name)}
      </span>;
}

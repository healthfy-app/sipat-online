import { Camera } from 'lucide-react';
import { useEffect, useState } from 'react';
import { Link } from 'react-router-dom';
import { getMyProfile } from '@/api';
import { keptAnswer } from '@/lib/keptAnswer';
import { cn } from '@/lib/utils';
import { Avatar } from '@/profile/Avatar';

/** The picture last seen on this device, by person: it is there from the first paint. Undefined while not known. */
const storageKey = (participantId: string) => `sipat:my-photo:${participantId}`;
function remembered(participantId?: string): string | null | undefined {
  if (!participantId) return undefined;
  try { return JSON.parse(localStorage.getItem(storageKey(participantId)) ?? 'null')?.picture; } catch { return undefined; }
}

const kept = keptAnswer(() => getMyProfile());
/** The picture changes on "Meu perfil": passing there makes the next page ask again. */
export const forgetMyPhoto = kept.forget;

/**
 * The person's own picture, in a rounded square, on the way to "Meu perfil". Who has none sees the initials and a
 * small camera, the invitation to choose one.
 */
export default function MyPhoto({ name, participantId, className }: { name: string; participantId?: string; className?: string }) {
  const [picture, setPicture] = useState(() => remembered(participantId));
  useEffect(() => {
    let active = true;
    kept.ask(participantId).then(profile => {
      if (!active) return;
      setPicture(profile.picture);
      try { if (participantId) localStorage.setItem(storageKey(participantId), JSON.stringify({ picture: profile.picture })); } catch { /* it is asked for again next time */ }
    }, () => undefined);
    return () => { active = false; };
  }, [participantId]);

  return <Link aria-label={picture === null ? 'Meu perfil: escolher uma foto' : 'Abrir meu perfil'} className={cn(
    'group relative block size-26 rounded-[1.375rem] no-underline max-[640px]:size-14 max-[640px]:rounded-2xl',
    'shadow-[0_0_0_3px_rgb(255_255_255/90%),0_20px_36px_-16px_rgb(0_0_0/70%)] transition-[scale] duration-200 ease-out-soft active:scale-[0.97] motion-safe:hover:scale-[1.03]',
    'focus-visible:outline-3! focus-visible:outline-offset-5! focus-visible:outline-signal!', className)} to="/perfil">
    <Avatar className="size-full rounded-[inherit] bg-(--rank-glow,var(--color-sipat)) text-3xl font-extrabold text-white max-[640px]:text-lg" key={picture} name={name} picture={picture ?? null} />
    {picture === null && <span aria-hidden="true" className="absolute -right-1.5 -bottom-1.5 grid size-8 place-items-center rounded-full bg-signal text-(--rank-deep,var(--color-forest-deep)) shadow-[0_0_0_3px_var(--rank-mid,var(--color-forest))] max-[640px]:size-5.5">
      <Camera className="size-4 max-[640px]:size-3" strokeWidth={2.5} />
    </span>}
  </Link>;
}

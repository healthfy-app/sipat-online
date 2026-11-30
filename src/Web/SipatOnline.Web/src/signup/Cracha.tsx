import { Ban, Check, Clock, PencilLine, User } from 'lucide-react';
import type { ReactNode } from 'react';
import { cn } from '@/lib/utils';

export type CrachaState = 'building' | 'pending' | 'approved' | 'refused';

const strips: Record<CrachaState, { text: string; icon: ReactNode; look: string }> = {
  building: { text: 'Preenchendo', icon: <PencilLine aria-hidden="true" />, look: 'bg-[#eef4f1] text-[#405a50]' },
  pending: { text: 'Aguardando liberação', icon: <Clock aria-hidden="true" />, look: 'bg-[#fff5d9] text-[#705300]' },
  approved: { text: 'Liberado', icon: <Check aria-hidden="true" strokeWidth={3} />, look: 'bg-[#d6f3e1] text-[#0b5a2c]' },
  refused: { text: 'Não liberado', icon: <Ban aria-hidden="true" />, look: 'bg-[#f1efe8] text-[#52514d]' },
};

/**
 * The badge the person puts together while they fill the form in, hanging from its strap: the company's name and logo,
 * their picture, name, where they work and the login. At the end it takes the seal of how the request stands.
 */
export function Cracha({ company, logo, name, place, login, picture, state, centred = false, className }: {
  company: string; logo: string | null; name: string; place: string; login: string | null; picture: string | null; state: CrachaState;
  /** Hangs in the middle of the height it is given, the strap as long as it takes. */
  centred?: boolean; className?: string;
}) {
  const strip = strips[state];
  return (
    <div className={cn('relative flex w-full flex-col items-center', centred && 'h-full', className)}>
      {/* the strap comes from above the screen and goes in the slot of the badge */}
      <span aria-hidden="true" className={cn('relative z-0 -mb-9 block w-4 shrink-0 bg-signal shadow-[inset_-3px_0_0_rgb(0_0_0/7%)]', centred ? 'min-h-24 flex-1' : 'h-24')} />
      <div aria-label={`Crachá: ${[name, place, login ? `login ${login}` : '', strip.text].filter(Boolean).join(', ')}`}
        className="relative z-10 w-full max-w-74 shrink-0 overflow-hidden rounded-[28px] bg-white text-center text-[#0e2a22] shadow-[0_28px_60px_-24px_rgb(0_0_0/65%)]" role="img">
        <div className="relative grid justify-items-center gap-2.5 bg-[#14694b] px-5 pt-4.5 pb-18 text-white">
          <span aria-hidden="true" className="block h-2.5 w-14 rounded-full bg-forest-deep" />
          {logo && <span className="mt-0.5 flex h-12 min-w-12 items-center justify-center rounded-xl bg-white px-1.5"><img alt="" className="block h-9 w-auto max-w-40 object-contain" src={logo} /></span>}
          <span className="line-clamp-2 text-base leading-snug font-semibold wrap-anywhere">{company}</span>
        </div>
        <div className="-mt-14 grid justify-items-center px-5 pb-5">
          <span className="relative grid size-28 place-items-center overflow-hidden rounded-full border-[5px] border-white bg-[#e7f2ec] text-[#14694b]">
            {picture ? <img alt="" className="block size-full object-cover" src={picture} /> : <User aria-hidden="true" className="size-10" strokeWidth={1.75} />}
          </span>
          <strong className={cn('mt-3 line-clamp-2 text-[1.375rem] leading-[1.2] font-bold text-balance wrap-anywhere', !name && 'text-[#8fa39a]')}>{name || 'Seu nome'}</strong>
          {place && <span className="mt-1 line-clamp-2 text-base leading-snug text-[#52635b] wrap-anywhere">{place}</span>}
          {login && <span className="mt-1.5 max-w-full text-base leading-snug text-[#52635b] wrap-anywhere">Login <strong className="font-bold text-[#0e2a22]">{login}</strong></span>}
        </div>
        <div className={cn('flex min-h-12 items-center justify-center gap-2 px-4 py-2.5 text-base leading-tight font-bold [&_svg]:size-5 [&_svg]:shrink-0', strip.look,
          state === 'approved' && 'motion-safe:animate-stamp')} key={state}>
          {strip.icon}{strip.text}
        </div>
      </div>
      {centred && <span aria-hidden="true" className="block flex-1" />}
    </div>
  );
}

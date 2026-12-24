import { Ban, Check, PencilLine, User } from 'lucide-react';
import { useEffect, useRef, useState, type CSSProperties, type ReactNode } from 'react';
import { cn } from '@/lib/utils';
import { cardBand } from './cardColors';
import { guillocheOnColor, guillocheOnWhite, laminate, ribbon, sealPath, steel } from './textures';
import { useSwing } from './useSwing';

type CrachaState = 'building' | 'pending' | 'approved' | 'refused';

/** A clock whose hand goes round: something is being waited for, and the screen is at it. */
function Clock() {
  return <svg aria-hidden="true" fill="none" stroke="currentColor" strokeLinecap="round" strokeWidth="2" viewBox="0 0 24 24">
    <circle cx="12" cy="12" r="9.5" /><path d="M12 12h3.8" /><path className="origin-[12px_12px] motion-safe:animate-[spin_5s_linear_infinite]" d="M12 12V6.4" />
  </svg>;
}

const strips: Record<CrachaState, { text: string; icon: ReactNode; look: string }> = {
  building: { text: 'Preenchendo', icon: <PencilLine aria-hidden="true" />, look: 'bg-(--company-soft) text-(--company-ink)' },
  pending: { text: 'Aguardando liberação', icon: <Clock />, look: 'bg-signal-soft text-signal-ink' },
  approved: { text: 'Liberado', icon: <Check aria-hidden="true" strokeWidth={3} />, look: 'bg-action-soft text-action-deep' },
  refused: { text: 'Não liberado', icon: <Ban aria-hidden="true" />, look: 'bg-gold-48 text-mist-565' },
};

const papers = ['bg-signal', 'bg-mint', 'bg-white', 'bg-signal', 'bg-moss-102'];
/** Bits of paper thrown when the person is let in, each with its own way out; once, and then they are gone. */
function Papers() {
  const [bits] = useState(() => Array.from({ length: 28 }, (_, index) => {
    const angle = (index / 28) * Math.PI * 2 + Math.random() * 0.5;
    const far = 120 + Math.random() * 130;
    return { paper: papers[index % papers.length], style: {
      '--x': `${(Math.cos(angle) * far).toFixed(0)}px`, '--y': `${(Math.sin(angle) * far * 0.8 - 70).toFixed(0)}px`, '--turn': `${((Math.random() - 0.5) * 900).toFixed(0)}deg`,
      width: `${5 + (index % 3) * 2}px`, height: `${8 + (index % 4) * 2}px`, animationDelay: `${(380 + Math.random() * 90).toFixed(0)}ms`,
    } as CSSProperties };
  }));
  return <span aria-hidden="true" className="pointer-events-none absolute top-[58%] left-1/2 z-20 hidden motion-safe:block">
    {bits.map(({ paper, style }, index) => <i className={cn('absolute block animate-paper rounded-[2px]', paper)} key={index} style={style} />)}
  </span>;
}

/** Whether the person was let in before our eyes, and not already in when the screen opened: worth a celebration. */
function useCelebration(state: CrachaState, push: (force: number) => void) {
  const before = useRef(state);
  const [celebrating, setCelebrating] = useState(false);
  useEffect(() => {
    const came = before.current;
    before.current = state;
    if (state !== 'approved' || came !== 'pending') return;
    setCelebrating(true);
    const timer = window.setTimeout(() => push(30), 380);
    try { navigator.vibrate?.([14, 60, 26]); } catch { /* a device without it */ }
    return () => window.clearTimeout(timer);
  }, [state, push]);
  return celebrating;
}

/** The strap comes from above the screen, and its steel clasp goes through the slot of the card. */
function Strap({ centred }: { centred: boolean }) {
  return <>
    <span aria-hidden="true" className={cn('relative z-0 block w-4.5 shrink-0', centred ? 'min-h-20 flex-1' : 'h-11')} style={ribbon} />
    <span aria-hidden="true" className="relative z-20 -mt-px block h-4 w-7 shrink-0 rounded-[5px] shadow-[0_1px_3px_rgb(0_0_0/45%)] ring-1 ring-black/15" style={steel} />
    <span aria-hidden="true" className="relative z-20 -mt-1 block h-7 w-4 shrink-0 rounded-b-full border-[3px] border-t-0 border-steel-234 shadow-[inset_0_-1px_1px_rgb(255_255_255/80%),0_1px_2px_rgb(0_0_0/35%)]" />
  </>;
}

/** The person's picture in its circle, with the seal over it once they are in. */
function Portrait({ picture, approved, celebrating }: { picture: string | null; approved: boolean; celebrating: boolean }) {
  return <span className="relative block size-28">
    <span className="grid size-28 place-items-center overflow-hidden rounded-full border-[5px] border-white bg-(--company-soft) text-(--company) shadow-[0_5px_14px_-4px_rgb(0_0_0/40%)]">
      {picture ? <img alt="" className="block size-full object-cover motion-safe:animate-settle" draggable={false} key={picture.length} src={picture} /> : <User aria-hidden="true" className="size-10" strokeWidth={1.75} />}
    </span>
    {approved && <span aria-hidden="true" className={cn('absolute -right-2 -bottom-1 block size-12 -rotate-8', celebrating && 'motion-safe:animate-seal')}>
      {celebrating && <span className="absolute inset-0 hidden rounded-full border-2 border-signal motion-safe:block motion-safe:animate-ripple" />}
      <svg className="relative block size-full drop-shadow-[0_2px_3px_rgb(0_0_0/35%)]" viewBox="0 0 48 48">
        <path d={sealPath} fill="var(--color-signal)" /><circle cx="24" cy="24" fill="none" r="17.5" stroke="var(--color-gold-338)" strokeDasharray="1.5 2" strokeWidth="1" />
        <path d="m16.5 24.5 5.2 5.2 10-11" fill="none" stroke="var(--color-forest-deep)" strokeLinecap="round" strokeLinejoin="round" strokeWidth="4" />
      </svg>
    </span>}
  </span>;
}

/** What is written under the picture: the name, where they work and the login. */
function Holder({ name, place, login }: { name: string; place: string; login: string | null }) {
  return <>
    <strong className={cn('mt-3 line-clamp-2 text-[1.375rem] leading-[1.2] font-bold text-balance wrap-anywhere', !name && 'text-moss-303')} data-no-translate={name ? true : undefined}>{name || 'Seu nome'}</strong>
    {place && <span className="mt-1 line-clamp-2 text-base leading-snug text-ink-muted wrap-anywhere" data-no-translate>{place}</span>}
    {login && <span className="mt-1.5 max-w-full text-base leading-snug text-ink-muted wrap-anywhere">Login <strong className="font-bold text-ink">{login}</strong></span>}
  </>;
}

/**
 * The badge the person puts together while they fill the form in, hanging from its strap: the company's name, logo and
 * colour (from `cardTheme`, around it), their picture, name, where they work and the login. At the end it takes the seal of how the request stands. It is made
 * like a real one (woven ribbon, steel clasp, printed lines under a laminate) and hangs like one: it can be pulled.
 */
export function Cracha({ company, logo, name, place, login, picture, state, centred = false, sways = false, className }: {
  company: string; logo: string | null; name: string; place: string; login: string | null; picture: string | null; state: CrachaState;
  /** Hangs in the middle of the height it is given, the strap as long as it takes. */
  centred?: boolean;
  /** Moves a little by itself, while it waits. */
  sways?: boolean; className?: string;
}) {
  const strip = strips[state];
  const { body, card, light, push, hands } = useSwing();
  const celebrating = useCelebration(state, push);

  return (
    <div className={cn('flex w-full flex-col items-center', centred && 'h-full', className)}>
      <div className={cn('flex w-full origin-top flex-col items-center', centred && 'flex-auto', sways && 'motion-safe:animate-sway')}>
        <div className={cn('relative flex w-full origin-top flex-col items-center', centred && 'min-h-0 flex-1')} ref={body}>
          <Strap centred={centred} />

          <div className="relative z-10 -mt-5.5 w-full max-w-74 shrink-0 touch-pan-y select-none" {...hands}>
            <div aria-label={`Crachá: ${[name, place, login ? `login ${login}` : '', strip.text].filter(Boolean).join(', ')}`}
              className="relative overflow-hidden rounded-[28px] bg-white text-center text-ink shadow-[0_30px_60px_-22px_rgb(0_0_0/70%),0_2px_5px_rgb(0_0_0/25%)]" ref={card} role="img">
              <div className={cn('relative grid justify-items-center gap-2.5 px-5 pt-4.5 pb-18 text-white', cardBand)}>
                <span aria-hidden="true" className="absolute inset-0 opacity-[0.16]" style={guillocheOnColor} />
                <span aria-hidden="true" className="relative block h-2.5 w-14 rounded-full bg-moss-815/85 shadow-[inset_0_2px_3px_rgb(0_0_0/75%),0_1px_0_rgb(255_255_255/24%)]" />
                {logo && <span className="relative mt-0.5 flex h-12 min-w-12 items-center justify-center rounded-xl bg-white px-1.5 shadow-[0_2px_6px_-1px_rgb(0_0_0/35%)]"><img alt="" className="block h-9 w-auto max-w-40 object-contain" draggable={false} src={logo} /></span>}
                <span className="relative line-clamp-2 text-base leading-snug font-semibold wrap-anywhere" data-no-translate>{company}</span>
              </div>
              <div className="relative">
                <span aria-hidden="true" className="absolute inset-0 opacity-[0.06]" style={guillocheOnWhite} />
                <div className="relative -mt-14 grid justify-items-center px-5 pb-5">
                  <Portrait approved={state === 'approved'} celebrating={celebrating} picture={picture} />
                  <Holder login={login} name={name} place={place} />
                </div>
              </div>
              {/* the strip turns over like a plate when what it says changes */}
              <div className="perspective-[600px]">
                <div className={cn('relative flex min-h-12 origin-top items-center justify-center gap-2 px-4 py-2.5 text-base leading-tight font-bold [&_svg]:size-5 [&_svg]:shrink-0', strip.look, celebrating && 'motion-safe:animate-flap')} key={state}>
                  {strip.icon}{strip.text}
                </div>
              </div>
              {/* the laminate over it all: the light of the room, the light that follows the hand, and a gleam that passes */}
              <span aria-hidden="true" className="pointer-events-none absolute inset-0 rounded-[28px] shadow-[inset_0_1px_0_rgb(255_255_255/45%),inset_0_0_0_1px_rgb(255_255_255/12%)]" style={laminate} />
              <span aria-hidden="true" className="pointer-events-none absolute -inset-1/2 hidden bg-[radial-gradient(closest-side,rgb(255_255_255/14%),transparent_70%)] motion-safe:[@media(hover:hover)]:block" ref={light} />
              <span aria-hidden="true" className="pointer-events-none absolute -inset-y-1/4 left-0 hidden w-2/5 bg-[linear-gradient(90deg,transparent,rgb(255_255_255/50%),transparent)] motion-safe:block motion-safe:animate-gleam" key={`gleam-${state}`} />
            </div>
          </div>
          {celebrating && <Papers />}
        </div>
      </div>
      {centred && <span aria-hidden="true" className="block min-h-0 flex-1" />}
    </div>
  );
}

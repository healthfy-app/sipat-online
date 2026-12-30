import { motion } from 'motion/react';
import { Undo2, UsersRound } from 'lucide-react';
import { useLayoutEffect, useRef, useState, type ReactNode, type Ref } from 'react';
import { stagePlatform } from '@/branding';
import { prefersReducedMotion } from '@/games/gameKit';
import BuddyFigure from '@/learning/buddy/BuddyFigure';
import { draws3d } from '@/learning/buddy/device';
import type { Look } from '@/learning/buddy/traits/fields';
import { cn } from '@/lib/utils';
import { rise } from '@/ranking/rise';
import { Choices } from './Choices';
import { SaveBar } from './SaveBar';
import { subjects, type Subject } from './subjects';
import { SubjectTabs } from './SubjectTabs';
import { bareheaded } from './trying';
import type { useAvatar } from './useAvatar';

/** What stays in sight on a phone while the choices scroll, from side to side of the screen; not on one lying down, which has no room for it. */
const pinned = 'max-lg:-mx-4 max-lg:bg-(--rank-mid) sm:max-lg:-mx-6 max-lg:[@media(min-height:32rem)]:sticky max-lg:[@media(min-height:32rem)]:z-10';

/** A button that stands on the glass over the character, and only while it has something to do. */
function GlassButton({ icon: Icon, label, onClick, disabled = false, className }: { icon: typeof Undo2; label: string; onClick: () => void; disabled?: boolean; className?: string }) {
  return <button disabled={disabled} onClick={onClick} type="button"
    className={cn('absolute m-0 inline-flex min-h-11 cursor-pointer items-center justify-center gap-2 rounded-full border-0 bg-white/16 px-4 font-display text-[0.9375rem] font-bold text-white ring-1 ring-white/18 backdrop-blur-xs transition-[background-color,opacity,transform] duration-150 ring-inset',
      'hover:bg-white/26 focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-(--rank-tint) active:scale-[0.96] disabled:pointer-events-none disabled:opacity-0', className)}>
    <Icon aria-hidden="true" className="size-5 shrink-0" />{label}
  </button>;
}

/**
 * Where the person changes what they want of their character: one subject at a time, and each thing to choose is seen on
 * themselves. What they choose shows at once on the character, which stays in sight.
 */
export function Workshop({ avatar, brandColor, live3d, onSwap }: {
  avatar: ReturnType<typeof useAvatar>; brandColor?: string | null; live3d: boolean;
  /** back to the characters already made */
  onSwap: () => void;
}) {
  const { look, busy, note, changed, canUndo, change, undo, save } = avatar;
  const reduced = prefersReducedMotion();
  const [subject, setSubject] = useState(subjects[0]);
  // where there is room, the whole person, dressed for work, until they start to choose; anywhere, when they are done
  const [whole, setWhole] = useState(() => window.matchMedia('(min-width: 64rem)').matches);
  const [cheers, setCheers] = useState(0);
  const [platform] = useState(() => stagePlatform(brandColor));
  const list = useRef<HTMLDivElement>(null);
  const near = !whole && !subject.whole;
  const shown = near ? bareheaded(look) : look;
  const following = subjects.at(subjects.indexOf(subject) + 1);

  // another subject starts from its beginning, wherever the page was
  useLayoutEffect(() => {
    const box = list.current;
    if (box && box.getBoundingClientRect().top < Number.parseFloat(getComputedStyle(box).scrollMarginTop)) box.scrollIntoView();
  }, [subject]);

  const open = (next: Subject) => { setSubject(next); setWhole(false); };
  const choose = (next: Look) => {
    setWhole(false);
    // the hard hat was only taken off to see better: it is still theirs
    change(near ? { ...next, hat: look.hat } : next);
  };
  const keep = async () => { if (await save()) { setWhole(true); setCheers(count => count + 1); } };
  const panel = (children: ReactNode, className?: string, ref?: Ref<HTMLDivElement>) => <motion.div className={cn('min-w-0', className)} ref={ref} variants={rise}>{children}</motion.div>;

  return <div className="mt-3 flex flex-col [--figure:clamp(11rem,34svh,21rem)] max-lg:min-h-[calc(100dvh-5.25rem)] lg:mt-6 lg:grid lg:grid-cols-[minmax(0,30rem)_minmax(0,1fr)] lg:gap-10">
    <motion.div animate="shown" className="grid grid-cols-[minmax(0,1fr)] content-start gap-6 max-lg:contents" initial={reduced ? false : 'hidden'} transition={{ staggerChildren: 0.07 }}>
      {panel(<>
        <h1 className="m-0 font-display text-[2.5rem] leading-[1.04] font-bold tracking-[-0.02em] text-balance text-white">Monte o seu avatar</h1>
        <p className="m-0 mt-2 text-lg leading-snug text-white/85">Toque no que quer mudar. Depois, toque em Salvar.</p>
      </>, 'max-lg:sr-only')}
      {panel(<SubjectTabs onOpen={open} open={subject} />,
        cn(pinned, 'max-lg:top-(--figure) max-lg:order-2 max-lg:rounded-b-[1.75rem] max-lg:px-3 max-lg:pt-1 max-lg:pb-3 max-lg:shadow-[0_20px_28px_-20px_rgb(0_0_0/80%)] sm:max-lg:px-6'))}
      {panel(<Choices key={subject.id} look={shown} onChange={choose} subject={subject} />, 'max-lg:order-3 max-lg:grow max-lg:scroll-mt-[calc(var(--figure)+6rem)] max-lg:py-6 lg:scroll-mt-32 [overflow-anchor:none]', list)}
    </motion.div>

    {/* the character stays in sight: beside the choices on a computer, over them on a phone */}
    <section aria-label="Seu avatar" className="min-w-0 max-lg:contents lg:sticky lg:top-6 lg:self-start lg:overflow-hidden lg:rounded-[2rem] lg:bg-white/6 lg:ring-1 lg:ring-white/12 lg:ring-inset">
      <div className={cn(pinned, 'relative max-lg:top-0 max-lg:order-1 max-lg:h-(--figure) lg:h-[clamp(20rem,calc(100dvh-14rem),44rem)]',
        // where it meets the top of the page, no edge is seen
        'max-lg:before:absolute max-lg:before:inset-x-0 max-lg:before:bottom-full max-lg:before:h-5 max-lg:before:bg-linear-to-t max-lg:before:from-(--rank-mid) max-lg:before:to-transparent')}>
        <div aria-hidden="true" className="pointer-events-none absolute inset-0 bg-[radial-gradient(62%_42%_at_50%_42%,var(--rank-glow)_0%,transparent_100%)] opacity-80" />
        <BuddyFigure cheers={cheers} className="absolute inset-0" framing={near ? 'face' : 'body'} live={live3d} look={shown} platform={platform} sits={false} turn={whole ? 0 : subject.turn}>
          <p className="absolute inset-0 m-0 grid place-items-center px-8 text-center text-base text-white/80">
            {draws3d() ? 'O avatar não carregou. Confira a internet e abra a página de novo.' : 'Este aparelho não mostra o avatar em 3D.'}
          </p>
        </BuddyFigure>
        <GlassButton className="top-3 left-3 sm:top-4 sm:left-4" icon={UsersRound} label="Trocar avatar" onClick={onSwap} />
        <GlassButton className="top-3 right-3 sm:top-4 sm:right-4" disabled={!canUndo} icon={Undo2} label="Desfazer" onClick={undo} />
      </div>
      <SaveBar busy={busy} changed={changed} className={cn(pinned, 'border-t border-white/10 max-lg:bottom-0 max-lg:order-4 max-lg:pb-[max(0.75rem,env(safe-area-inset-bottom))]')}
        note={note} onNext={following && (() => open(following))} onSave={() => void keep()} />
    </section>
  </div>;
}

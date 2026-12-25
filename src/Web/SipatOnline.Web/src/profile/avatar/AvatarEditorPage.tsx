import { MotionConfig, motion } from 'motion/react';
import { Dices, RefreshCw, Undo2, UserRound } from 'lucide-react';
import { useRef, useState, type ReactNode, type Ref } from 'react';
import { useLocation } from 'react-router-dom';
import { stagePlatform } from '@/branding';
import { prefersReducedMotion } from '@/games/gameKit';
import BuddyFigure from '@/learning/buddy/BuddyFigure';
import { draws3d } from '@/learning/buddy/device';
import { randomLook } from '@/learning/buddy/randomLook';
import type { Look } from '@/learning/buddy/traits/fields';
import { cn } from '@/lib/utils';
import { rise } from '@/ranking/rise';
import { ActionButton, Eyebrow, Stage } from '@/ranking/Stage';
import { Choices } from './Choices';
import { SaveBar } from './SaveBar';
import { subjects, type Subject } from './subjects';
import { SubjectTabs } from './SubjectTabs';
import { bareheaded } from './trying';
import { useAvatar } from './useAvatar';

/** What stays in sight on a phone while the choices scroll, from side to side of the screen; not on one lying down, which has no room for it. */
const pinned = 'max-lg:-mx-4 max-lg:bg-(--rank-mid) sm:max-lg:-mx-6 max-lg:[@media(min-height:32rem)]:sticky max-lg:[@media(min-height:32rem)]:z-10';

/** A button that stands on the glass over the character. */
function GlassButton({ icon: Icon, label, onClick, disabled = false }: { icon: typeof Dices; label: string; onClick: () => void; disabled?: boolean }) {
  return <button aria-label={label} disabled={disabled} onClick={onClick} title={label} type="button"
    className="m-0 inline-flex size-11 cursor-pointer items-center justify-center gap-2 rounded-full border-0 bg-white/14 p-0 font-display text-[0.9375rem] font-bold text-white ring-1 ring-white/16 transition-[background-color,opacity,transform] duration-150 ring-inset hover:bg-white/24 focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-(--rank-tint) active:scale-[0.96] disabled:cursor-default disabled:opacity-40 disabled:hover:bg-white/14 disabled:active:scale-100 sm:w-auto sm:px-4">
    <Icon aria-hidden="true" className="size-4.5 shrink-0" /><span className="max-sm:sr-only">{label}</span>
  </button>;
}

/**
 * Where a person makes the character that stands for them in the games ranking: on the same stage as the ranking, in the
 * company's colours. What they choose shows at once on the character, which stays in sight; each thing to choose is
 * seen on the person themselves. It is kept on their account, so it is the same on any phone or computer.
 */
export default function AvatarEditorPage({ tenantName, tenantLogo, brandColor, live3d = false }: {
  tenantName: string; tenantLogo?: string | null; brandColor?: string | null;
  /** The company has the 3D character on: it moves. */
  live3d?: boolean;
}) {
  const from = (useLocation().state as { from?: string } | null)?.from;
  const back = from === '/perfil' ? { to: '/perfil', label: 'Meu perfil' } : { to: '/learning/ranking', label: 'Ranking dos jogos' };
  const reduced = prefersReducedMotion();
  const { look, opened, failure, busy, note, changed, canUndo, change, undo, retry, save } = useAvatar();
  const [subject, setSubject] = useState(subjects[0]);
  // the whole person, dressed for work, until they start to choose, and again when they are done
  const [whole, setWhole] = useState(true);
  const [cheers, setCheers] = useState(0);
  const [platform] = useState(() => stagePlatform(brandColor));
  const list = useRef<HTMLDivElement>(null);
  const near = !whole && !subject.whole;
  const shown = near ? bareheaded(look) : look;

  const open = (next: Subject) => {
    setSubject(next);
    setWhole(false);
    // on a phone the list goes under what is pinned over it: another subject starts from its beginning
    const box = list.current;
    if (box && box.getBoundingClientRect().top < Number.parseFloat(getComputedStyle(box).scrollMarginTop)) box.scrollIntoView();
  };
  const choose = (next: Look) => {
    setWhole(false);
    // the hard hat was only taken off to see better: it is still theirs
    change(near ? { ...next, hat: look.hat } : next);
  };
  const keep = async () => { if (await save()) { setWhole(true); setCheers(count => count + 1); } };
  const panel = (children: ReactNode, className?: string, ref?: Ref<HTMLDivElement>) => <motion.div className={cn('min-w-0', className)} ref={ref} variants={rise}>{children}</motion.div>;

  return <MotionConfig reducedMotion="user">
    <Stage back={back} brandColor={brandColor} pinned tenantLogo={tenantLogo} tenantName={tenantName}>
      <div className="mt-3 flex flex-col [--figure:clamp(11rem,36svh,22rem)] max-lg:min-h-[calc(100dvh-5.25rem)] lg:mt-6 lg:grid lg:grid-cols-[minmax(0,27rem)_minmax(0,1fr)] lg:gap-10">
        <motion.div animate="shown" className="grid grid-cols-[minmax(0,1fr)] content-start gap-5 max-lg:contents" initial={reduced ? false : 'hidden'} transition={{ staggerChildren: 0.07 }}>
          {panel(<div className="grid justify-items-start gap-2">
            <Eyebrow icon={UserRound} named>{tenantName}</Eyebrow>
            <h1 className="m-0 font-display text-[clamp(1.75rem,6vw,2.5rem)] leading-[1.04] font-bold tracking-[-0.02em] text-balance text-white">Editar avatar</h1>
            <p className="m-0 max-w-prose text-[1.0625rem] leading-snug text-white/75 max-sm:text-base">Monte quem representa você no ranking dos jogos.</p>
          </div>, 'max-lg:order-1 max-lg:pb-5')}

          {failure && panel(<div className="grid justify-items-start gap-3 rounded-3xl bg-white/8 p-5 ring-1 ring-white/14 ring-inset" role="alert">
            <p className="m-0 text-[0.9375rem] text-white/85">Não foi possível abrir o seu avatar. {failure}</p>
            <ActionButton onClick={retry}><RefreshCw aria-hidden="true" className="size-4" />Tentar de novo</ActionButton>
          </div>, 'max-lg:order-1')}

          {opened && <>
            {panel(<SubjectTabs onOpen={open} open={subject} />,
              cn(pinned, 'max-lg:top-(--figure) max-lg:order-3 max-lg:rounded-b-[1.75rem] max-lg:px-4 max-lg:pb-3 max-lg:shadow-[0_20px_28px_-20px_rgb(0_0_0/80%)] sm:max-lg:px-6'))}
            {panel(<Choices look={shown} onChange={choose} subject={subject} />, 'max-lg:order-4 max-lg:grow max-lg:scroll-mt-[calc(var(--figure)+3.75rem)] max-lg:py-5', list)}
          </>}
        </motion.div>

        {/* the character stays in sight: beside the choices on a computer, over them on a phone */}
        <section aria-label="Seu avatar" className="min-w-0 max-lg:contents lg:sticky lg:top-6 lg:self-start lg:overflow-hidden lg:rounded-[2rem] lg:bg-white/6 lg:ring-1 lg:ring-white/12 lg:ring-inset">
          <div className={cn(pinned, 'relative max-lg:top-0 max-lg:order-2 max-lg:h-(--figure) lg:h-[clamp(20rem,calc(100dvh-13rem),44rem)]',
            // where it meets the title over it, no edge is seen
            'max-lg:before:absolute max-lg:before:inset-x-0 max-lg:before:bottom-full max-lg:before:h-5 max-lg:before:bg-linear-to-t max-lg:before:from-(--rank-mid) max-lg:before:to-transparent')}>
            <div aria-hidden="true" className="pointer-events-none absolute inset-0 bg-[radial-gradient(62%_42%_at_50%_42%,var(--rank-glow)_0%,transparent_100%)] opacity-80" />
            {opened && <BuddyFigure cheers={cheers} className="absolute inset-0" framing={near ? 'face' : 'body'} live={live3d} look={shown} platform={platform} turn={whole ? 0 : subject.turn}>
              <p className="absolute inset-0 m-0 grid place-items-center px-8 text-center text-[0.9375rem] text-white/75">
                {draws3d() ? 'O personagem não carregou. Confira a internet e abra a página de novo.' : 'Este aparelho não mostra o personagem em 3D.'}
              </p>
            </BuddyFigure>}
            {opened && <div className="absolute top-3 right-3 flex gap-2 max-sm:flex-col sm:top-4 sm:right-4">
              <GlassButton icon={Dices} label="Sortear" onClick={() => choose(randomLook(look))} />
              <GlassButton disabled={!canUndo} icon={Undo2} label="Desfazer" onClick={undo} />
            </div>}
          </div>
          {opened && <SaveBar busy={busy} changed={changed} className={cn(pinned, 'border-t border-white/10 max-lg:bottom-0 max-lg:order-5 max-lg:pb-[max(0.75rem,env(safe-area-inset-bottom))]')} note={note} onSave={() => void keep()} />}
        </section>
      </div>
    </Stage>
  </MotionConfig>;
}

import { motion } from 'motion/react';
import { Camera, ChevronRight, Play, Trophy } from 'lucide-react';
import type { GameModule } from '@/api';
import { Sparkle } from '@/components/ui/sparkle';
import { cn } from '@/lib/utils';
import type { CameraUse } from './camera/cameraUses';
import { prefersReducedMotion } from './gameKit';
import { LevelBadge, levelOf, levelRule } from './difficulty';
import { gameLooks, howToOf } from './gameTypes';
import { play } from './sound';
import { pop, rise, stageButton } from './stageLooks';

export function GameIntro({ module, camera, onStart, onCamera, ranked = false }: {
  module: GameModule; onStart: () => void;
  /** How it is played with the camera, where it can be. */
  camera: CameraUse | undefined; onCamera: () => void;
  /** The points of this game go to the company's ranking. */
  ranked?: boolean;
}) {
  const look = gameLooks[module.gameType];
  const Icon = look.icon;
  return <motion.div animate="shown" className="my-auto grid justify-items-center gap-4 px-5 pt-1 pb-6 text-center @lg:gap-5 @lg:px-10 @lg:pt-2 @lg:pb-8"
    initial={prefersReducedMotion() ? false : 'hidden'} transition={{ staggerChildren: 0.08 }}>
    <motion.span aria-hidden="true" className="relative grid size-16 place-items-center rounded-full bg-signal text-forest-deep shadow-[0_18px_40px_-14px_--alpha(var(--color-signal)/65%)] @lg:size-20" variants={pop}>
      <Icon className="size-8 @lg:size-9" strokeWidth={1.75} />
      <Sparkle className="absolute -top-1.5 -right-2.5 size-3.5 text-signal opacity-0 motion-safe:animate-twinkle" />
      <Sparkle className="absolute bottom-1 -left-4 size-2.5 text-white opacity-0 motion-safe:animate-twinkle [animation-delay:1100ms]" />
    </motion.span>
    <motion.div className="grid justify-items-center gap-1.5" variants={rise}>
      <p className="m-0 text-sm text-white/70">Jogo opcional: se preferir, toque em Pular.</p>
      <p className="m-0 font-display text-3xl leading-tight font-bold tracking-tight text-white">{look.label}</p>
      <div className="mt-1 flex flex-wrap justify-center gap-1.5">
        <LevelBadge level={levelOf(module)} />
        {ranked && <p className="m-0 inline-flex items-center gap-1.5 rounded-full bg-signal/15 px-3 py-1 text-sm font-bold text-signal ring-1 ring-signal/40 ring-inset">
          <Trophy aria-hidden="true" className="size-4" />Vale pontos no ranking
        </p>}
      </div>
    </motion.div>
    <motion.ol className="m-0 grid w-full max-w-md list-none gap-2 p-0 text-left" variants={rise}>
      {[...howToOf(module), ...(levelRule(module.gameType, levelOf(module)) ? [levelRule(module.gameType, levelOf(module))!] : [])].map((step, index) => <li className="flex items-start gap-3 rounded-2xl bg-white/8 px-3.5 py-3 text-[0.9375rem] leading-snug text-white/90 ring-1 ring-white/10 ring-inset" key={step}>
        <span aria-hidden="true" className="grid size-6 shrink-0 place-items-center rounded-full bg-mint font-display text-xs font-bold text-forest-deep">{index + 1}</span>
        <span className="pt-px">{step}</span>
      </li>)}
    </motion.ol>
    <motion.div variants={rise}>
      <button autoFocus className={cn(stageButton.gold, 'min-w-48')} onClick={() => { play('tap'); onStart(); }} type="button"><Play aria-hidden="true" className="size-4" fill="currentColor" />Começar</button>
    </motion.div>
    {/* how it works and what happens to the picture is told on the way, before the camera is asked for */}
    {camera && <motion.button className="m-0 flex w-full max-w-md cursor-pointer items-center gap-3 rounded-2xl border-0 bg-mint/15 px-3.5 py-3 text-left text-white ring-1 ring-mint/45 transition-[background-color,scale] duration-150 ease-out ring-inset hover:bg-mint/25 active:scale-[0.98] focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-signal"
      onClick={() => { play('tap'); onCamera(); }} type="button" variants={rise}>
      <span aria-hidden="true" className="grid size-11 shrink-0 place-items-center rounded-full bg-mint text-forest-deep"><Camera className="size-5" /></span>
      <span className="grid flex-1 gap-0.5">
        <strong className="font-display text-base leading-tight font-bold">Jogar com a câmera</strong>
        <span className="text-[0.9375rem] leading-snug text-white/90">{camera.offer}</span>
      </span>
      <ChevronRight aria-hidden="true" className="size-5 shrink-0 text-mint" />
    </motion.button>}
  </motion.div>;
}

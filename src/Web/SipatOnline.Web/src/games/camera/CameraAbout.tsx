import { motion } from 'motion/react';
import { Camera, Pointer, ShieldCheck, Trophy, Wifi } from 'lucide-react';
import { cn } from '@/lib/utils';
import { prefersReducedMotion } from '../gameKit';
import { rise, stageButton } from '../stageLooks';
import type { CameraUse } from './cameraUses';
import { GestureDrawing } from './GestureDrawing';
import { cameraDownload } from './support';

const meaning = { plain: 'bg-signal text-forest-deep', good: 'bg-mint text-forest-deep', bad: 'bg-coral-162 text-forest-deep' } as const;

/**
 * Before the camera is asked for: how the game is played with it, drawn and in a few words, and what happens to the
 * picture. The browser's own question comes only after somebody chose to go on, knowing what it is for.
 */
export function CameraAbout({ use, onGo, onWithout }: { use: CameraUse; onGo: () => void; onWithout: () => void }) {
  const said = [
    { icon: ShieldCheck, text: 'A imagem não sai do seu aparelho: ninguém vê e nada é gravado.' },
    { icon: Wifi, text: `Na primeira vez, usa ${cameraDownload[use.tracker]} MB de internet.` },
    { icon: Trophy, text: 'Os pontos são os mesmos de quem joga tocando na tela.' },
  ];
  return <motion.div animate="shown" className="my-auto grid justify-items-center gap-4 px-5 pt-1 pb-6 text-center @lg:gap-5 @lg:px-10 @lg:pb-7"
    initial={prefersReducedMotion() ? false : 'hidden'} transition={{ staggerChildren: 0.07 }}>
    <motion.ul aria-hidden="true" className="m-0 flex list-none items-end justify-center gap-4 rounded-3xl bg-white/8 px-5 pt-5 pb-4 ring-1 ring-white/12 ring-inset @lg:gap-7 @lg:px-8" variants={rise}>
      {use.shown.map(({ gesture, means, tone }) => <li className="grid justify-items-center gap-2" key={gesture}>
        {/* on a short screen the drawing gives way, so that both buttons are still in sight */}
        <GestureDrawing className={cn('text-white', use.shown.length > 2 ? 'h-[4.5rem] @lg:h-24' : 'h-[clamp(4.5rem,calc(50dvh-17rem),6rem)]')} shows={gesture} />
        <span className={cn('grid min-h-7 min-w-7 place-items-center rounded-full px-2.5 font-display text-sm font-bold', meaning[tone ?? 'plain'])}>{means}</span>
      </li>)}
    </motion.ul>
    <motion.div className="grid gap-1.5" variants={rise}>
      <p className="m-0 font-display text-2xl leading-tight font-bold text-balance text-white">{use.offer}</p>
      <p className="m-0 max-w-md text-base leading-snug text-balance text-white/85">{use.how}</p>
    </motion.div>
    <motion.ul className="m-0 grid w-full max-w-md list-none gap-2.5 p-0 text-left" variants={rise}>
      {said.map(({ icon: Icon, text }) => <li className="flex items-start gap-3 text-[0.9375rem] leading-snug text-white/85" key={text}>
        <Icon aria-hidden="true" className="mt-0.5 size-5 shrink-0 text-mint" /><span>{text}</span>
      </li>)}
    </motion.ul>
    <motion.div className="grid w-full max-w-md gap-2.5" variants={rise}>
      <button autoFocus className={stageButton.gold} onClick={onGo} type="button"><Camera aria-hidden="true" className="size-5" />Ligar a câmera</button>
      <button className={stageButton.quiet} onClick={onWithout} type="button"><Pointer aria-hidden="true" className="size-5" />Jogar sem a câmera</button>
    </motion.div>
  </motion.div>;
}

import { motion } from 'motion/react';
import { ArrowLeft, Dices, UserRound } from 'lucide-react';
import { useState } from 'react';
import { prefersReducedMotion } from '@/games/gameKit';
import { chosen } from '@/learning/buddy/assembly';
import { BuddyPicture } from '@/learning/buddy/BuddyPicture';
import { randomLook } from '@/learning/buddy/randomLook';
import { readyLooks } from '@/learning/buddy/readyLooks';
import { bust } from '@/learning/buddy/shots';
import { fields, type Look } from '@/learning/buddy/traits/fields';
import { cn } from '@/lib/utils';
import { rise } from '@/ranking/rise';
import { Eyebrow } from '@/ranking/Stage';
import { bigButton } from './bigButton';

/** One of the characters already made; where the device does not draw it, what its hair is like. */
function ReadyOne({ look, name, onPick }: { look: Look; name: string; onPick: () => void }) {
  const [drawn, setDrawn] = useState(true);
  return <button aria-label={name} onClick={onPick} type="button"
    className={cn('group relative m-0 aspect-[5/6] w-full cursor-pointer overflow-hidden rounded-3xl border-0 bg-white/10 p-0 text-white ring-1 ring-white/14 transition-[background-color,box-shadow,transform] duration-200 ring-inset',
      'hover:bg-white/18 hover:ring-white/40 active:scale-[0.97] focus-visible:outline-3 focus-visible:outline-offset-3 focus-visible:outline-(--rank-tint)')}>
    <span aria-hidden="true" className="absolute inset-0 bg-[radial-gradient(70%_50%_at_50%_38%,var(--rank-glow)_0%,transparent_100%)]" />
    {drawn ? <BuddyPicture className="relative transition-transform duration-200 group-hover:scale-[1.04]" look={look} onFail={() => setDrawn(false)} shot={bust} />
      : <span className="relative grid h-full place-items-center px-2 text-center text-base font-bold">{name}</span>}
  </button>;
}

/** Where it starts: characters already made. Touching one is enough to have a character; what is not like the person is changed after. */
export function ReadyOnes({ tenantName, mine, onPick, onBack }: {
  tenantName: string;
  /** the character of who already has one, and came to change it for another */
  mine: Look | null;
  onPick: (look: Look) => void;
  onBack: () => void;
}) {
  const reduced = prefersReducedMotion();
  return <motion.div animate="shown" className="mt-3 grid gap-5 max-lg:pb-8 lg:mt-6 lg:gap-7" initial={reduced ? false : 'hidden'} transition={{ staggerChildren: 0.07 }}>
    <motion.div className="grid justify-items-start gap-2" variants={rise}>
      <Eyebrow icon={UserRound} named>{tenantName}</Eyebrow>
      <h1 className="m-0 font-display text-[clamp(1.75rem,6vw,2.75rem)] leading-[1.06] font-bold tracking-[-0.02em] text-balance text-white">Escolha o seu avatar</h1>
      <p className="m-0 text-lg leading-snug text-white/85">Toque no mais parecido com você. Depois você muda o que quiser.</p>
    </motion.div>
    <motion.div className="grid grid-cols-3 gap-2.5 sm:grid-cols-4 sm:gap-4 lg:grid-cols-6" variants={rise}>
      {readyLooks.map((look, at) => <ReadyOne key={at} look={look} name={`Avatar ${at + 1}: ${chosen(fields.hair, look.hair).label}`} onPick={() => onPick(look)} />)}
    </motion.div>
    <motion.div className="flex flex-wrap gap-3 max-sm:grid" variants={rise}>
      {mine && <button className={bigButton()} onClick={onBack} type="button"><ArrowLeft aria-hidden="true" className="size-5" />Ficar com o meu</button>}
      <button className={bigButton(true)} onClick={() => onPick(randomLook(mine ?? readyLooks[0]))} type="button"><Dices aria-hidden="true" className="size-5" />Sortear um avatar</button>
    </motion.div>
  </motion.div>;
}

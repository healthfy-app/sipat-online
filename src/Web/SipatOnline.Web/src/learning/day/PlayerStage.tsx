import type { ReactNode } from 'react';
import { cn } from '@/lib/utils';

/** The black frame the video of the day plays in. */
export function PlayerFrame({ children }: { children: ReactNode }) {
  // filling the screen, the frame lets the player out, and so does the page around it
  // on a phone the video comes first, from edge to edge, and its name under it
  return <div className="relative grid aspect-video max-w-full max-[641px]:order-first max-[641px]:mx-[-0.75rem] max-[641px]:w-[calc(100%+1.5rem)] max-[641px]:max-w-none max-[641px]:rounded-none max-[641px]:shadow-none min-w-0 w-full min-h-0 grid-cols-[minmax(0,1fr)] place-items-center overflow-hidden rounded-[16px] border-0 bg-black shadow-[0_0_0_1px_rgb(255_255_255/8%),0_18px_40px_-20px_rgb(0_0_0/70%)] [.sipat-player-filling_&]:animate-none! [.sipat-player-filling_&]:overflow-visible [.sipat-player-filling_#app-content:has(&)]:[container-type:normal]!" data-day-player>
    {children}
  </div>;
}

/** Why there is no video in the frame, or that it is on its way. */
export function PlayerState({ icon, title, text, live = true, children }: {
  icon: string; title: string; text: string;
  /** Off where the message is the whole video of an extra, which is not announced again. */
  live?: boolean; children?: ReactNode;
}) {
  return <div aria-live={live ? 'polite' : undefined} className="grid w-[min(100%,31.25rem)] justify-items-center gap-3 p-[2.125rem] text-center text-white max-[480px]:gap-2 max-[480px]:p-3" role={icon === '!' ? 'alert' : 'status'}>
    {/* the frame of a phone is ~190px tall: with a button to press, the button takes the place of the drawing */}
    <span aria-hidden="true" className={cn('grid size-12 place-items-center rounded-full border border-solid border-white/20 bg-white/6 text-moss-79', children && 'max-[480px]:hidden')}>{icon}</span>
    <h2 className="m-0 mt-[2px] text-[1.12rem] tracking-[-0.025em]">{title}</h2>
    <p className="m-0 mb-1 text-[0.84rem] leading-[1.55] text-white/72">{text}</p>
    {children}
  </div>;
}

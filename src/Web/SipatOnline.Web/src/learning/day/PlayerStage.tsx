import type { ReactNode } from 'react';

/** The black frame the video of the day plays in. */
export function PlayerFrame({ children }: { children: ReactNode }) {
  // filling the screen, the frame lets the player out, and so does the page around it
  return <div className="relative grid aspect-video max-w-full min-w-0 w-full min-h-0 grid-cols-[minmax(0,1fr)] place-items-center overflow-hidden rounded-[16px] border-0 bg-black shadow-[0_0_0_1px_rgb(255_255_255/8%),0_18px_40px_-20px_rgb(0_0_0/70%)] [.sipat-player-filling_&]:animate-none! [.sipat-player-filling_&]:overflow-visible [.sipat-player-filling_.portal-content:has(&)]:[container-type:normal]!" data-day-player>
    {children}
  </div>;
}

/** Why there is no video in the frame, or that it is on its way. */
export function PlayerState({ icon, title, text, live = true, children }: {
  icon: string; title: string; text: string;
  /** Off where the message is the whole video of an extra, which is not announced again. */
  live?: boolean; children?: ReactNode;
}) {
  return <div aria-live={live ? 'polite' : undefined} className="grid w-[min(100%,31.25rem)] justify-items-center gap-3 p-[2.125rem] text-center text-white" role={icon === '!' ? 'alert' : 'status'}>
    <span aria-hidden="true" className="grid size-12 place-items-center rounded-full border border-solid border-white/20 bg-white/6 text-[var(--on-muted)]">{icon}</span>
    <h2 className="m-0 mt-[2px] text-[1.12rem] tracking-[-0.025em]">{title}</h2>
    <p className="m-0 mb-1 text-[0.84rem] leading-[1.55] text-white/72">{text}</p>
    {children}
  </div>;
}

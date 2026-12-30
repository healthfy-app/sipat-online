/*
 * The day of the SIPAT: where the participant watches. A dark stage holds the video and what moves it forward; a quiet
 * rail on the side lists the videos of the day. One accent (the SIPAT yellow) marks what comes next, a check (never
 * colour alone) marks what is done, and motion only happens when something changes. These are the parts of the page
 * that the participant's day and the preview of a training share.
 */
import { cn } from '@/lib/utils';
import { learningPage } from '../pageStyles';

export const dayPage = cn(learningPage, 'grid gap-5 max-[641px]:mt-[-0.5rem] max-[641px]:gap-2.5');
export const dayLayout = 'grid grid-cols-[minmax(0,1fr)_minmax(19rem,24rem)] [align-items:start] gap-5 max-[1101px]:grid-cols-[minmax(0,1fr)]';
export const dayTop = 'grid grid-cols-[auto_minmax(0,1fr)_minmax(12rem,20rem)] items-center gap-x-6 gap-y-4 motion-safe:animate-day-top max-[1101px]:grid-cols-[auto_minmax(0,1fr)] max-[641px]:gap-x-2 max-[641px]:gap-y-2';
export const dayStage = 'grid min-w-0 gap-4 rounded-[24px] p-[clamp(1rem,2vw,1.5rem)] text-white shadow-[0_24px_48px_-28px_--alpha(var(--color-forest-deep)/55%)] '
  + '[background:radial-gradient(120%_90%_at_100%_0%,color-mix(in_srgb,var(--color-forest)_86%,var(--color-white))_0%,var(--color-forest-deep)_60%)] '
  + 'motion-safe:animate-day-stage max-[641px]:mx-[-1rem] max-[641px]:my-0 max-[641px]:gap-3 max-[641px]:rounded-none max-[641px]:px-3 max-[641px]:pt-0 max-[641px]:pb-3';
export const dayRail = 'grid min-w-0 gap-4 motion-safe:animate-day-rail';
/** The link of the video of another site, under the stage: it comes with the player's own styles, which these adjust. */
export const dayOutside = '[&_.sipat-player-outside]:m-0 [&_.sipat-player-outside]:text-[0.9375rem] [&_.sipat-player-outside]:opacity-85 [&_a]:inline-block [&_a]:py-2';
/** On the day the focus ring is yellow; the "!" beats the participant's green one on every link and button. */
export const dayRing = 'focus-visible:outline-3! focus-visible:outline-offset-2! focus-visible:outline-signal! focus-visible:outline-solid';

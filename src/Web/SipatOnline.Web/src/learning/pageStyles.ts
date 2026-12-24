/** A page of the participant's trainings. Filling the screen, the player must not be trapped by an ancestor that moves. */
export const learningPage = 'mx-auto w-[min(100%,96rem)] max-w-[96rem] text-foreground motion-safe:animate-surface-arrive motion-safe:[&_.loading-state]:animate-loading-appear '
  + '[.sipat-player-filling_&]:animate-none! [.sipat-player-filling_&]:transform-none!';

// the box of what stands in the place of a page: the day on its way, or what could not be loaded
const stateBox = 'justify-items-center rounded-[0.625rem] border border-solid';
/** For a LoadingState: the panel, with a spinning ring before the mark of the brand. */
export const loadingPanel = `${stateBox} border-[var(--line)] bg-[var(--surface)] before:size-[2.25rem] before:rounded-full before:border-2 before:border-solid before:border-[var(--line)] before:border-t-[var(--green)] before:content-[''] before:animate-learner-busy`;
export const errorPanel = `${stateBox} grid gap-[0.875rem] border-[var(--danger-line)] bg-[var(--danger-soft)] px-[1.5rem] py-[clamp(2rem,7vw,4.25rem)] text-center text-[var(--danger)]`;
export const errorText = 'm-0 max-w-[29.375rem] leading-[1.6]';

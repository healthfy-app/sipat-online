/**
 * The participant's white box and its type, as classes: the same ones of "Vídeos do dia" (DayPage.css), so that what is
 * new looks like it. In the participant's area a button inherits the font of the page (styles.css): on buttons, size
 * and weight are said with !
 */
export const box = 'rounded-[20px] border border-border bg-card p-4 text-foreground sm:p-5';
/** Its title row: the name on the left, a number on the right. */
export const boxHead = 'flex items-baseline justify-between gap-3';
/** The size of the video's own title above the player (DayPage.css, .day-stage-head h2). */
export const boxTitle = 'm-0 text-[clamp(1.25rem,2vw,1.75rem)] leading-[1.2] font-extrabold tracking-[-0.015em] text-balance max-[640px]:text-lg';
/** Who wrote it: bigger and heavier than what is said, so a thread is read by its people. */
export const personName = 'text-lg leading-snug font-extrabold wrap-anywhere';
export const boxCount = 'text-sm font-bold tabular-nums text-muted-foreground';
/** A line of it: the name, and what is said under the name. */
export const itemTitle = 'text-[0.9375rem] leading-[1.3] font-bold wrap-anywhere';
export const itemMeta = 'text-[0.8125rem] leading-[1.55] font-semibold text-muted-foreground';
/** What is read in it. */
export const boxText = 'text-[0.9375rem] leading-normal font-medium';
/** A menu opens outside the participant's area, so it says the type itself. */
export const boxMenu = "font-['Plus_Jakarta_Sans',Inter,Arial,sans-serif]! [&_[data-slot=dropdown-menu-item]]:text-[0.9375rem] [&_[data-slot=dropdown-menu-item]]:font-semibold";

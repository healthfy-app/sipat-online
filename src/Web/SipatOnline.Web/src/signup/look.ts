/**
 * The signup's look, as classes: SIPAT's own forest green and signal yellow, the same in every company. Of the company
 * come its name and its logo, never its colours.
 */
export const typeface = "font-['Plus_Jakarta_Sans',Inter,Arial,sans-serif]";
/** The type of the titles of the portal comes from the page: here they follow the text. */
export const heading = 'm-0 [font-family:inherit]';

const button = [
  'm-0 inline-flex min-h-13 w-full shrink-0 cursor-pointer items-center justify-center gap-2.5 rounded-2xl border-0 px-5 py-3 text-center text-[1.0625rem] leading-tight font-bold no-underline select-none',
  'transition-[background-color,transform,opacity] duration-150 ease-out active:scale-[0.985] disabled:cursor-default disabled:opacity-60',
  'focus-visible:outline-3 focus-visible:outline-offset-3 [&_svg]:size-5 [&_svg]:shrink-0',
].join(' ');
export const greenButton = `${button} bg-[#14694b] text-white hover:bg-[#105a40] focus-visible:outline-[#14694b]`;
export const yellowButton = `${button} bg-signal text-forest-deep hover:bg-[#ffdb86] focus-visible:outline-signal`;
/** Two side by side under the picture. */
export const outlineButton = `${button} border! border-[#b7c9be]! bg-white text-[#0e2a22] font-semibold! text-base! hover:border-[#14694b]! hover:bg-[#f2f8f5] focus-visible:outline-[#14694b]`;
export const quietButton = [
  'm-0 inline-flex min-h-11 cursor-pointer items-center justify-center gap-2 rounded-xl border-0 bg-transparent px-3 text-base leading-tight font-medium no-underline underline-offset-4 hover:underline',
  'focus-visible:outline-3 focus-visible:outline-offset-1 [&_svg]:size-4.5',
].join(' ');
export const quietOnWhite = `${quietButton} text-[#52635b] focus-visible:outline-[#14694b]`;
export const quietOnGreen = `${quietButton} text-[#cfe3d8] focus-visible:outline-signal`;

export const field = [
  'm-0 h-14 w-full min-w-0 rounded-2xl border border-[#b7c9be] bg-white px-4 text-[1.0625rem] text-[#0e2a22] placeholder:text-[#5f7068]',
  'transition-[border-color,box-shadow] duration-150 focus:border-[#14694b] focus:shadow-[0_0_0_4px_rgb(20_105_75/13%)] focus:outline-none',
  'aria-invalid:border-[#b3261e] aria-invalid:shadow-[0_0_0_4px_rgb(179_38_30/10%)]',
].join(' ');
export const label = 'm-0 text-[0.9375rem] leading-snug font-bold text-[#30453d]';
export const hint = 'm-0 text-[0.9375rem] leading-snug text-[#52635b]';
export const failure = 'm-0 text-[0.9375rem] leading-snug font-semibold text-[#b3261e]';

/*
 * Phone (up to 760px): the columns would be too thin to read, so the days stack one below the other, each one a card of
 * its own (head, content, time). The board keeps its DOM: `--order` puts every cell back under its day. Fields use 16px
 * type (iOS zooms the page on focus below that) and every control is at least 44px tall.
 */
/** The columns arrive one after the other; on the phone, where the days are stacked, the cells rise instead. */
export const columnArrival = 'motion-safe:animate-builder-col motion-safe:[animation-delay:calc(var(--i,0)*45ms)]';
export const phoneCell = 'max-[760px]:order-(--order) max-[760px]:min-w-0 max-[760px]:border-r-0 max-[760px]:[animation-name:builder-col-up]!';

export const phoneField = 'max-[760px]:h-11 max-[760px]:min-h-11 max-[760px]:w-full max-[760px]:px-3 max-[760px]:text-base';

export const filled = (items: (string | null)[]) => items.filter((id): id is string => !!id);

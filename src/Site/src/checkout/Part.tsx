import type { ReactNode, Ref } from 'react';

/** A part of the page, with one matter of its own. Brought into view, it takes back the room the site leaves for a header that stays, which this page has not. */
export function Part({ ref, children }: { ref?: Ref<HTMLElement>; children: ReactNode }) {
  return <section ref={ref} className="flex min-w-0 -scroll-mt-20 flex-col gap-7 rounded-[28px] bg-surface p-6 sm:p-9">{children}</section>;
}

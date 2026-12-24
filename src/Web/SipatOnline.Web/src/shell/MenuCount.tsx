/** At the end of a line of the side menu, how many wait there; nothing when nobody does. `what` is for who hears the screen. */
export function MenuCount({ count, what }: { count: number; what: string }) {
  if (count === 0) return null;
  return (
    <span className="ml-auto inline-grid min-w-5.5 place-items-center rounded-full bg-signal px-1.5 py-1 text-[0.6875rem] leading-none font-bold tabular-nums text-on-signal">
      {count > 99 ? '99+' : count}<span className="sr-only">{` ${what}`}</span>
    </span>
  );
}

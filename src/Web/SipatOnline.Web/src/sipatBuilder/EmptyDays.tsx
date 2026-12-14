import { cn } from '@/lib/utils';

/** A short training keeps the board of a week: its days stay the size they have with five, instead of stretching. */
export const weekDays = 5;

/** The places of the days a short training does not have, so it can be seen that they are empty. They are only drawn: "+ Dia" makes a day. */
export default function EmptyDays({ from, word }: { from: number; word: string }) {
  return Array.from({ length: Math.max(0, weekDays - from) }, (_, offset) => {
    const column = from + offset + 1;
    return <div aria-hidden="true" className={cn('builder-empty-day flex flex-col gap-2 border-t-4 border-r border-t-border border-r-border bg-muted/25 px-1.5 py-2 text-muted-foreground max-[760px]:hidden')}
      key={column} style={{ gridColumn: column, gridRow: '1 / span 3' }}>
      <span className="self-start rounded-full bg-muted px-1.5 py-0.5 text-[0.625rem] font-extrabold">{word.toUpperCase()} {column}</span>
      <span className="grid min-h-24 flex-1 place-items-center rounded-[0.875rem] border border-dashed border-border text-xs">Vazio</span>
    </div>;
  });
}

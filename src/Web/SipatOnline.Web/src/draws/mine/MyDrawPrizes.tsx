import type { MyDraw } from '@/api';
import PrizePhoto from '@/draws/PrizePhoto';

/** What is being drawn, each prize with its photo. */
export function MyDrawPrizes({ prizes }: { prizes: MyDraw['prizeList'] }) {
  return (
    <div className="grid gap-2">
      <h3 className="m-0 text-sm font-semibold text-muted-foreground">Prêmios</h3>
      <ol className="m-0 grid list-none grid-cols-2 gap-2 p-0 sm:grid-cols-3">
        {prizes.map(prize => <li className="grid gap-1.5" key={prize.prize}>
          <span className="relative">
            <PrizePhoto alt={prize.name ?? `${prize.prize}º prêmio`} className="w-full rounded-xl" url={prize.photo} />
            <span className="absolute top-1.5 left-1.5 grid size-7 place-items-center rounded-full bg-signal text-xs font-bold text-forest-deep shadow">{prize.prize}º</span>
          </span>
          <span className="line-clamp-2 text-sm leading-snug font-medium" data-no-translate="name">{prize.name ?? `${prize.prize}º prêmio`}</span>
        </li>)}
      </ol>
    </div>
  );
}

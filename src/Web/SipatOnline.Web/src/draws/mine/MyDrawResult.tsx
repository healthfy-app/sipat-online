import { PartyPopper } from 'lucide-react';
import type { MyDraw } from '@/api';
import PrizePhoto from '@/draws/PrizePhoto';

/** Once the draw is out: the prize the person won, or that it was not this time. */
export function MyDrawResult({ draw }: { draw: MyDraw }) {
  if (!draw.won) {
    return (
      <p className="m-0 text-[0.9375rem]">
        {draw.inUrn ? 'Não foi desta vez. Obrigado por participar!' : 'Você não estava neste sorteio.'}
      </p>
    );
  }
  const won = draw.prizeList.find(prize => prize.prize === draw.prize);
  return (
    <div className="grid justify-items-center gap-3 rounded-xl bg-[radial-gradient(120%_120%_at_50%_0%,var(--color-sipat)_0%,var(--color-forest-deep)_70%)] px-4 py-6 text-center text-white">
      {won?.photo
        ? <PrizePhoto alt={won.name ?? `${draw.prize}º prêmio`} className="size-36 rounded-2xl shadow-[0_18px_40px_-18px_rgb(0_0_0/80%)] ring-4 ring-white/15" url={won.photo} />
        : <PartyPopper aria-hidden="true" className="size-10 text-signal" />}
      <strong className="text-xl">{draw.prizeName ? `Você ganhou: ${draw.prizeName}` : `Você ganhou o ${draw.prize}º prêmio`}</strong>
      <span className="text-sm text-white/75">Procure quem organizou a SIPAT na sua empresa para receber.</span>
    </div>
  );
}

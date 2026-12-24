import { PartyPopper, RotateCcw, ShieldCheck } from 'lucide-react';
import type { DrawLive } from '@/api';
import { cn } from '@/lib/utils';
import { Avatar } from '@/profile/Avatar';
import { cascade } from '@/ui/motion';
import { Confetti } from './Confetti';
import PrizePhoto from '@/draws/PrizePhoto';
import { prizeLabel } from '@/draws/drawWords';
import { plural } from '@/lib/format';

/**
 * Everyone who won, once the show is over (or for who arrives after it): each with their face, prize, unit and sector.
 * A participant who won sees their prize first; the show can be seen again, and the urn's code is there to check
 * against the record.
 */
export function DrawWinners({ live, celebrate, onReplay }: { live: DrawLive; celebrate: boolean; onReplay: () => void }) {
  const mine = live.mine ?? null;
  const photoOf = (prize: number) => live.prizeList.find(item => item.prize === prize)?.photo ?? null;
  const won = mine?.prize == null ? null : { prize: mine.prize, name: mine.prizeName, photo: photoOf(mine.prize) };

  return <div className="grid w-full justify-items-center gap-7 sm:gap-9">
    <Confetti burst={celebrate ? 1 : 0} pieces={won ? 160 : 110} />

    {won && <section className="grid w-full max-w-xl justify-items-center gap-3 rounded-[1.75rem] bg-signal px-5 py-6 text-center text-forest-deep shadow-[0_30px_60px_-30px_rgb(0_0_0/80%)] motion-safe:animate-rise-in">
      {won.photo
        ? <PrizePhoto alt={won.name ?? `${won.prize}º prêmio`} className="size-32 rounded-2xl shadow-[0_18px_40px_-18px_rgb(0_0_0/70%)] ring-4 ring-white/60" url={won.photo} />
        : <PartyPopper aria-hidden="true" className="size-10" />}
      <strong className="font-display text-[clamp(1.5rem,5vw,2rem)] leading-tight font-bold text-balance">
        {won.name ? `Parabéns, você ganhou: ${won.name}` : `Parabéns, você ganhou o ${won.prize}º prêmio`}
      </strong>
      <span className="text-[0.9375rem] font-medium opacity-80">Procure quem organizou a SIPAT na sua empresa para receber.</span>
    </section>}

    <div className="grid justify-items-center gap-1.5">
      <h2 className="m-0 font-display text-[clamp(1.75rem,5vw,2.75rem)] leading-tight font-bold text-white">{live.winners.length === 1 ? 'Quem ganhou' : 'Ganhadores'}</h2>
      {mine && !won && <p className="m-0 text-[0.9375rem] text-white/70">{mine.inUrn ? 'Não foi desta vez. Obrigado por participar!' : 'Você não estava neste sorteio.'}</p>}
    </div>

    <ol className={cn('m-0 flex w-full list-none flex-wrap justify-center gap-3 p-0', cascade)}>
      {live.winners.map(winner => {
        const own = won?.prize === winner.prize;
        const photo = photoOf(winner.prize);
        return <li className={cn('flex w-full items-center gap-4 rounded-3xl p-4 text-left ring-1 ring-inset sm:w-[calc(50%-0.375rem)] lg:w-[calc(33.333%-0.5rem)]',
          own ? 'bg-signal/20 ring-signal/60' : 'bg-white/[0.07] ring-white/10')} key={`${winner.prize}-${winner.personId}`}>
          <Avatar className="size-16 bg-white/15 font-display text-xl text-white ring-2 ring-signal" name={winner.name} picture={winner.picture ?? null} />
          <span className="grid min-w-0 flex-1 gap-0.5">
            <span className="truncate text-[0.6875rem] font-bold tracking-[0.08em] text-signal uppercase">{prizeLabel(winner.prize, winner.prizeName)}</span>
            <strong className="truncate font-display text-lg leading-tight font-bold text-white" data-no-translate>{winner.name}</strong>
            <span className="truncate text-sm text-white/65" data-no-translate>{[winner.unitName, winner.sectorName].filter(Boolean).join(' · ') || '\u00a0'}</span>
          </span>
          {photo && <PrizePhoto alt="" className="size-12 rounded-xl bg-none bg-white/[0.08] ring-1 ring-white/15" url={photo} />}
        </li>;
      })}
    </ol>

    <button className="m-0 inline-flex min-h-11 cursor-pointer items-center gap-2 rounded-full border-0 bg-white/10 px-5 font-display text-[0.9375rem] font-bold text-white ring-1 ring-white/20 transition-[background-color,transform] duration-150 ring-inset hover:bg-white/15 active:scale-[0.97] focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-(--rank-tint)"
      onClick={onReplay} type="button">
      <RotateCcw aria-hidden="true" className="size-4" />Ver o sorteio de novo
    </button>

    {live.urnCode && <p className="m-0 inline-flex max-w-full flex-wrap items-center justify-center gap-1.5 text-xs text-white/50">
      <ShieldCheck aria-hidden="true" className="size-3.5 shrink-0 text-mint" />
      Sorteio registrado: {plural(live.people, 'pessoa', 'pessoas')} na urna · código <span className="font-mono tracking-wide">{live.urnCode}</span>
    </p>}
  </div>;
}

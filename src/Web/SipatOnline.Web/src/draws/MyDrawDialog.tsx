import { CalendarClock, Gift, PartyPopper, ShieldCheck, Trophy } from 'lucide-react';
import type { MyDraw } from '@/api';
import { Button } from '@/components/ui/button';
import { Dialog } from '@/components/ui/dialog';
import { cn } from '@/lib/utils';
import { Avatar } from '@/profile/Avatar';
import PrizePhoto from './PrizePhoto';
import { drawWhenLong } from './drawWords';
import { plural, brasiliaShortDay } from '@/lib/format';

/**
 * The draw of a training as the participant sees it: the prizes, with their photos; whether they are in, with how many
 * chances; and once out, what they won and who else did, with the urn's code to check against the record.
 */
export default function MyDrawDialog({ draw, onClose }: { draw: MyDraw; onClose: () => void }) {
  const published = draw.stage === 'Published';
  const title = published ? (draw.won ? 'Parabéns, você ganhou!' : 'Resultado do sorteio') : (draw.name ?? 'Sorteio de encerramento');
  const when = draw.scheduledAt ? drawWhenLong(draw.scheduledAt) : null;
  const won = draw.prizeList.find(prize => prize.prize === draw.prize);
  const photoOf = (prize: number) => draw.prizeList.find(item => item.prize === prize)?.photo ?? null;
  return <Dialog description={<span data-no-translate>{published && draw.name ? `${draw.name} · ${draw.title}` : draw.title}</span>} named={!published && !!draw.name} onClose={onClose} title={title}>
    <div className="grid gap-4">
      {!published && when && <p className="m-0 inline-flex items-center gap-2 rounded-xl bg-forest-deep px-4 py-3 text-sm font-semibold text-white">
        <CalendarClock aria-hidden="true" className="size-5 text-signal" />
        <span>Sorteio {draw.dayNumber ? `do Dia ${draw.dayNumber}` : ''}: {when}</span>
      </p>}
      {published && draw.won && <div className="grid justify-items-center gap-3 rounded-xl bg-[radial-gradient(120%_120%_at_50%_0%,var(--color-sipat)_0%,var(--color-forest-deep)_70%)] px-4 py-6 text-center text-white">
        {won?.photo
          ? <PrizePhoto alt={won.name ?? `${draw.prize}º prêmio`} className="size-36 rounded-2xl shadow-[0_18px_40px_-18px_rgb(0_0_0/80%)] ring-4 ring-white/15" url={won.photo} />
          : <PartyPopper aria-hidden="true" className="size-10 text-signal" />}
        <strong className="text-xl">{draw.prizeName ? `Você ganhou: ${draw.prizeName}` : `Você ganhou o ${draw.prize}º prêmio`}</strong>
        <span className="text-sm text-white/75">Procure quem organizou a SIPAT na sua empresa para receber.</span>
      </div>}
      {published && !draw.won && <p className="m-0 text-[0.9375rem]">
        {draw.inUrn ? 'Não foi desta vez. Obrigado por participar!' : 'Você não estava neste sorteio.'}
      </p>}
      {!published && <div className="grid gap-2 rounded-xl bg-signal/15 p-4">
        <span className="inline-flex items-center gap-2 font-semibold"><Gift aria-hidden="true" className="size-5 text-warning" />
          {draw.inUrn ? `Você está no sorteio${draw.unitName ? ` da ${draw.unitName}` : ''}` : 'Você ainda não está no sorteio'}
        </span>
        <span className="text-sm text-muted-foreground">
          {draw.inUrn ? `Com ${plural(draw.chances, 'chance', 'chances')}.` : 'Assista aos dias do treinamento para entrar.'} Você concluiu {draw.daysDone} de {plural(draw.daysTotal, 'dia', 'dias')}.
          {draw.stage === 'Waiting' && !when && ` O sorteio é no fim do treinamento, em ${brasiliaShortDay(draw.endsAt)}.`}
          {draw.stage === 'Waiting' && when && draw.dayNumber && ` Contam os dias até o Dia ${draw.dayNumber}.`}
          {draw.stage === 'Running' && ' O sorteio está acontecendo agora.'}
        </span>
      </div>}
      {!published && draw.prizeList.length > 0 && <div className="grid gap-2">
        <h3 className="m-0 text-sm font-semibold text-muted-foreground">Prêmios</h3>
        <ol className="m-0 grid list-none grid-cols-2 gap-2 p-0 sm:grid-cols-3">
          {draw.prizeList.map(prize => <li className="grid gap-1.5" key={prize.prize}>
            <span className="relative">
              <PrizePhoto alt={prize.name ?? `${prize.prize}º prêmio`} className="w-full rounded-xl" url={prize.photo} />
              <span className="absolute top-1.5 left-1.5 grid size-7 place-items-center rounded-full bg-signal text-xs font-bold text-forest-deep shadow">{prize.prize}º</span>
            </span>
            <span className="line-clamp-2 text-sm leading-snug font-medium" data-no-translate="name">{prize.name ?? `${prize.prize}º prêmio`}</span>
          </li>)}
        </ol>
      </div>}
      {published && draw.winners.length > 0 && <div className="grid gap-2">
        <h3 className="m-0 text-sm font-semibold text-muted-foreground">Ganhadores{draw.unitName && <> · <span data-no-translate>{draw.unitName}</span></>}</h3>
        <ol className="m-0 grid list-none gap-1.5 p-0">
          {draw.winners.map(winner => {
            const mine = winner.prize === draw.prize && draw.won;
            return <li className={cn('flex items-center gap-3 rounded-lg px-3 py-2', mine ? 'bg-signal/20' : 'bg-muted/60')} key={`${winner.prize}-${winner.personId}`}>
              <span className="relative shrink-0">
                <Avatar className="size-11" name={winner.name} picture={winner.picture ?? null} />
                <span className={cn('absolute -right-1 -bottom-1 grid size-5 place-items-center rounded-full text-[0.625rem] font-bold shadow', mine ? 'bg-signal text-forest-deep' : 'bg-card text-foreground')}>{winner.prize}º</span>
              </span>
              <span className="grid min-w-0">
                <strong className="truncate text-sm" data-no-translate>{winner.name}</strong>
                <span className="truncate text-xs text-muted-foreground" data-no-translate={winner.prizeName ? true : undefined}>{[winner.prizeName ?? `${winner.prize}º prêmio`, winner.sectorName].filter(Boolean).join(' · ')}</span>
              </span>
              {photoOf(winner.prize) && <PrizePhoto alt={winner.prizeName ?? `${winner.prize}º prêmio`} className="ml-auto size-10 shrink-0 rounded-lg" url={photoOf(winner.prize)} />}
              {mine && <Trophy aria-hidden="true" className={cn('size-4 shrink-0 text-warning', !photoOf(winner.prize) && 'ml-auto')} />}
            </li>;
          })}
        </ol>
      </div>}
      {draw.urnCode && draw.stage !== 'Waiting' && <p className="m-0 inline-flex items-center gap-1.5 text-xs text-muted-foreground">
        <ShieldCheck aria-hidden="true" className="size-3.5 text-success" />
        Sorteio registrado: {plural(draw.urnPeople, 'pessoa', 'pessoas')} na urna · código <span className="font-mono tracking-wide">{draw.urnCode}</span>
      </p>}
      <Button className="justify-self-end" onClick={onClose}>Fechar</Button>
    </div>
  </Dialog>;
}

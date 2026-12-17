import { Gift, PartyPopper, Trophy } from 'lucide-react';
import type { MyDraw } from '@/api';
import { Button } from '@/components/ui/button';
import { Dialog } from '@/components/ui/dialog';
import { cn } from '@/lib/utils';
import { day, plural } from './drawWords';

/** The draw of a training as the participant sees it: whether they are in, with how many chances, and once out, who won. */
export default function MyDrawDialog({ draw, onClose }: { draw: MyDraw; onClose: () => void }) {
  const published = draw.stage === 'Published';
  const title = published ? (draw.won ? 'Parabéns, você ganhou!' : 'Resultado do sorteio') : 'Sorteio de encerramento';
  return <Dialog description={draw.title} onClose={onClose} title={title}>
    <div className="grid gap-4">
      {published && draw.won && <div className="grid justify-items-center gap-2 rounded-xl bg-[radial-gradient(120%_120%_at_50%_0%,#14694b_0%,#0b241f_70%)] px-4 py-6 text-center text-white">
        <PartyPopper aria-hidden="true" className="size-10 text-signal" />
        <strong className="text-xl">Você ganhou o {draw.prize}º prêmio</strong>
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
          {draw.stage === 'Waiting' && ` O sorteio é no fim do treinamento, em ${day(draw.endsAt)}.`}
          {draw.stage === 'Running' && ' O sorteio está acontecendo agora.'}
        </span>
      </div>}
      {published && draw.winners.length > 0 && <div className="grid gap-2">
        <h3 className="m-0 text-sm font-semibold text-muted-foreground">Ganhadores{draw.unitName ? ` · ${draw.unitName}` : ''}</h3>
        <ol className="m-0 grid list-none gap-1.5 p-0">
          {draw.winners.map(winner => <li className="flex items-center gap-3 rounded-lg bg-muted/60 px-3 py-2" key={`${winner.prize}-${winner.personId}`}>
            <span className={cn('grid size-8 shrink-0 place-items-center rounded-full text-sm font-bold', winner.prize === draw.prize && draw.won ? 'bg-signal text-[#0b241f]' : 'bg-card text-foreground')}>{winner.prize}º</span>
            <span className="grid min-w-0"><strong className="truncate text-sm">{winner.name}</strong>
              {(winner.unitName || winner.sectorName) && <span className="truncate text-xs text-muted-foreground">{[winner.unitName, winner.sectorName].filter(Boolean).join(' · ')}</span>}</span>
            {winner.prize === draw.prize && draw.won && <Trophy aria-hidden="true" className="ml-auto size-4 text-warning" />}
          </li>)}
        </ol>
      </div>}
      <Button className="justify-self-end" onClick={onClose}>Fechar</Button>
    </div>
  </Dialog>;
}

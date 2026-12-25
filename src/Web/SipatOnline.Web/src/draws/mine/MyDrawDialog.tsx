import { CalendarClock, ShieldCheck } from 'lucide-react';
import type { MyDraw } from '@/api';
import { Button } from '@/components/ui/button';
import { Dialog } from '@/components/ui/dialog';
import { MyDrawEntry } from './MyDrawEntry';
import { MyDrawPrizes } from './MyDrawPrizes';
import { MyDrawResult } from './MyDrawResult';
import { MyDrawWinners } from './MyDrawWinners';
import { drawWhenLong } from '@/draws/drawWords';
import { plural } from '@/lib/format';

/**
 * The draw of a training as the participant sees it: the prizes, with their photos; whether they are in, with how many
 * chances; and once out, what they won and who else did, with the urn's code to check against the record.
 */
export default function MyDrawDialog({ draw, onClose }: { draw: MyDraw; onClose: () => void }) {
  const published = draw.stage === 'Published';
  const title = published ? (draw.won ? 'Parabéns, você ganhou!' : 'Resultado do sorteio') : (draw.name ?? 'Sorteio de encerramento');
  const when = draw.scheduledAt ? drawWhenLong(draw.scheduledAt) : null;
  return <Dialog description={<span data-no-translate>{published && draw.name ? `${draw.name} · ${draw.title}` : draw.title}</span>} named={!published && !!draw.name} onClose={onClose} title={title}>
    <div className="grid gap-4">
      {!published && when && <p className="m-0 inline-flex items-center gap-2 rounded-xl bg-forest-deep px-4 py-3 text-sm font-semibold text-white">
        <CalendarClock aria-hidden="true" className="size-5 text-signal" />
        <span>Sorteio {draw.dayNumber ? `do Dia ${draw.dayNumber}` : ''}: {when}</span>
      </p>}
      {published && <MyDrawResult draw={draw} />}
      {!published && <MyDrawEntry draw={draw} when={when} />}
      {!published && draw.prizeList.length > 0 && <MyDrawPrizes prizes={draw.prizeList} />}
      {published && draw.winners.length > 0 && <MyDrawWinners draw={draw} />}
      {draw.urnCode && draw.stage !== 'Waiting' && <p className="m-0 inline-flex items-center gap-1.5 text-xs text-muted-foreground">
        <ShieldCheck aria-hidden="true" className="size-3.5 text-success" />
        Sorteio registrado: {plural(draw.urnPeople, 'pessoa', 'pessoas')} na urna · código <span className="font-mono tracking-wide">{draw.urnCode}</span>
      </p>}
      <Button className="justify-self-end" onClick={onClose}>Fechar</Button>
    </div>
  </Dialog>;
}

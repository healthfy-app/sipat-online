import { Gift } from 'lucide-react';
import type { MyDraw } from '@/api';
import { brasiliaShortDay, plural } from '@/lib/format';

/** Before the draw: whether the person is in the urn, with how many chances, and what is left to do. */
export function MyDrawEntry({ draw, when }: { draw: MyDraw; when: string | null }) {
  return (
    <div className="grid gap-2 rounded-xl bg-signal/15 p-4">
      <span className="inline-flex items-center gap-2 font-semibold"><Gift aria-hidden="true" className="size-5 text-warning" />
        {draw.inUrn ? `Você está no sorteio${draw.unitName ? ` da ${draw.unitName}` : ''}` : 'Você ainda não está no sorteio'}
      </span>
      <span className="text-sm text-muted-foreground">
        {draw.inUrn ? `Com ${plural(draw.chances, 'chance', 'chances')}.` : 'Assista aos dias do treinamento para entrar.'} Você concluiu {draw.daysDone} de {plural(draw.daysTotal, 'dia', 'dias')}.
        {draw.stage === 'Waiting' && !when && ` O sorteio é no fim do treinamento, em ${brasiliaShortDay(draw.endsAt)}.`}
        {draw.stage === 'Waiting' && when && draw.dayNumber && ` Contam os dias até o Dia ${draw.dayNumber}.`}
        {draw.stage === 'Running' && ' O sorteio está acontecendo agora.'}
      </span>
    </div>
  );
}

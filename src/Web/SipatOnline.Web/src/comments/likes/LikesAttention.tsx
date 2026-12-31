import { Lightbulb } from 'lucide-react';
import { type VideoLikeAttention } from '@/api';
import { cn } from '@/lib/utils';
import { cascade } from '@/ui/motion';
import { DrillText } from '@/drill/DrillNumber';
import { Picture, RateBar } from './likesLook';
import { plural } from '@/lib/format';

/** The videos many watched and few liked: the ones worth a look. `onOpen` shows who watched one, and which of them liked it. */
export function Attention({ items, onOpen }: { items: VideoLikeAttention[]; onOpen: (reference: string) => void }) {
  return <section aria-labelledby="likes-attention" className="grid gap-3">
    <div className="grid gap-0.5">
      <h2 className="m-0 flex items-center gap-1.5 text-base font-semibold" id="likes-attention"><Lightbulb aria-hidden="true" className="size-4 text-warning" />Pedem atenção</h2>
      <p className="m-0 text-[0.8125rem] text-muted-foreground">Muito assistidos e pouco curtidos: vale rever o vídeo ou o lugar dele no treinamento.</p>
    </div>
    <ul className={cn('m-0 grid list-none grid-cols-1 gap-3 p-0 sm:grid-cols-2 xl:grid-cols-3', cascade)}>
      {items.map(item => <li className="flex items-center gap-3 rounded-lg bg-card p-3 shadow-card" key={item.reference}>
        <Picture className="w-24 shrink-0 rounded-md" frame={item.frame} picture={item.picture} />
        <span className="grid min-w-0 gap-1.5">
          <strong className="truncate text-sm font-semibold" data-no-translate="name" title={item.title}>{item.title}</strong>
          <RateBar rate={item.rate} />
          <span className="text-xs text-muted-foreground tabular-nums">{item.rate}% curtiram · <DrillText onOpen={() => onOpen(item.reference)}>{plural(item.viewers, 'pessoa assistiu', 'pessoas assistiram')}</DrillText></span>
        </span>
      </li>)}
    </ul>
  </section>;
}

import { FileText, ShieldCheck, ShieldAlert } from 'lucide-react';
import type { Draw } from '@/api';
import { Badge } from '@/components/ui/badge';
import { Button } from '@/components/ui/button';
import { PageHeader } from '@/components/ui/page';
import { DrillNumber } from '@/drill/DrillNumber';
import { plural } from '@/lib/format';
import { chancesLabel, ruleLabel } from '@/draws/drawWords';

/** What the draw is and where it stands, with the urn's code and the way to its record. */
export function DrawRunHeader({ draw, onRecord, onUrn }: { draw: Draw; onRecord: () => void; onUrn: () => void }) {
  return <>
    <PageHeader
      badge={draw.status === 'Published' ? <Badge variant="success">Publicado</Badge> : draw.status === 'Cancelled' ? <Badge variant="neutral">Cancelado</Badge> : <Badge variant="warning">Em andamento</Badge>}
      description={<>{ruleLabel(draw.rule)} · {chancesLabel(draw.chances)} · <DrillNumber onOpen={onUrn} value={draw.people}>{plural(draw.people, 'pessoa na urna', 'pessoas na urna')}</DrillNumber></>}
      eyebrow={draw.mode === 'Unit' ? 'Sorteio por unidade' : 'Sorteio da empresa'}
      title={<span data-no-translate>{draw.trainingTitle}</span>}
    />
    <div className="flex flex-wrap items-center gap-x-3 gap-y-2 rounded-lg border border-border bg-card px-4 py-2.5 text-sm">
      {draw.urnIntact ? <ShieldCheck aria-hidden="true" className="size-4 text-success" /> : <ShieldAlert aria-hidden="true" className="size-4 text-destructive" />}
      <span className="flex-1">Código da urna <strong className="font-mono tracking-wide">{draw.urnCode || '—'}</strong>
        <span className="text-muted-foreground">{draw.urnIntact ? ' · a urna é a mesma de quando o sorteio começou' : ' · a urna não confere com o código'}</span></span>
      <Button onClick={onRecord} size="sm" variant="outline"><FileText aria-hidden="true" />Ata do sorteio</Button>
    </div>
  </>;
}

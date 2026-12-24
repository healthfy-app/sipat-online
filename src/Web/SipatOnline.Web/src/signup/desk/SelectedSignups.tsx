import { Check, MapPinOff, X } from 'lucide-react';
import { Button } from '@/components/ui/button';
import { pluralize } from '@/courseEditor/courseFormat';

/** What can be done with the selected ones at once. */
export function SelectedSignups({ count, busy, mine, onApprove, onRefuse, onNotMine, onClear }: {
  count: number; busy: boolean; mine: boolean; onApprove: () => void; onRefuse: () => void; onNotMine: () => void; onClear: () => void;
}) {
  return <div aria-label="Ações para os selecionados" className="flex flex-wrap items-center gap-2 rounded-lg bg-accent px-3 py-2" role="group">
    <strong className="text-sm">{pluralize(count, 'selecionada', 'selecionadas')}</strong>
    <Button data-write disabled={busy} onClick={onApprove} size="sm"><Check aria-hidden="true" />Liberar</Button>
    <Button data-write disabled={busy} onClick={onRefuse} size="sm" variant="destructive"><X aria-hidden="true" />Recusar</Button>
    {mine && <Button data-write disabled={busy} onClick={onNotMine} size="sm" variant="outline"><MapPinOff aria-hidden="true" />Não é da minha unidade</Button>}
    <Button disabled={busy} onClick={onClear} size="sm" variant="ghost">Limpar seleção</Button>
  </div>;
}

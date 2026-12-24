import { Captions, Tags, Trash2, X } from 'lucide-react';
import { Button } from '@/components/ui/button';
import SelectCheck from '@/components/ui/select-check';
import { pluralize } from '@/courseEditor/courseFormat';
import { cn } from '@/lib/utils';

/** What can be done with the videos picked; "Selecionar todos" takes the page on screen. */
export default function SelectionBar({ company, busy, selected, shownIds, onSelect, onRemove, onCaption, onAssociate }: {
  company: boolean; busy: boolean; selected: Set<string>; shownIds: string[]; onSelect: (ids: Set<string>) => void;
  onRemove: () => void; onCaption: () => void; onAssociate: () => void;
}) {
  return (
    <div className={cn('sticky top-0 z-20 flex flex-wrap items-center gap-2.5 rounded-2xl border bg-card px-3.5 py-2 shadow-[0_1px_2px_--alpha(var(--color-forest)/5%)] transition-colors', selected.size > 0 ? 'border-primary' : 'border-edge')} role="toolbar">
      <label className="m-0 flex cursor-pointer items-center gap-2.5 text-sm font-semibold">
        <SelectCheck checked={shownIds.every(id => selected.has(id))} label="Selecionar todos os vídeos" mixed={selected.size > 0}
          onChange={checked => onSelect(checked ? new Set(shownIds) : new Set())} />
        {selected.size > 0 ? pluralize(selected.size, 'selecionado', 'selecionados') : 'Selecionar todos'}
      </label>
      {selected.size > 0 && <Button aria-label="Limpar seleção" onClick={() => onSelect(new Set())} size="icon-sm" title="Limpar seleção" variant="ghost"><X /></Button>}
      <span className="ml-auto flex flex-wrap gap-2 max-[640px]:ml-0 max-[640px]:w-full">
        <Button className="max-[640px]:flex-1" data-write disabled={selected.size === 0 || busy} onClick={onRemove} variant="outline"><Trash2 /> Excluir</Button>
        {!company && <Button className="max-[640px]:flex-1" disabled={selected.size === 0 || busy} onClick={onCaption} variant="outline"><Captions /> Legendar</Button>}
        {!company && <Button className="max-[640px]:flex-[2]" data-write disabled={selected.size === 0 || busy} onClick={onAssociate}><Tags /> Associar a assunto ou empresa</Button>}
      </span>
    </div>
  );
}

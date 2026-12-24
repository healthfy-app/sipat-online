import { Search } from 'lucide-react';
import { Button } from '@/components/ui/button';
import { Input, NativeSelect } from '@/components/ui/input';
import { formatBytes, pluralize } from '@/courseEditor/courseFormat';
import type { Choice } from './AssociateVideosDialog';

/** The search by name and, for the operation, by assunto, with how many videos there are. */
export default function LibrarySearch({ company, query, subjectFilter, subjects, narrowed, shown, total, totalBytes, onParam, onClear }: {
  company: boolean; query: string; subjectFilter: string; subjects: Choice[]; narrowed: boolean; shown: number; total: number; totalBytes: number;
  onParam: (key: string, value: string) => void; onClear: () => void;
}) {
  return (
    <div className="flex flex-wrap items-center gap-2.5" role="search">
      <label className="relative flex min-w-0 flex-[1_1_16rem] items-center text-muted-foreground sm:max-w-md">
        <Search aria-hidden="true" className="pointer-events-none absolute left-3 size-4" />
        <Input aria-label="Buscar vídeo" className="pl-9" onChange={event => onParam('q', event.target.value)} placeholder="Buscar vídeo por nome" type="search" value={query} />
      </label>
      {!company && <NativeSelect aria-label="Filtrar por assunto" className="w-auto max-w-xs" onChange={event => onParam('assunto', event.target.value)} value={subjectFilter}>
        <option value="">Todos os assuntos</option>
        <option value="none">Sem assunto</option>
        {subjects.map(item => <option data-no-translate key={item.id} value={item.id}>{item.title}</option>)}
      </NativeSelect>}
      {narrowed && <Button onClick={onClear} size="sm" variant="ghost">Limpar</Button>}
      <span aria-live="polite" className="ml-auto text-sm tabular-nums text-muted-foreground max-sm:ml-0">
        {narrowed ? `${shown} de ${total}` : pluralize(total, 'vídeo', 'vídeos')}
        {!company && totalBytes > 0 && <> · <span title="Soma do tamanho de todos os vídeos da biblioteca">{formatBytes(totalBytes)} no total</span></>}
      </span>
    </div>
  );
}

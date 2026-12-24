import { Search } from 'lucide-react';
import type { CompanyRegistry } from '@/api';
import { Button } from '@/components/ui/button';
import { Input, NativeSelect } from '@/components/ui/input';
import { pluralize } from '@/courseEditor/courseFormat';
import AudienceFilter from '@/trainings/audience/AudienceFilter';
import { phaseGroups, preparing, type PhaseGroup } from '@/sipatBuilder/sipatPhase';
import type { SipatList } from './useSipatList';

/** The search and the filters over the list, and how many are on it. */
export default function SipatsFilters({ list, registry, held }: { list: SipatList; registry: CompanyRegistry | null; held: boolean }) {
  const { total, shown, filtered, showAll, query, phase, audience, search, pickPhase, pickAudience } = list;
  return (
    <div className="flex flex-wrap items-center gap-2.5" role="search">
      <label className="relative flex min-w-0 flex-[1_1_16rem] items-center text-muted-foreground sm:max-w-md">
        <Search aria-hidden="true" className="pointer-events-none absolute left-3 size-4" />
        <Input aria-label="Buscar treinamento" className="pl-9" onChange={event => search(event.target.value)} placeholder="Buscar por nome" type="search" value={query} />
      </label>
      <NativeSelect aria-label="Fase" className="w-auto max-sm:w-full" onChange={event => pickPhase(event.target.value as PhaseGroup | 'all')} value={phase}>
        <option value="all">Todas as fases</option>
        {phaseGroups.map(item => <option key={item.value} value={item.value}>{held && item.value === 'draft' ? preparing.text : item.text}</option>)}
      </NativeSelect>
      {registry && <AudienceFilter choice={audience} onChange={pickAudience} registry={registry} />}
      {filtered && <Button onClick={showAll} size="sm" variant="ghost">Ver todos</Button>}
      <span aria-live="polite" className="ml-auto text-sm tabular-nums text-muted-foreground">
        {filtered ? `${shown.length} de ${pluralize(total, 'treinamento', 'treinamentos')}` : pluralize(total, 'treinamento', 'treinamentos')}
      </span>
    </div>
  );
}

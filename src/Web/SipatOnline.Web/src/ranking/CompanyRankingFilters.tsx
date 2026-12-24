import type { RankingPeriod, RegistryItem } from '@/api';
import { Field } from '@/components/ui/field';
import { NativeSelect } from '@/components/ui/input';

const periods: { value: RankingPeriod; label: string }[] = [
  { value: 'all', label: 'Todo o período' }, { value: 'week', label: 'Últimos 7 dias' }, { value: 'today', label: 'Hoje' },
];

/** Which sector and which days the company looks at. */
export function CompanyRankingFilters({ sectors, sectorId, period, onSector, onPeriod }: {
  sectors: RegistryItem[];
  sectorId: string;
  period: RankingPeriod;
  onSector: (id: string) => void;
  onPeriod: (period: RankingPeriod) => void;
}) {
  return (
    <div className="flex flex-wrap items-end gap-3">
      {sectors.length > 0 && <Field className="min-w-48 flex-1 sm:max-w-xs" htmlFor="ranking-sector" label="Setor">
        <NativeSelect id="ranking-sector" onChange={event => onSector(event.target.value)} value={sectorId}>
          <option value="">Todos os setores</option>
          {sectors.map(sector => <option data-no-translate key={sector.id} value={sector.id}>{sector.name}</option>)}
        </NativeSelect>
      </Field>}
      <Field className="min-w-48 flex-1 sm:max-w-xs" htmlFor="ranking-period" label="Período">
        <NativeSelect id="ranking-period" onChange={event => onPeriod(event.target.value as RankingPeriod)} value={period}>
          {periods.map(item => <option key={item.value} value={item.value}>{item.label}</option>)}
        </NativeSelect>
      </Field>
    </div>
  );
}

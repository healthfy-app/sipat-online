import { useEffect, useState } from 'react';
import { countMarketCompanies, type MarketFilter, type MarketSector } from '@/api';
import { Field } from '@/components/ui/field';
import { Input, NativeSelect } from '@/components/ui/input';
import { plural } from '../format';
import { whole } from '@/lib/format';

const sectors: Record<MarketSector, string> = {
  food: 'Alimentos e bebidas', clothing: 'Têxtil, roupas e calçados', wood: 'Madeira, papel e móveis', chemistry: 'Química e plástico', minerals: 'Cerâmica, vidro e cimento',
  metal: 'Metalurgia', machines: 'Máquinas, elétrica e veículos', otherIndustry: 'Outras indústrias', construction: 'Construção', transport: 'Transporte e armazéns', waste: 'Água e resíduos',
};
const million = 1_000_000;
const capitals: [label: string, range: Pick<MarketFilter, 'capitalFrom' | 'capitalTo'>][] = [
  ['Qualquer', {}], ['Até R$ 2 milhões', { capitalTo: 2 * million }], ['R$ 2 a 5 milhões', { capitalFrom: 2 * million, capitalTo: 5 * million }],
  ['R$ 5 a 20 milhões', { capitalFrom: 5 * million, capitalTo: 20 * million }], ['R$ 20 milhões ou mais', { capitalFrom: 20 * million }],
];
const ages = [5, 10, 20, 30];
const typing = 400;

/** One end of the range of people. It answers a moment after the typing stops, so a number is not asked for digit by digit. */
function People({ label, value, onChange }: { label: string; value?: number; onChange: (value?: number) => void }) {
  const [typed, setTyped] = useState(value ? String(value) : '');
  // cleared from outside: what was typed goes too
  const [known, setKnown] = useState(value);
  if (known !== value) {
    setKnown(value);
    if (value === undefined) setTyped('');
  }
  useEffect(() => {
    const next = Number(typed) || undefined;
    if (next === value) return;
    const timer = window.setTimeout(() => onChange(next), typing);
    return () => window.clearTimeout(timer);
  }, [typed, value, onChange]);
  return <Input aria-label={`Funcionários, ${label}`} autoComplete="off" className="text-center tabular-nums" inputMode="numeric" maxLength={6}
    onChange={event => setTyped(event.target.value.replace(/\D/g, ''))} placeholder={label} value={typed} />;
}

/**
 * The filters of the companies to prospect. They work on the map and on the list together, so the circles left on the
 * map are the ones worth a message today.
 */
export function MarketFilters({ filter, onChange }: { filter: MarketFilter; onChange: (change: (now: MarketFilter) => MarketFilter) => void }) {
  const set = (part: MarketFilter) => onChange(now => ({ ...now, ...part }));
  const [from] = useState(() => (peopleFrom?: number) => onChange(now => ({ ...now, peopleFrom })));
  const [to] = useState(() => (peopleTo?: number) => onChange(now => ({ ...now, peopleTo })));
  const capital = capitals.findIndex(([, range]) => range.capitalFrom === filter.capitalFrom && range.capitalTo === filter.capitalTo);
  const year = new Date().getFullYear();

  return <section aria-label="Filtros das empresas para prospectar" className="rounded-lg bg-card px-5 py-4 shadow-card">
    <div className="grid grid-cols-2 gap-3 md:grid-cols-3 xl:grid-cols-6">
      <Field htmlFor="filter-sector" label="Setor">
        <NativeSelect id="filter-sector" onChange={event => set({ sector: (event.target.value || undefined) as MarketSector | undefined })} value={filter.sector ?? ''}>
          <option value="">Todos</option>
          {Object.entries(sectors).map(([key, name]) => <option key={key} value={key}>{name}</option>)}
        </NativeSelect>
      </Field>
      <div className="grid min-w-0 content-start gap-1.5" role="group" aria-labelledby="filter-people">
        <span className="text-[0.8125rem] font-semibold leading-snug" id="filter-people">Funcionários</span>
        <div className="grid grid-cols-2 gap-1.5">
          <People label="de" onChange={from} value={filter.peopleFrom} />
          <People label="até" onChange={to} value={filter.peopleTo} />
        </div>
      </div>
      <Field htmlFor="filter-capital" label="Capital social">
        <NativeSelect id="filter-capital" onChange={event => set({ capitalFrom: undefined, capitalTo: undefined, ...capitals[Number(event.target.value)][1] })} value={capital}>
          {capitals.map(([name], index) => <option key={name} value={index}>{name}</option>)}
        </NativeSelect>
      </Field>
      <Field htmlFor="filter-age" label="Tempo de empresa">
        <NativeSelect id="filter-age" onChange={event => set({ openedUntil: event.target.value ? year - Number(event.target.value) : undefined })} value={filter.openedUntil ? year - filter.openedUntil : ''}>
          <option value="">Qualquer</option>
          {ages.map(age => <option key={age} value={age}>{age} anos ou mais</option>)}
        </NativeSelect>
      </Field>
      <Field htmlFor="filter-channel" label="Contato">
        <NativeSelect id="filter-channel" onChange={event => set({ channel: (event.target.value || undefined) as MarketFilter['channel'] })} value={filter.channel ?? ''}>
          <option value="">Qualquer</option>
          <option value="whatsapp">Com celular</option>
          <option value="email">Com e-mail</option>
        </NativeSelect>
      </Field>
      <Field htmlFor="filter-letters" label="Mensagens">
        <NativeSelect id="filter-letters" onChange={event => set({ letters: (event.target.value || undefined) as MarketFilter['letters'] })} value={filter.letters ?? ''}>
          <option value="">Qualquer</option>
          <option value="none">Ainda não escrevemos</option>
          <option value="written">Já escrevemos</option>
          <option value="waiting">Escrevemos há 7 dias ou mais</option>
        </NativeSelect>
      </Field>
    </div>
  </section>;
}

/** Whether any filter is on: asking for the ones with no number, alone, filters nothing. */
export const isFiltering = (filter: MarketFilter) => Object.entries(filter).some(([name, value]) => name !== 'peopleUnknown' && value !== undefined);

/** What the filters found, in one line over the map, and the way to take them all off. */
export function FilterResult({ filter, found, onChange }: { filter: MarketFilter; found: number; onChange: (change: (now: MarketFilter) => MarketFilter) => void }) {
  const people = filter.peopleFrom !== undefined || filter.peopleTo !== undefined;
  // few companies have their number of people written down: the range says how many it leaves out for not knowing
  const [withUnknown, setWithUnknown] = useState<{ filter: MarketFilter; count: number } | null>(null);
  useEffect(() => {
    if (!people || filter.peopleUnknown) return;
    let current = true;
    countMarketCompanies({ ...filter, peopleUnknown: true }).then(
      cities => { if (current) setWithUnknown({ filter, count: cities.reduce((sum, city) => sum + city.count, 0) }); }, () => undefined);
    return () => { current = false; };
  }, [filter, people]);
  const unknown = withUnknown?.filter === filter ? withUnknown.count - found : 0;

  return <div className="flex flex-wrap items-center gap-x-3 gap-y-1 text-xs">
    <p className="m-0" role="status"><strong className="font-semibold tabular-nums">{plural(found, 'empresa', 'empresas')}</strong>{people && !filter.peopleUnknown && ' com o número anotado'}</p>
    {people && <label className="m-0 flex cursor-pointer items-center gap-1.5">
      <input checked={filter.peopleUnknown ?? false} className="m-0 size-3.5 accent-primary" onChange={event => onChange(now => ({ ...now, peopleUnknown: event.target.checked }))} type="checkbox" />
      {unknown > 0 ? `mais ${whole(unknown)} sem número` : 'com as sem número'}
    </label>}
    <button className="min-h-0 cursor-pointer border-0 bg-transparent p-0 text-xs font-medium text-primary underline-offset-2 hover:underline" onClick={() => onChange(() => ({}))} type="button">Limpar filtros</button>
  </div>;
}

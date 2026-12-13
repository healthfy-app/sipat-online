import { useMemo, useState, type FormEvent } from 'react';
import { changeCompanyCity, changeUnitCity, type PlatformCompanyOverview, type UnitPlace } from '@/api';
import { Button } from '@/components/ui/button';
import { Dialog, DialogActions } from '@/components/ui/dialog';
import { Field } from '@/components/ui/field';
import { NativeSelect } from '@/components/ui/input';
import { getErrorMessage } from '@/courseEditor/courseFormat';
import type { City } from './cities';
import { CityPicker } from './CityPicker';

/**
 * Where the operation says in which city a company is: it types the name, picks the city, and the company goes on the
 * map. A company with units has a city for each of them, and then the map shows it in every one.
 */
export function CityDialog({ company, unit: asked, units, cities, onClose, onSaved }: {
  company: PlatformCompanyOverview; unit: UnitPlace | null; units: UnitPlace[]; cities: City[]; onClose: () => void;
  onSaved: (company: PlatformCompanyOverview, unit: UnitPlace | null, city: City | null) => void;
}) {
  const [unit, setUnit] = useState<UnitPlace | null>(asked);
  const cityOf = (code: number | null | undefined) => cities.find(city => city.code === code) ?? null;
  const code = unit ? unit.cityCode : company.cityCode;
  const current = useMemo(() => cities.find(city => city.code === code) ?? null, [cities, code]);
  const [picked, setPicked] = useState<City | null>(current);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState('');

  async function save(city: City | null) {
    setBusy(true); setError('');
    try {
      if (unit) await changeUnitCity(company.id, unit.id, city?.code ?? null);
      else await changeCompanyCity(company.id, city?.code ?? null);
      onSaved(company, unit, city);
    } catch (failure) {
      setError(getErrorMessage(failure));
      setBusy(false);
    }
  }
  const where = (place: number | null | undefined) => { const city = cityOf(place); return city ? ` (${city.name}, ${city.uf})` : ' (sem cidade)'; };
  const choose = (next: UnitPlace | null) => { setUnit(next); setPicked(cityOf(next ? next.cityCode : company.cityCode)); };
  const submit = (event: FormEvent) => { event.preventDefault(); if (picked && picked.code !== current?.code) void save(picked); };

  return <Dialog busy={busy} description="A cidade põe a empresa no mapa da operação. Nada muda para as pessoas da empresa." onClose={onClose} title={`Cidade da ${company.name}`}>
    <form className="grid gap-4" noValidate onSubmit={submit}>
      {error && <p className="m-0 rounded-md bg-destructive-soft px-3 py-2 text-sm font-medium text-destructive" role="alert">{error}</p>}
      {units.length > 0 && <Field hint="Com a cidade de cada unidade, a empresa aparece no mapa em todas elas." htmlFor="company-city-unit" label="Qual lugar">
        <NativeSelect id="company-city-unit" onChange={event => choose(units.find(item => item.id === event.target.value) ?? null)} value={unit?.id ?? ''}>
          <option value="">Sede da empresa{where(company.cityCode)}</option>
          {units.map(item => <option key={item.id} value={item.id}>Unidade {item.name}{where(item.cityCode)}</option>)}
        </NativeSelect>
      </Field>}
      <CityPicker key={unit?.id ?? 'company'} cities={cities} id="company-city" onPick={setPicked} picked={picked} placeholder={current ? `${current.name}, ${current.uf}` : undefined} />
      {picked && <p className="m-0 rounded-md bg-muted px-3 py-2 text-sm" role="status">
        {picked.code === current?.code ? `Hoje ${unit ? 'a unidade' : 'a empresa'} está em ` : `${unit ? 'A unidade' : 'A empresa'} vai para `}<strong className="font-semibold">{picked.name}, {picked.uf}</strong>.
      </p>}
      <DialogActions>
        {current && <Button className="mr-auto" disabled={busy} onClick={() => void save(null)} type="button" variant="ghost">Tirar do mapa</Button>}
        <Button disabled={busy} onClick={onClose} type="button" variant="outline">Cancelar</Button>
        <Button disabled={busy || !picked || picked.code === current?.code} type="submit">{busy ? 'Salvando...' : 'Salvar cidade'}</Button>
      </DialogActions>
    </form>
  </Dialog>;
}

import { useMemo, useState, type FormEvent } from 'react';
import { changeCompanyCity, type PlatformCompanyOverview } from '@/api';
import { Button } from '@/components/ui/button';
import { Dialog, DialogActions } from '@/components/ui/dialog';
import { getErrorMessage } from '@/courseEditor/courseFormat';
import type { City } from './cities';
import { CityPicker } from './CityPicker';

/** Where the operation says in which city a company is: it types the name, picks the city, and the company goes on the map. */
export function CityDialog({ company, cities, onClose, onSaved }: {
  company: PlatformCompanyOverview; cities: City[]; onClose: () => void; onSaved: (company: PlatformCompanyOverview, city: City | null) => void;
}) {
  const current = useMemo(() => cities.find(city => city.code === company.cityCode) ?? null, [cities, company.cityCode]);
  const [picked, setPicked] = useState<City | null>(current);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState('');

  async function save(city: City | null) {
    setBusy(true); setError('');
    try {
      await changeCompanyCity(company.id, city?.code ?? null);
      onSaved(company, city);
    } catch (failure) {
      setError(getErrorMessage(failure));
      setBusy(false);
    }
  }
  const submit = (event: FormEvent) => { event.preventDefault(); if (picked && picked.code !== current?.code) void save(picked); };

  return <Dialog busy={busy} description="A cidade põe a empresa no mapa da operação. Nada muda para as pessoas da empresa." onClose={onClose} title={`Cidade da ${company.name}`}>
    <form className="grid gap-4" noValidate onSubmit={submit}>
      {error && <p className="m-0 rounded-md bg-destructive-soft px-3 py-2 text-sm font-medium text-destructive" role="alert">{error}</p>}
      <CityPicker cities={cities} id="company-city" onPick={setPicked} picked={picked} placeholder={current ? `${current.name}, ${current.uf}` : undefined} />
      {picked && <p className="m-0 rounded-md bg-muted px-3 py-2 text-sm" role="status">
        {picked.code === current?.code ? 'Hoje a empresa está em ' : 'A empresa vai para '}<strong className="font-semibold">{picked.name}, {picked.uf}</strong>.
      </p>}
      <DialogActions>
        {current && <Button className="mr-auto" disabled={busy} onClick={() => void save(null)} type="button" variant="ghost">Tirar do mapa</Button>}
        <Button disabled={busy} onClick={onClose} type="button" variant="outline">Cancelar</Button>
        <Button disabled={busy || !picked || picked.code === current?.code} type="submit">{busy ? 'Salvando...' : 'Salvar cidade'}</Button>
      </DialogActions>
    </form>
  </Dialog>;
}

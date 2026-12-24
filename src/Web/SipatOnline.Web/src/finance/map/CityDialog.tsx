import { useMemo, useState, type FormEvent } from 'react';
import { changeCompanyCity, changeUnitCity, type PlaceDraft, type PlatformCompanyOverview, type UnitPlace } from '@/api';
import { Button } from '@/components/ui/button';
import { Dialog, DialogActions } from '@/components/ui/dialog';
import { Field } from '@/components/ui/field';
import { Input } from '@/components/ui/input';
import { ErrorNote } from '@/components/ui/note';
import type { City } from './cities';
import { CityPicker } from './CityPicker';
import { CityUnitField } from './CityUnitField';
import { useSending } from '@/lib/useSending';
import { limits } from '@/lib/limits';

/** Where the place is today, or where it is going. */
function PickedCity({ city, moving, unit }: { city: City; moving: boolean; unit: boolean }) {
  return <p className="m-0 rounded-md bg-muted px-3 py-2 text-sm" role="status">
    {!moving ? `Hoje ${unit ? 'a unidade' : 'a empresa'} está em ` : `${unit ? 'A unidade' : 'A empresa'} vai para `}<strong className="font-semibold" data-no-translate>{city.name}, {city.uf}</strong>.
  </p>;
}

/**
 * Where the operation says in which city a company is, how to reach it and its address: it types the city's name, picks
 * it, and the company goes on the map. A company with units has a city for each of them, and then the map shows it in every one.
 */
export function CityDialog({ company, unit: asked, units, cities, onClose, onSaved }: {
  company: PlatformCompanyOverview; unit: UnitPlace | null; units: UnitPlace[]; cities: City[]; onClose: () => void;
  onSaved: (company: PlatformCompanyOverview, unit: UnitPlace | null, city: City | null, place: PlaceDraft) => void;
}) {
  const [unit, setUnit] = useState<UnitPlace | null>(asked);
  const cityOf = (code: number | null | undefined) => cities.find(city => city.code === code) ?? null;
  const code = unit ? unit.cityCode : company.cityCode;
  const current = useMemo(() => cities.find(city => city.code === code) ?? null, [cities, code]);
  const [picked, setPicked] = useState<City | null>(current);
  const spot = (at: UnitPlace | null) => at ?? company;
  const [contact, setContact] = useState(spot(asked).contact ?? '');
  const [address, setAddress] = useState(spot(asked).address ?? '');
  const { busy, error, send } = useSending();

  const save = (city: City | null) => send(async () => {
    const draft = { cityCode: city?.code ?? null, contact: contact.trim() || null, address: address.trim() || null };
    const saved = unit ? await changeUnitCity(company.id, unit.id, draft) : await changeCompanyCity(company.id, draft);
    onSaved(company, unit, city, saved);
  });
  const choose = (next: UnitPlace | null) => { setUnit(next); setPicked(cityOf(spot(next).cityCode)); setContact(spot(next).contact ?? ''); setAddress(spot(next).address ?? ''); };
  const changed = picked?.code !== current?.code || contact.trim() !== (spot(unit).contact ?? '') || address.trim() !== (spot(unit).address ?? '');
  const submit = (event: FormEvent) => { event.preventDefault(); if (picked && changed) void save(picked); };

  return <Dialog busy={busy} description="A cidade põe a empresa no mapa da operação. Nada muda para as pessoas da empresa." onClose={onClose} title={`Onde fica a ${company.name}`}>
    <form className="grid gap-4" noValidate onSubmit={submit}>
      <ErrorNote>{error}</ErrorNote>
      {units.length > 0 && <CityUnitField cities={cities} company={company} onChoose={choose} unit={unit} units={units} />}
      <CityPicker key={unit?.id ?? 'company'} cities={cities} id="company-city" onPick={setPicked} picked={picked} placeholder={current ? `${current.name}, ${current.uf}` : undefined} />
      {picked && <PickedCity city={picked} moving={picked.code !== current?.code} unit={!!unit} />}
      <Field hint="E-mail, telefone ou os dois, separados por vírgula." htmlFor="company-city-contact" label="Contato">
        <Input autoComplete="off" id="company-city-contact" maxLength={limits.contact} onChange={event => setContact(event.target.value)} placeholder="contato@empresa.com.br, (19) 3000-0000" value={contact} />
      </Field>
      <Field htmlFor="company-city-address" label="Endereço">
        <Input autoComplete="off" id="company-city-address" maxLength={limits.address} onChange={event => setAddress(event.target.value)} value={address} />
      </Field>
      <DialogActions>
        {current && <Button className="mr-auto" disabled={busy} onClick={() => void save(null)} type="button" variant="ghost">Tirar do mapa</Button>}
        <Button disabled={busy} onClick={onClose} type="button" variant="outline">Cancelar</Button>
        <Button disabled={busy || !picked || !changed} type="submit">{busy ? 'Salvando...' : 'Salvar'}</Button>
      </DialogActions>
    </form>
  </Dialog>;
}

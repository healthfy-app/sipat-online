import { useState, type FormEvent } from 'react';
import { registerMarketCompany, type MarketCompany } from '@/api';
import { Button } from '@/components/ui/button';
import { Dialog, DialogActions } from '@/components/ui/dialog';
import { Field } from '@/components/ui/field';
import { Input, Textarea } from '@/components/ui/input';
import { ErrorNote } from '@/components/ui/note';
import type { City } from './cities';
import { CityPicker } from './CityPicker';
import { getErrorMessage } from '@/lib/errorMessage';
import { limits } from '@/lib/limits';

/**
 * The operation writes down a company of the market: its name, its city, how many work there, how to reach it and where all of it
 * was read. The reference is not optional: a pin on the map always says where it comes from.
 */
export function MarketCompanyDialog({ cities, onClose, onSaved }: { cities: City[]; onClose: () => void; onSaved: (company: MarketCompany, city: City) => void }) {
  const [name, setName] = useState('');
  const [city, setCity] = useState<City | null>(null);
  const [people, setPeople] = useState('');
  const [contact, setContact] = useState('');
  const [address, setAddress] = useState('');
  const [source, setSource] = useState('');
  const [sourceUrl, setSourceUrl] = useState('');
  const [note, setNote] = useState('');
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState('');
  const ready = name.trim() !== '' && city !== null && source.trim() !== '';

  async function submit(event: FormEvent) {
    event.preventDefault();
    if (!ready || !city) return;
    setBusy(true); setError('');
    const draft = { name: name.trim(), cityCode: city.code, size: 'unknown' as const, employees: Number(people) || null, contact: contact.trim() || null, source: source.trim(), sourceUrl: sourceUrl.trim() || null, note: note.trim() || null, address: address.trim() || null };
    try {
      const { id } = await registerMarketCompany(draft);
      onSaved({ ...draft, id, registeredAt: new Date().toISOString() }, city);
    } catch (failure) {
      setError(getErrorMessage(failure));
      setBusy(false);
    }
  }

  return <Dialog busy={busy} description="Uma empresa que pode fazer SIPAT e ainda não é cliente. Ela aparece no mapa como uma bola amarela." onClose={onClose} title="Empresa para prospectar">
    <form className="grid gap-4" noValidate onSubmit={event => void submit(event)}>
      <ErrorNote>{error}</ErrorNote>
      <Field htmlFor="market-name" label="Nome da empresa">
        <Input autoComplete="off" data-autofocus id="market-name" maxLength={limits.marketName} onChange={event => setName(event.target.value)} value={name} />
      </Field>
      <CityPicker cities={cities} id="market-city" onPick={setCity} picked={city} />
      {city && <p className="m-0 rounded-md bg-muted px-3 py-2 text-sm" role="status">A empresa fica em <strong className="font-semibold" data-no-translate>{city.name}, {city.uf}</strong>.</p>}
      <Field hint="Deixe em branco se ainda não souber." htmlFor="market-people" label="Funcionários">
        <Input autoComplete="off" id="market-people" inputMode="numeric" maxLength={6} onChange={event => setPeople(event.target.value.replace(/\D/g, ''))} value={people} />
      </Field>
      <Field hint="E-mail, telefone ou os dois, separados por vírgula, como a empresa publicou." htmlFor="market-contact" label="Contato">
        <Input autoComplete="off" id="market-contact" maxLength={limits.marketContact} onChange={event => setContact(event.target.value)} placeholder="contato@empresa.com.br ou (19) 3000-0000" value={contact} />
      </Field>
      <Field htmlFor="market-address" label="Endereço">
        <Input autoComplete="off" id="market-address" maxLength={limits.address} onChange={event => setAddress(event.target.value)} value={address} />
      </Field>
      <Field hint="De onde veio a informação: quem publicou, o título e a data de acesso." htmlFor="market-source" label="Referência">
        <Textarea id="market-source" maxLength={limits.marketSource} onChange={event => setSource(event.target.value)} rows={2} value={source} />
      </Field>
      <Field htmlFor="market-source-url" label="Endereço da referência">
        <Input autoComplete="off" id="market-source-url" inputMode="url" maxLength={limits.marketSourceUrl} onChange={event => setSourceUrl(event.target.value)} placeholder="Cole o endereço da página" value={sourceUrl} />
      </Field>
      <Field htmlFor="market-note" label="Observação">
        <Textarea id="market-note" maxLength={limits.marketNote} onChange={event => setNote(event.target.value)} rows={2} value={note} />
      </Field>
      <DialogActions>
        <Button disabled={busy} onClick={onClose} type="button" variant="outline">Cancelar</Button>
        <Button disabled={busy || !ready} type="submit">{busy ? 'Salvando...' : 'Salvar empresa'}</Button>
      </DialogActions>
    </form>
  </Dialog>;
}

import { Plus, Search, Trash2 } from 'lucide-react';
import { useEffect, useState } from 'react';
import { listMarketCompanies, removeMarketCompany, type LastLetter, type MarketCompany, type MarketFilter } from '@/api';
import { Badge } from '@/components/ui/badge';
import { Button } from '@/components/ui/button';
import { Dialog, DialogActions } from '@/components/ui/dialog';
import { Input, NativeSelect } from '@/components/ui/input';
import { getErrorMessage } from '@/courseEditor/courseFormat';
import { whole } from '../format';
import type { City } from './cities';
import { ContactLines } from './ContactLines';
import type { LetterTarget } from './LetterDialog';
import { MarketPeople } from './MarketPeople';

const host = (url: string) => { try { return new URL(url).hostname.replace(/^www\./, ''); } catch { return url; } };
const typing = 300;
const money = new Intl.NumberFormat('pt-BR', { style: 'currency', currency: 'BRL', notation: 'compact', maximumFractionDigits: 1 });

/**
 * The companies of the market of the place that is open, one card each: who it is, where, how to reach it, and the
 * reference of where that was read. They are thousands, so they come from the server a page at a time, and only those of
 * the place on the map. The operation adds one here, takes one away and writes to it.
 */
export function MarketCompanies({ title, state, city, cityOf, letters, filter, version, onAdd, onRemoved, onWrite }: {
  title: string; state: number | null; city: number | null; cityOf: (code: number) => City | undefined; letters: Map<string, LastLetter>; filter: MarketFilter; version: number;
  onAdd: () => void; onRemoved: (company: MarketCompany) => void; onWrite: (target: LetterTarget) => void;
}) {
  const [typed, setTyped] = useState('');
  const [search, setSearch] = useState('');
  const [order, setOrder] = useState<'capital' | 'name'>('capital');
  const [page, setPage] = useState<{ total: number; items: MarketCompany[] } | null>(null);
  const [loading, setLoading] = useState(false);
  const [leaving, setLeaving] = useState<MarketCompany | null>(null);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState('');

  useEffect(() => {
    const timer = window.setTimeout(() => setSearch(typed.trim()), typing);
    return () => window.clearTimeout(timer);
  }, [typed]);

  useEffect(() => {
    let current = true;
    listMarketCompanies({ state, city, search, order, filter, skip: 0 }).then(
      found => { if (current) { setPage(found); setError(''); } },
      (failure: unknown) => { if (current) setError(getErrorMessage(failure)); });
    return () => { current = false; };
  }, [state, city, search, order, filter, version]);

  async function more() {
    if (!page) return;
    setLoading(true);
    try {
      const next = await listMarketCompanies({ state, city, search, order, filter, skip: page.items.length });
      // another place may have been opened meanwhile: then this page is of a list that is gone
      setPage(now => (now === page ? { total: next.total, items: [...page.items, ...next.items] } : now));
    } catch (failure) {
      setError(getErrorMessage(failure));
    } finally {
      setLoading(false);
    }
  }

  async function remove(company: MarketCompany) {
    setBusy(true); setError('');
    try {
      await removeMarketCompany(company.id);
      setLeaving(null);
      setPage(now => now && { total: now.total - 1, items: now.items.filter(item => item.id !== company.id) });
      onRemoved(company);
    } catch (failure) {
      setError(getErrorMessage(failure));
    } finally {
      setBusy(false);
    }
  }

  return <section aria-labelledby="map-prospects" className="flex min-h-0 flex-col gap-3 rounded-lg bg-card p-5 shadow-card">
    <div className="flex flex-wrap items-center gap-2">
      <h2 className="m-0 flex flex-1 items-center gap-2 text-base font-semibold" id="map-prospects">{title}{page && <Badge variant="outline">{whole(page.total)}</Badge>}</h2>
      <Button onClick={onAdd} size="sm" variant="outline"><Plus aria-hidden="true" />Adicionar empresa</Button>
    </div>
    <div className="flex gap-2">
      <label className="relative block min-w-0 flex-1">
        <span className="sr-only">Buscar pelo nome</span>
        <Search aria-hidden="true" className="pointer-events-none absolute left-3 top-1/2 size-4 -translate-y-1/2 text-muted-foreground" />
        <Input autoComplete="off" className="pl-9" onChange={event => setTyped(event.target.value)} placeholder="Buscar pelo nome" type="search" value={typed} />
      </label>
      <NativeSelect aria-label="Ordem da lista" className="w-auto shrink-0" onChange={event => setOrder(event.target.value as typeof order)} value={order}>
        <option value="capital">Maior capital</option>
        <option value="name">Nome</option>
      </NativeSelect>
    </div>
    {error && !leaving && <p className="m-0 rounded-md bg-destructive-soft px-3 py-2 text-sm font-medium text-destructive" role="alert">{error}</p>}
    {page && (page.items.length > 0
      ? <div className="min-h-0 overflow-y-auto pr-1 max-lg:max-h-[30rem]">
        <ul className="m-0 list-none divide-y divide-border p-0">
          {page.items.map(company => {
            const place = cityOf(company.cityCode);
            return <li className="grid gap-1.5 py-3" key={company.id}>
              <div className="flex min-w-0 items-start gap-2">
                <span className="grid min-w-0 flex-1 gap-0.5">
                  <strong className="truncate text-sm font-semibold" title={company.name}>{company.name}</strong>
                  <span className="text-xs text-muted-foreground">{[place && `${place.name}, ${place.uf}`, company.capital && `capital de ${money.format(company.capital)}`].filter(Boolean).join(' · ')}</span>
                  <MarketPeople company={company} onSaved={employees => setPage(now => now && { ...now, items: now.items.map(item => (item.id === company.id ? { ...item, employees, size: employees === null ? 'unknown' : item.size } : item)) })} />
                </span>
                <Button aria-label={`Tirar a ${company.name} da lista`} onClick={() => { setError(''); setLeaving(company); }} size="icon-sm" title="Tirar da lista" variant="ghost"><Trash2 aria-hidden="true" /></Button>
              </div>
              {company.note && <p className="m-0 text-xs leading-relaxed">{company.note}</p>}
              <ContactLines address={company.address} contact={company.contact} last={letters.get(company.id)} name={company.name}
                onWrite={() => onWrite({ id: company.id, name: company.name, isClient: false, contact: company.contact })} />
              <p className="m-0 text-xs leading-relaxed text-muted-foreground">
                <span className="font-semibold text-foreground">Referência.</span>{' '}{company.source}
                {company.sourceUrl && <>{' '}Disponível em:{' '}<a className="text-primary underline-offset-2 hover:underline" href={company.sourceUrl} rel="noreferrer" target="_blank">{host(company.sourceUrl)}</a>.</>}
              </p>
            </li>;
          })}
        </ul>
        {page.items.length < page.total && <Button className="my-2 w-full" disabled={loading} onClick={() => void more()} size="sm" variant="outline">{loading ? 'Carregando...' : `Mostrar mais (${whole(page.total - page.items.length)})`}</Button>}
      </div>
      : <p className="m-0 py-2 text-sm text-muted-foreground">{search ? 'Nenhuma empresa com esse nome aqui.' : Object.keys(filter).length > 0 ? 'Nenhuma empresa aqui com estes filtros.' : 'Nenhuma empresa anotada aqui ainda.'}</p>)}
    {leaving && <Dialog busy={busy} description="Ela sai do mapa e da lista para prospectar. As empresas clientes não mudam." onClose={() => setLeaving(null)} size="sm" title={`Tirar a ${leaving.name}?`}>
      {error && <p className="m-0 rounded-md bg-destructive-soft px-3 py-2 text-sm font-medium text-destructive" role="alert">{error}</p>}
      <DialogActions>
        <Button disabled={busy} onClick={() => setLeaving(null)} type="button" variant="outline">Cancelar</Button>
        <Button disabled={busy} onClick={() => void remove(leaving)} type="button" variant="destructive">{busy ? 'Tirando...' : 'Tirar da lista'}</Button>
      </DialogActions>
    </Dialog>}
  </section>;
}

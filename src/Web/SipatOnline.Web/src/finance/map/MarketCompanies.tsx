import { Mail, Phone, Plus, Trash2 } from 'lucide-react';
import { useState } from 'react';
import { removeMarketCompany, type MarketCompany } from '@/api';
import { Badge } from '@/components/ui/badge';
import { Button } from '@/components/ui/button';
import { Dialog, DialogActions } from '@/components/ui/dialog';
import { getErrorMessage } from '@/courseEditor/courseFormat';
import { cn } from '@/lib/utils';
import type { City } from './cities';

export interface PlacedMarketCompany { company: MarketCompany; city: City }

const sizes = { small: 'Pequena · 20 a 99 pessoas', medium: 'Média · 100 a 499 pessoas' };
const isMail = (contact: string) => /^[^\s@]+@[^\s@]+\.[^\s@]+$/.test(contact);
const dial = (contact: string) => contact.replace(/[^\d+]/g, '');
const host = (url: string) => { try { return new URL(url).hostname.replace(/^www\./, ''); } catch { return url; } };

/**
 * The companies of the market that are in view, one card each: who it is, how to reach it, and the reference of where
 * that was read, with its address. The operation adds one here and takes one away.
 */
export function MarketCompanies({ title, items, onAdd, onRemoved }: { title: string; items: PlacedMarketCompany[]; onAdd: () => void; onRemoved: (company: MarketCompany) => void }) {
  const [leaving, setLeaving] = useState<MarketCompany | null>(null);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState('');

  async function remove(company: MarketCompany) {
    setBusy(true); setError('');
    try {
      await removeMarketCompany(company.id);
      setLeaving(null);
      onRemoved(company);
    } catch (failure) {
      setError(getErrorMessage(failure));
    } finally {
      setBusy(false);
    }
  }

  return <section aria-labelledby="map-prospects" className="grid gap-2 rounded-lg bg-card p-5 shadow-card">
    <div className="flex flex-wrap items-center gap-2">
      <h2 className="m-0 flex flex-1 items-center gap-2 text-base font-semibold" id="map-prospects">{title}<Badge variant="outline">{items.length}</Badge></h2>
      <Button onClick={onAdd} size="sm" variant="outline"><Plus aria-hidden="true" />Adicionar empresa</Button>
    </div>
    {items.length > 0
      ? <ul className={cn('m-0 list-none divide-y divide-border p-0', items.length > 4 && 'max-h-[30rem] overflow-y-auto pr-1')}>
        {items.map(({ company, city }) => <li className="grid gap-1.5 py-3" key={company.id}>
          <div className="flex min-w-0 items-start gap-2">
            <span className="grid min-w-0 flex-1 gap-0.5">
              <strong className="truncate text-sm font-semibold">{company.name}</strong>
              <span className="text-xs text-muted-foreground">{city.name}, {city.uf} · {sizes[company.size]}</span>
            </span>
            <Button aria-label={`Tirar a ${company.name} do mercado`} onClick={() => { setError(''); setLeaving(company); }} size="icon-sm" title="Tirar do mercado" variant="ghost"><Trash2 aria-hidden="true" /></Button>
          </div>
          {company.contact && <a className="inline-flex w-fit max-w-full items-center gap-1.5 text-sm font-medium text-primary underline-offset-2 hover:underline"
            href={isMail(company.contact) ? `mailto:${company.contact}` : `tel:${dial(company.contact)}`}>
            {isMail(company.contact) ? <Mail aria-hidden="true" className="size-3.5 shrink-0" /> : <Phone aria-hidden="true" className="size-3.5 shrink-0" />}
            <span className="truncate">{company.contact}</span>
          </a>}
          {company.note && <p className="m-0 text-xs leading-relaxed">{company.note}</p>}
          <p className="m-0 text-xs leading-relaxed text-muted-foreground">
            <span className="font-semibold text-foreground">Referência.</span>{' '}{company.source}
            {company.sourceUrl && <>{' '}Disponível em:{' '}<a className="text-primary underline-offset-2 hover:underline" href={company.sourceUrl} rel="noreferrer" target="_blank">{host(company.sourceUrl)}</a>.</>}
          </p>
        </li>)}
      </ul>
      : <p className="m-0 py-2 text-sm text-muted-foreground">Nenhuma empresa do mercado aqui ainda.</p>}
    {leaving && <Dialog busy={busy} description="Ela sai do mapa do mercado. As empresas clientes não mudam." onClose={() => setLeaving(null)} size="sm" title={`Tirar a ${leaving.name}?`}>
      {error && <p className="m-0 rounded-md bg-destructive-soft px-3 py-2 text-sm font-medium text-destructive" role="alert">{error}</p>}
      <DialogActions>
        <Button disabled={busy} onClick={() => setLeaving(null)} type="button" variant="outline">Cancelar</Button>
        <Button disabled={busy} onClick={() => void remove(leaving)} type="button" variant="destructive">{busy ? 'Tirando...' : 'Tirar do mercado'}</Button>
      </DialogActions>
    </Dialog>}
  </section>;
}

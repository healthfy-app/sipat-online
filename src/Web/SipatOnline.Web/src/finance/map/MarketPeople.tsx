import { Pencil } from 'lucide-react';
import { useState, type FormEvent } from 'react';
import { changeMarketEmployees, type MarketCompany } from '@/api';
import { Button } from '@/components/ui/button';
import { Input } from '@/components/ui/input';
import { getErrorMessage } from '@/courseEditor/courseFormat';
import { plural } from '../format';
import { marketSizes } from './marketNumbers';

/** How many people work at a company. No public list says it, so the operation writes it here once it learns the number. */
export function MarketPeople({ company, onSaved }: { company: MarketCompany; onSaved: (employees: number | null) => void }) {
  const [typed, setTyped] = useState<string | null>(null);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState('');
  const id = `people-${company.id}`;

  async function save(event: FormEvent) {
    event.preventDefault();
    const employees = Number(typed) || null;
    setBusy(true); setError('');
    try {
      await changeMarketEmployees(company.id, employees);
      onSaved(employees); setTyped(null);
    } catch (failure) {
      setError(getErrorMessage(failure));
    } finally {
      setBusy(false);
    }
  }

  if (typed === null) return <button aria-label={`Anotar quantos funcionários a ${company.name} tem`} onClick={() => setTyped(company.employees ? String(company.employees) : '')} title="Anotar funcionários" type="button"
    className="inline-flex min-h-0 w-fit cursor-pointer items-center gap-1.5 rounded-sm border-0 bg-transparent p-0 text-xs text-muted-foreground transition-colors duration-150 hover:text-foreground">
    {company.employees ? plural(company.employees, 'funcionário', 'funcionários') : marketSizes[company.size]}<Pencil aria-hidden="true" className="size-3" />
  </button>;

  return <form className="flex flex-wrap items-center gap-1.5 py-1" noValidate onSubmit={event => void save(event)}>
    <label className="text-xs font-medium" htmlFor={id}>Funcionários</label>
    <Input autoComplete="off" autoFocus className="h-8 min-h-8 w-20 tabular-nums" id={id} inputMode="numeric" maxLength={6} onChange={event => setTyped(event.target.value.replace(/\D/g, ''))} value={typed} />
    <Button disabled={busy} size="sm" type="submit">{busy ? 'Salvando...' : 'Salvar'}</Button>
    <Button disabled={busy} onClick={() => setTyped(null)} size="sm" type="button" variant="ghost">Cancelar</Button>
    {error && <p className="m-0 w-full text-xs font-medium text-destructive" role="alert">{error}</p>}
  </form>;
}

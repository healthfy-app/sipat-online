import { useEffect, useEffectEvent, useState } from 'react';
import CompanyAvatar from '@/companies/CompanyAvatar';
import { Badge } from '@/components/ui/badge';
import { Field } from '@/components/ui/field';
import { NativeSelect } from '@/components/ui/input';
import { sayError } from '@/lib/errorMessage';

/** What a page of the partner loaded: nothing yet, the rows, or why it could not. */
type Loaded<T> = { state: 'loading' } | { state: 'done'; value: T } | { state: 'failed'; error: string };

/** Loads once (again when `key` changes); a page left before the answer keeps nothing of it. */
export function useLoaded<T>(load: () => Promise<T>, key: string): Loaded<T> {
  const [loaded, setLoaded] = useState<Loaded<T>>({ state: 'loading' });
  // the key says when to load again; the function is a new one at every render
  const read = useEffectEvent(load);
  useEffect(() => {
    let current = true;
    setLoaded({ state: 'loading' });
    read().then(
      value => { if (current) setLoaded({ state: 'done', value }); },
      (failure: unknown) => { if (current) setLoaded({ state: 'failed', error: sayError(failure) }); });
    return () => { current = false; };
  }, [key]);
  return loaded;
}

/** A company in a row: its logo and name, and a mark when it is no longer active. */
export function CompanyName({ name, logo, active = true }: { name: string; logo: string | null; active?: boolean }) {
  return <span className="flex min-w-0 items-center gap-3">
    <CompanyAvatar className="size-9 shrink-0 max-sm:hidden" logo={logo} name={name} />
    <span className="grid min-w-0 justify-items-start gap-1">
      <strong className="font-medium wrap-anywhere" data-no-translate>{name}</strong>
      {!active && <Badge variant="neutral">Inativa</Badge>}
    </span>
  </span>;
}

/** The choice of one company of the partner, or all of them. */
export function CompanyFilter({ id, companies, value, onChange }: {
  id: string; companies: { id: string; name: string }[]; value: string; onChange: (value: string) => void;
}) {
  return <Field className="min-w-52 flex-1 sm:max-w-xs" htmlFor={id} label="Empresa">
    <NativeSelect id={id} onChange={event => onChange(event.target.value)} value={value}>
      <option value="">Todas as empresas</option>
      {companies.map(company => <option data-no-translate key={company.id} value={company.id}>{company.name}</option>)}
    </NativeSelect>
  </Field>;
}

import { Search } from 'lucide-react';
import { Input } from '@/components/ui/input';

/** The search over a list of records. */
export function RecordSearch({ label, value, onChange }: { label: string; value: string; onChange: (typed: string) => void }) {
  return (
    <label className="relative block">
      <span className="sr-only">{label}</span>
      <Search aria-hidden="true" className="pointer-events-none absolute left-3 top-1/2 size-4 -translate-y-1/2 text-muted-foreground" />
      <Input className="pl-9" onChange={event => onChange(event.target.value)} placeholder={label} type="search" value={value} />
    </label>
  );
}

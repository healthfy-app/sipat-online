import { Search } from 'lucide-react';
import { Input } from '@/components/ui/input';

/** With fewer lines than this everything is in sight, and there is nothing to look for. */
export const worthSearching = (lines: number) => lines > 8;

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

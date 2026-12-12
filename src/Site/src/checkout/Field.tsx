import type { ReactNode } from 'react';
import { errorText } from '../components/ui';

/** A field of the purchase: its label, what goes in it, and under it the error, or else the hint. */
export function Field({ id, label, error, hint, children }: { id: string; label: string; error?: string; hint?: string; children: ReactNode }) {
  return (
    <div className="flex flex-col gap-2">
      <label htmlFor={id} className="text-sm font-bold">{label}</label>
      {children}
      {error
        ? <p id={`${id}-erro`} className={errorText}>{error}</p>
        : hint && <p id={`${id}-dica`} className="text-[13px] text-muted">{hint}</p>}
    </div>
  );
}

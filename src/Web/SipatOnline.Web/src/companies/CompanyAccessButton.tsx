import { CalendarClock } from 'lucide-react';
import { useState } from 'react';
import { daysUntil, termText, warningDays } from '@/access/dates';
import { cn } from '@/lib/utils';
import CompanyAccessDialog from './CompanyAccessDialog';

/** The last day of the company, for the operator: the words of the list, and a click opens the window where it is changed. */
export default function CompanyAccessButton({ companyId, companyName, accessUntil, isDemo = false, onChanged }: {
  companyId: string; companyName: string; accessUntil: string | null; isDemo?: boolean; onChanged: (accessUntil: string | null) => void;
}) {
  const [open, setOpen] = useState(false);
  const left = accessUntil ? daysUntil(accessUntil) : null;
  return <>
    <button aria-label={`Prazo de uso da empresa: ${termText(accessUntil)}. Alterar`} className={cn('m-0 inline-flex cursor-pointer items-center gap-1 border-0 bg-transparent p-0 text-xs hover:underline',
      left === null ? 'text-muted-foreground' : left < 0 ? 'font-medium text-destructive' : left <= warningDays ? 'font-medium text-warning' : 'text-muted-foreground')} onClick={() => setOpen(true)} type="button">
      <CalendarClock aria-hidden="true" className="size-3.5 shrink-0" />{termText(accessUntil)}
    </button>
    {open && <CompanyAccessDialog accessUntil={accessUntil} companyId={companyId} companyName={companyName} isDemo={isDemo} onClose={() => setOpen(false)} onSaved={day => { onChanged(day); setOpen(false); }} />}
  </>;
}

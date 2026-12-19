import { CalendarClock, Lock } from 'lucide-react';
import { useState } from 'react';
import { Button } from '@/components/ui/button';
import { getErrorMessage } from '@/courseEditor/courseFormat';
import { usePlan } from '@/plans/PlanContext';
import { useLeaving } from '@/lib/leaving';
import { dayLabel, warningDays } from './dates';
import { startRenewal } from './renew';

/**
 * Across the top of the company's pages: the last 7 days say when the SIPAT closes, and once closed the strip stays,
 * saying the reports and certificates are still there. "Fazer outra SIPAT" starts the renewal (the operation has its own way, so no button).
 */
export default function AccessStrip() {
  const { accessDay, access, buys, operator } = usePlan();
  const [busy, setBusy] = useLeaving();
  const [error, setError] = useState('');
  const { closed, daysLeft } = access;
  if (!accessDay || (!closed && (daysLeft === null || daysLeft > warningDays))) return null;
  const renew = async () => {
    setBusy(true); setError('');
    try { await startRenewal(); } catch (failure) { setError(getErrorMessage(failure)); setBusy(false); }
  };
  const Icon = closed ? Lock : CalendarClock;
  return <aside aria-label={closed ? 'SIPAT encerrada' : 'SIPAT perto do fim'} className="flex flex-wrap items-center gap-x-4 gap-y-2 rounded-xl border border-border bg-muted/60 px-4 py-3" role="status">
    <Icon aria-hidden="true" className="size-4 shrink-0 text-muted-foreground" />
    <p className="m-0 min-w-0 flex-[1_1_18rem] text-sm leading-snug text-foreground">
      {closed
        ? `SIPAT encerrada em ${dayLabel(accessDay)} · os relatórios e certificados ficam guardados aqui.`
        : `Sua SIPAT fica aberta até ${dayLabel(accessDay)}. Depois disso, os relatórios e certificados continuam aqui para você.`}
    </p>
    {buys && !operator && <Button disabled={busy} onClick={() => void renew()} size="sm">Fazer outra SIPAT</Button>}
    {error && <p className="m-0 basis-full text-sm font-medium text-destructive" role="alert">{error}</p>}
  </aside>;
}

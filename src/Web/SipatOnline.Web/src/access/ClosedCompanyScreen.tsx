import { Lock } from 'lucide-react';
import type { ReactNode } from 'react';
import { Button } from '@/components/ui/button';
import { dayLabel } from './dates';

/**
 * What a collaborator or coordinator sees once the company's SIPAT is over: only the administrators come in after that.
 * It stands in place of the whole portal, so a session left open at the turn of the day ends on a clear message and not on an error.
 */
export default function ClosedCompanyScreen({ company, accessUntil, identity, onSignOut }: {
  company: string; accessUntil?: string | null; identity?: ReactNode; onSignOut: () => void;
}) {
  return <main className="grid min-h-dvh place-items-center bg-background px-4 py-10">
    <section aria-labelledby="closed-company" className="grid w-[min(28rem,100%)] justify-items-center gap-4 rounded-2xl border border-border bg-card px-6 py-8 text-center shadow-card">
      {identity}
      <span aria-hidden="true" className="grid size-12 place-items-center rounded-full bg-muted text-muted-foreground"><Lock className="size-5" /></span>
      <h1 className="m-0 text-xl leading-snug font-semibold tracking-tight" id="closed-company">
        {accessUntil ? `A SIPAT da ${company} terminou em ${dayLabel(accessUntil)}.` : `A SIPAT da ${company} terminou.`}
      </h1>
      <p className="m-0 text-sm leading-relaxed text-muted-foreground">Para ver os relatórios e certificados, fale com a pessoa que administra a SIPAT na sua empresa.</p>
      <Button onClick={onSignOut} variant="outline">Sair</Button>
    </section>
  </main>;
}

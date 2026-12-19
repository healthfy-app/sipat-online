import { Lock } from 'lucide-react';
import type { ReactNode } from 'react';
import { Button } from '@/components/ui/button';
import { dayLabel } from './dates';
import OwnCertificates from './OwnCertificates';

/**
 * What a collaborator or coordinator sees once the company's SIPAT is over, in place of the whole portal: when it ended
 * and, for who is signed in, their own certificates to see and download. A session the server no longer answers (it has
 * no certificates to show) gets only the message, so it ends on clear words and not on an error.
 */
export default function ClosedCompanyScreen({ company, accessUntil, identity, onSignOut, certificates = false }: {
  company: string; accessUntil?: string | null; identity?: ReactNode; onSignOut: () => void;
  /** The person is signed in: their certificates are listed. */ certificates?: boolean;
}) {
  return <main className="grid min-h-dvh place-items-center bg-background px-4 py-10">
    <section aria-labelledby="closed-company" className="grid w-[min(34rem,100%)] justify-items-center gap-4 rounded-2xl border border-border bg-card px-6 py-8 text-center shadow-card motion-safe:animate-arrive max-sm:px-4">
      {identity}
      {!certificates && <span aria-hidden="true" className="grid size-12 place-items-center rounded-full bg-muted text-muted-foreground"><Lock className="size-5" /></span>}
      <div className="grid gap-1.5">
        <h1 className="m-0 text-xl leading-snug font-semibold tracking-tight text-balance" id="closed-company">
          {accessUntil ? `A SIPAT da ${company} terminou em ${dayLabel(accessUntil)}.` : `A SIPAT da ${company} terminou.`}
        </h1>
        <p className="m-0 text-sm leading-relaxed text-muted-foreground">
          {certificates ? 'Os treinamentos fecharam, mas os seus certificados continuam guardados aqui.'
            : 'Entre de novo para ver e baixar os seus certificados.'}
        </p>
      </div>
      {certificates && <OwnCertificates />}
      <Button onClick={onSignOut} variant="outline">Sair</Button>
    </section>
  </main>;
}

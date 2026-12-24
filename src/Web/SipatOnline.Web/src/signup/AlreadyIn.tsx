import { useState } from 'react';
import { Link } from 'react-router-dom';
import type { IdentitySession, TenantBranding } from '@/api';
import { cn } from '@/lib/utils';
import { failure, mainButton, quietOnWhite } from './look';
import { Actions, Company, Stage } from './SignupStage';
import { firstName } from './signupSteps';
import { say } from './signupTalk';

/** Someone is signed in on this device: a shared tablet, or the person themselves opening the link again. */
export default function AlreadyIn({ tenant, session, landing, onSignOut }: { tenant: TenantBranding; session: IdentitySession; landing: (session: IdentitySession) => string; onSignOut: () => Promise<void> }) {
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState('');
  return <Stage title="Este aparelho já tem alguém conectado" top={<Company tenant={tenant} />}>
    <p className="m-0 text-[1.0625rem] leading-relaxed">Você está usando o acesso de <strong data-no-translate>{session.displayName}</strong>.</p>
    {error && <p className={cn(failure, 'mt-4')} role="alert">{error}</p>}
    <Actions>
      <Link className={mainButton} to={landing(session)}><span>Continuar como <span data-no-translate>{firstName(session.displayName)}</span></span></Link>
      <button className={quietOnWhite} disabled={busy} type="button" onClick={() => {
        setBusy(true);
        onSignOut().catch((failed: unknown) => setError(say(failed))).finally(() => setBusy(false));
      }}>{busy ? 'Saindo…' : 'Sair e cadastrar outra pessoa'}</button>
    </Actions>
  </Stage>;
}

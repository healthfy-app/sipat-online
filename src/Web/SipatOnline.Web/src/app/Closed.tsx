import { Link } from 'react-router-dom';
import type { IdentitySession } from '../api';
import { Button } from '../components/ui/button';
import { getLandingPage } from './companyAccess';

/** A page that is not theirs: it says whose it is and the way back. Never an empty screen. */
export function Closed({ session }: { session: IdentitySession | null }) {
  const coordinates = !!session && session.can.manage && !session.can.wholeCompany;
  return (
    <div className="flex max-w-[42.5rem] items-start gap-[0.9375rem] rounded-[0.625rem] border border-border bg-card p-[1.5625rem] max-[681px]:p-[1.1875rem]" role="alert">
      <span className="grid size-[1.9375rem] flex-[0_0_1.9375rem] place-items-center rounded-[0.625rem] bg-accent text-[0.85rem] font-bold text-primary-strong" aria-hidden="true">!</span>
      <div className="grid justify-items-start gap-3">
        <div>
          <h2 className="mt-[3px] mb-2 text-[1rem]">{coordinates ? 'Esta página é do administrador da empresa' : 'Acesso não autorizado'}</h2>
          <p className="mb-[0.8125rem] text-[0.85rem] leading-[1.6] text-muted-foreground">{coordinates ? 'Você cuida da sua unidade; esta parte é da empresa inteira.' : 'Seu perfil não tem permissão para acessar esta área.'}</p>
        </div>
        {session && <Button asChild variant="outline"><Link to={getLandingPage(session)}>Voltar</Link></Button>}
      </div>
    </div>
  );
}

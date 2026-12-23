import { Link } from 'react-router-dom';
import type { IdentitySession } from '../api';
import { Button } from '../components/ui/button';
import { getLandingPage } from './companyAccess';

/** A page that is not theirs: it says whose it is and the way back. Never an empty screen. */
export function Closed({ session }: { session: IdentitySession | null }) {
  const coordinates = !!session && session.can.manage && !session.can.wholeCompany;
  return (
    <div className="notice-card" role="alert">
      <span className="notice-icon" aria-hidden="true">!</span>
      <div className="grid justify-items-start gap-3">
        <div>
          <h2>{coordinates ? 'Esta página é do administrador da empresa' : 'Acesso não autorizado'}</h2>
          <p>{coordinates ? 'Você cuida da sua unidade; esta parte é da empresa inteira.' : 'Seu perfil não tem permissão para acessar esta área.'}</p>
        </div>
        {session && <Button asChild variant="outline"><Link to={getLandingPage(session)}>Voltar</Link></Button>}
      </div>
    </div>
  );
}

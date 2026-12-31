import { Link } from 'react-router-dom';
import { isObserving } from '@/observer/observerPaths';
import { CompanyStrip, companyStripButton } from '@/shell/CompanyStrip';

/** Over a company's panel while the operation is in it: as its administrator, or seeing the trainings as its people do, and the way out of each. */
export function OperatorStrip({ company, pathname, onReturn }: { company: string; pathname: string; onReturn: () => void }) {
  if (isObserving(pathname)) {
    return <CompanyStrip note="Pode assistir, jogar e curtir: nada fica registrado." who={`Modo observador · Vendo ${company} como colaborador`}>
      <Link className={companyStripButton} to="/admin/dashboard">Sair do modo observador</Link>
    </CompanyStrip>;
  }
  return <CompanyStrip note="Você está agindo em nome desta empresa." who={`Modo operador · Administrando ${company}`}>
    <a className={companyStripButton} href="/platform" onClick={onReturn}>Voltar à plataforma</a>
  </CompanyStrip>;
}

import { leavePartnerCompany } from './partnerMode';

/** Over the company's panel while the partner's manager is in it: whose company, and the way back to the partner's. */
export default function PartnerCompanyBanner({ company }: { company: string }) {
  return (
    <aside aria-label="Modo de administração da empresa" className="company-context-banner" role="status">
      <span>
        <strong>Parceiro · Administrando {company}</strong>
        <span> · Comentários, curtidas e chat só para ler.</span>
      </span>
      <button className="button button-secondary company-context-return" onClick={leavePartnerCompany} type="button">Voltar ao painel</button>
    </aside>
  );
}

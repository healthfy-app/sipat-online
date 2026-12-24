import { CompanyStrip, companyStripButton } from '@/shell/CompanyStrip';
import { leavePartnerCompany } from './partnerMode';

/** Over the company's panel while the partner's manager is in it: whose company, and the way back to the partner's. */
export default function PartnerCompanyBanner({ company }: { company: string }) {
  return (
    <CompanyStrip note="Comentários, curtidas e chat só para ler." who={`Parceiro · Administrando ${company}`}>
      <button className={companyStripButton} onClick={leavePartnerCompany} type="button">Voltar ao painel</button>
    </CompanyStrip>
  );
}

import { Building2, Eye, Link2, UserPlus, Users, X } from 'lucide-react';
import { Link } from 'react-router-dom';
import type { PlatformCompanyOverview } from '@/api';
import { companyAddress } from '@/addresses';
import CompanyAvatar from '@/companies/CompanyAvatar';
import { Button } from '@/components/ui/button';
import { DrillNumber } from '@/drill/DrillNumber';
import { cnpjText } from '@/finance/format';
import { plural } from '@/lib/format';
import type { PartnerOverview } from './api';

/** The companies a partner takes care of: each one opens at its page, and can be taken out of the partner. */
function Companies({ partner, companies, onUnlink }: { partner: string; companies: readonly PlatformCompanyOverview[]; onUnlink: (company: PlatformCompanyOverview) => void }) {
  return (
    <ul aria-label={`Empresas da ${partner}`} className="m-0 flex list-none flex-wrap gap-2 border-t border-border p-0 pt-4">
      {companies.map(company => (
        <li className="flex items-center gap-2 rounded-full bg-muted py-1 pr-1 pl-1.5 text-sm" key={company.id}>
          <CompanyAvatar className="size-6 rounded-full p-0.5 text-[0.625rem]" logo={company.logoReference} name={company.name} />
          <Link className="font-medium text-foreground underline-offset-2 hover:underline" data-no-translate to={`/platform/companies/${company.id}`}>{company.name}</Link>
          <button aria-label={`Desvincular ${company.name}`} className="grid size-6 cursor-pointer place-items-center rounded-full border-0 bg-transparent text-muted-foreground hover:bg-card hover:text-destructive"
            onClick={() => onUnlink(company)} title="Desvincular do parceiro" type="button"><X aria-hidden="true" className="size-3.5" /></button>
        </li>
      ))}
    </ul>
  );
}

/**
 * A partner on the operation's list, wide and alone on its line: who it is, its numbers (its people and its managers open
 * who they are; its companies are right under), what the operation does about it and the way to see its panel as it does.
 */
export default function PlatformPartnerCard({ partner, companies, onPeople, onManagers, onAddManager, onLink, onUnlink }: {
  partner: PartnerOverview; companies: readonly PlatformCompanyOverview[]; onPeople: () => void; onManagers: () => void;
  onAddManager: () => void; onLink: () => void; onUnlink: (company: PlatformCompanyOverview) => void;
}) {
  return (
    <article aria-label={partner.name} className="grid gap-4 rounded-2xl bg-card p-5 shadow-card" data-no-translate="hints">
      <div className="flex flex-wrap items-center gap-x-6 gap-y-3">
        <CompanyAvatar className="size-14 rounded-xl p-1.5 text-base" logo={partner.logoReference} name={partner.name} />
        <div className="grid min-w-0 flex-[1_1_14rem] gap-0.5">
          <div className="flex flex-wrap items-center gap-2">
            <h2 className="m-0 truncate text-lg font-semibold tracking-tight" data-no-translate>{partner.name}</h2>
            {!partner.isActive && <span className="rounded-full bg-muted px-2 py-0.5 text-xs font-semibold text-muted-foreground">Inativo</span>}
          </div>
          <p className="m-0 truncate text-sm text-muted-foreground">
            {companyAddress(partner.key).replace(/^https?:\/\//, '')}{partner.cnpj && ` · CNPJ ${cnpjText(partner.cnpj)}`}
          </p>
        </div>
        <p className="m-0 flex flex-wrap gap-x-5 gap-y-1 text-sm text-muted-foreground">
          <span className="flex items-center gap-1.5"><Building2 aria-hidden="true" className="size-4" />{plural(partner.companies, 'empresa', 'empresas')}</span>
          <span className="flex items-center gap-1.5">
            <Users aria-hidden="true" className="size-4" />
            <DrillNumber onOpen={onPeople} says="Ver as pessoas" value={partner.people}>{plural(partner.people, 'pessoa', 'pessoas')}</DrillNumber>
          </span>
          <DrillNumber onOpen={onManagers} says="Ver os gestores" value={partner.managers}>{plural(partner.managers, 'gestor', 'gestores')}</DrillNumber>
        </p>
        <div className="flex flex-wrap gap-2 max-sm:w-full max-sm:[&>*]:flex-1">
          <Button asChild variant="outline"><Link to={`/platform/parceiros/${partner.id}/ver`}><Eye aria-hidden="true" />Ver como o parceiro</Link></Button>
          <Button onClick={onAddManager} variant="outline"><UserPlus aria-hidden="true" />Gestor</Button>
          <Button onClick={onLink} variant="outline"><Link2 aria-hidden="true" />Vincular empresa</Button>
        </div>
      </div>
      {companies.length > 0 && <Companies companies={companies} onUnlink={onUnlink} partner={partner.name} />}
    </article>
  );
}

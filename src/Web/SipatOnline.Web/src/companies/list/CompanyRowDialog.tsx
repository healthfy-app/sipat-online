import { dayLabel } from '@/access/dates';
import type { PlatformCompanyOverview } from '@/api';
import AddAdministratorDialog from '@/companies/AddAdministratorDialog';
import CompanyAccessDialog from '@/companies/CompanyAccessDialog';
import CompanyContractDialog from './CompanyContractDialog';
import CompanyPlanDialog from '@/companies/plan/CompanyPlanDialog';
import CompanyStatusDialog from '@/companies/CompanyStatusDialog';
import PeopleLimitDialog, { limitText } from '@/companies/plan/PeopleLimitDialog';

/** The window a line of the list opened, and of which company. */
export type CompanyWindow = { what: 'admin' | 'contract' | 'plan' | 'limit' | 'access' | 'status'; company: PlatformCompanyOverview };

type Props = {
  open: CompanyWindow | null;
  onClose: () => void;
  onNotice: (notice: string) => void;
  reload: () => Promise<void>;
};

/** What the operator changes of one company from its line: each window says what was done and the list is read again. */
export default function CompanyRowDialog({ open, onClose, onNotice, reload }: Props) {
  if (!open) return null;
  const { what, company } = open;

  /** Tells what was done, closes the window and reads the list again. */
  const done = (notice: string) => { onNotice(notice); onClose(); void reload(); };

  switch (what) {
    case 'admin': return (
      <AddAdministratorDialog
        companyId={company.id}
        companyName={company.name}
        onClose={onClose}
        onCreated={async (administrator) => {
          onClose();
          onNotice(`${administrator.displayName} agora administra a ${company.name}.`);
          await reload();
        }}
      />
    );
    case 'contract': return (
      <CompanyContractDialog
        company={company}
        onChanged={(plan, limit) => done(`${company.name}: plano ${plan}, ${limitText(limit)}.`)}
        onClose={(changed) => {
          onClose();
          if (changed) void reload();
        }}
      />
    );
    case 'plan': return (
      <CompanyPlanDialog
        companyId={company.id}
        companyName={company.name}
        onChanged={(plan) => done(`${company.name} agora está no plano ${plan}.`)}
        onClose={onClose}
        plan={company.plan}
      />
    );
    case 'limit': return (
      <PeopleLimitDialog
        company={company}
        named
        onChanged={(limit) => done(`${company.name}: ${limitText(limit)}.`)}
        onClose={onClose}
      />
    );
    case 'access': return (
      <CompanyAccessDialog
        accessUntil={company.accessUntil ?? null}
        companyId={company.id}
        companyName={company.name}
        isDemo={company.isDemo}
        onClose={onClose}
        onSaved={(day) => done(day ? `${company.name}: aberta até ${dayLabel(day)}.` : `${company.name}: sem prazo.`)}
      />
    );
    case 'status': return <CompanyStatusDialog company={company} onChanged={done} onClose={onClose} />;
  }
}

import type { PlatformCompanyOverview } from '@/api';
import CompanyAvatar from '@/companies/CompanyAvatar';
import { PeopleCount } from '@/companies/plan/PeopleLimitDialog';
import { RecordList } from '@/drill/RecordList';
import type { RecordColumn } from '@/drill/RecordTable';

/** A company and how many people it has. */
export type CountedCompany = Pick<PlatformCompanyOverview, 'id' | 'name' | 'logoReference' | 'employeeCount' | 'maxPeople'>;

const words = (company: CountedCompany) => [company.name];
const columns: RecordColumn<CountedCompany, 'company' | 'people'>[] = [
  {
    key: 'company', label: 'Empresa', by: company => company.name,
    show: company => <span className="flex min-w-0 items-center gap-2.5">
      <CompanyAvatar className="size-7 text-xs" logo={company.logoReference} name={company.name} />
      <strong className="font-semibold [overflow-wrap:anywhere]" data-no-translate>{company.name}</strong>
    </span>,
  },
  { key: 'people', label: 'Participantes', by: company => company.employeeCount, show: company => <PeopleCount company={company} />, first: 'descending', className: 'text-right' },
];

/** The companies a count of people adds up, the one with the most first; one without anybody adds nothing. */
export function PeopleByCompany({ companies, onOpen }: { companies: readonly CountedCompany[]; onOpen: (companyId: string) => void }) {
  return <RecordList columns={columns} empty="Ninguém com acesso ativo." find="Buscar empresa" label="Participantes de cada empresa" onOpen={company => onOpen(company.id)}
    rows={companies.filter(company => company.employeeCount > 0)} start="people" words={words} />;
}

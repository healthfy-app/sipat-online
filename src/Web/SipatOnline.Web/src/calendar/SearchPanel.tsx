import { useCallback } from 'react';
import { findCalendarCompanies, type CalendarChoice } from '@/api';
import { ErrorNote } from '@/components/ui/note';
import { useKeptAnswers } from '@/lib/useKeptAnswers';
import { CompanyLine, SidePanel, Waiting } from './SidePanel';

/**
 * The companies a search found, among the ones the calendar shows: choosing one leaves it alone on it. While a name is
 * being written the companies of the letters before stay where they are, until the ones of the new letters come.
 */
export function SearchPanel({ search, choice, onCompany }: { search: string; choice: CalendarChoice; onCompany: (id: string) => void }) {
  const { answer, answered, behind, down, load } = useKeptAnswers(`${choice.drafts} ${choice.demos} ${search}`, useCallback(() => findCalendarCompanies(search, choice), [search, choice]));
  // a search that did not come says why, in the place of what another search found
  const found = down && behind ? null : answer;
  const total = found?.total ?? 0;
  const more = found ? total - found.companies.length : 0;
  const counted = total === 0 ? 'Nenhuma empresa com treinamento tem esse nome.' : total === 1 ? '1 empresa' : `${total} empresas`;
  return (
    <SidePanel
      behind={behind}
      foot={more > 0 && <p className="m-0 px-2 text-xs text-muted-foreground">{`E mais ${more}. Escreva mais uma parte do nome.`}</p>}
      note={found ? counted : !down && <Waiting>Buscando...</Waiting>}
      subject={answered}
      title="Empresas encontradas"
    >
      {down ? <ErrorNote retry={load}>{down}</ErrorNote> : null}
      {found && total > 0 ? <ul className="m-0 grid list-none p-0">{found.companies.map(company => <CompanyLine company={company} key={company.id} onCompany={onCompany} />)}</ul> : null}
    </SidePanel>
  );
}

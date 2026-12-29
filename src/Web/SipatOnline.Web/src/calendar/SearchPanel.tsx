import { useCallback } from 'react';
import { findCalendarCompanies } from '@/api';
import { ErrorNote } from '@/components/ui/note';
import { useLoaded } from '@/lib/useLoaded';
import { CompanyLine, SidePanel } from './SidePanel';

/** The companies a search found: choosing one leaves it alone on the calendar. */
export function SearchPanel({ search, onCompany }: { search: string; onCompany: (id: string) => void }) {
  const { answer, down, load } = useLoaded(useCallback(() => findCalendarCompanies(search), [search]));
  const more = answer ? answer.total - answer.companies.length : 0;
  const note = down ? undefined : !answer ? 'Buscando...' : answer.total === 0 ? 'Nenhuma empresa com treinamento tem esse nome.' : undefined;
  return (
    <SidePanel note={note} title="Empresas encontradas">
      <ErrorNote retry={load}>{down}</ErrorNote>
      {answer && answer.total > 0 && <ul className="m-0 grid list-none p-0">{answer.companies.map(company => <CompanyLine company={company} key={company.id} onCompany={onCompany} />)}</ul>}
      {more > 0 && <p className="m-0 px-2 text-xs text-muted-foreground">{`E mais ${more}. Escreva mais uma parte do nome.`}</p>}
    </SidePanel>
  );
}

import { useCallback, useMemo } from 'react';
import { useNavigate } from 'react-router-dom';
import { getSipatCalendar, type CalendarChoice, type CalendarCompany } from '@/api';
import CompanyAvatar from '@/companies/CompanyAvatar';
import { Arriving } from '@/drill/Arriving';
import { DrillPanel, type DrillView } from '@/drill/DrillPanel';
import { countColumn } from '@/drill/recordColumns';
import { RecordList } from '@/drill/RecordList';
import type { RecordColumn } from '@/drill/RecordTable';
import type { Drill } from '@/drill/useDrill';
import { useLoaded } from '@/lib/useLoaded';
import { entriesOf, type Entry } from '../calendarModel';
import { periodLabel } from '../calendarWords';
import { companiesKind, trainingsKind } from './yearSteps';

interface InYear extends CalendarCompany { trainings: number }
interface TrainingLine extends Entry { id: string }

const whose = (company: CalendarCompany) => (
  <span className="flex min-w-0 items-center gap-2.5">
    <CompanyAvatar className="size-7 text-xs" logo={company.logoReference} name={company.name} />
    <strong className="font-semibold wrap-anywhere" data-no-translate>{company.name}</strong>
  </span>
);

const ofCompanies: readonly RecordColumn<InYear, 'company' | 'trainings'>[] = [
  { key: 'company', label: 'Empresa', by: row => row.name, show: whose }, countColumn('trainings', 'Treinamentos', row => row.trainings),
];
const ofTrainings: readonly RecordColumn<TrainingLine, 'title' | 'company' | 'first'>[] = [
  {
    key: 'title', label: 'Treinamento', by: row => row.training.title,
    show: ({ training }) => <><strong className="font-medium wrap-anywhere" data-no-translate>{training.title}</strong>{!training.isOut && <span className="text-xs text-muted-foreground"> · rascunho</span>}</>,
  },
  { key: 'company', label: 'Empresa', by: row => row.company.name, show: row => <span data-no-translate>{row.company.name}</span> },
  { key: 'first', label: 'Período', by: row => Date.parse(row.training.firstDay), show: row => periodLabel(row.training.firstDay, row.training.lastDay), className: 'whitespace-nowrap tabular-nums' },
];
const nameOf = (row: InYear) => [row.name];
const wordsOf = (row: TrainingLine) => [row.training.title, row.company.name];

/** What the calendar has in a year, read when it is asked for: the page itself only has the numbers. */
function InTheYear({ year, choice, by, onCompany }: { year: number; choice: CalendarChoice; by: 'companies' | 'trainings'; onCompany: (id: string) => void }) {
  const navigate = useNavigate();
  const { answer, down, load } = useLoaded(useCallback(() => getSipatCalendar(12, `${year}-01`), [year]));
  const trainings = useMemo(() => (answer ? entriesOf(answer, choice).map(entry => ({ ...entry, id: entry.training.id })) : []), [answer, choice]);
  const companies = useMemo(() => {
    const found = new Map<string, InYear>();
    for (const { company } of trainings) found.set(company.id, { ...company, trainings: (found.get(company.id)?.trainings ?? 0) + 1 });
    return [...found.values()];
  }, [trainings]);
  if (!answer) return <Arriving down={down} load={load}>Carregando...</Arriving>;
  return by === 'companies'
    ? <RecordList columns={ofCompanies} empty="Nenhuma empresa neste ano." find="Buscar empresa" label="Empresas do ano" onOpen={row => onCompany(row.id)} rows={companies} start="company" words={nameOf} />
    : <RecordList columns={ofTrainings} empty="Nenhum treinamento neste ano." find="Buscar treinamento ou empresa" label="Treinamentos do ano"
        onOpen={row => void navigate(`/platform/companies/${row.company.id}/treinamentos/${row.id}`)} rows={trainings} start="first" words={wordsOf} />;
}

/** What is behind the two numbers of the year; a company of it is left alone on the calendar. */
export default function YearDrill({ drill, year, choice, onCompany }: { drill: Drill; year: number; choice: CalendarChoice; onCompany: (id: string) => void }) {
  const inYear = (title: string, by: 'companies' | 'trainings'): DrillView => ({
    title, description: `em ${year}`, body: <InTheYear by={by} choice={choice} onCompany={id => { drill.close(); onCompany(id); }} year={year} />,
  });
  return <DrillPanel drill={drill} views={{ [companiesKind]: () => inYear('Empresas', 'companies'), [trainingsKind]: () => inYear('Treinamentos', 'trainings') }} />;
}

import { ArrowLeft, ChevronRight, Search, Users } from 'lucide-react';
import { useCallback, useState } from 'react';
import { useSearchParams } from 'react-router-dom';
import { personKind, personStep } from '@/collaborators/person/personStep';
import { personView } from '@/collaborators/person/personView';
import CompanyAvatar from '@/companies/CompanyAvatar';
import OpenCompany from '@/companies/OpenCompany';
import { Badge } from '@/components/ui/badge';
import { Button } from '@/components/ui/button';
import { Input } from '@/components/ui/input';
import { EmptyState, Page, PageHeader } from '@/components/ui/page';
import { Pagination, usePageSize } from '@/components/ui/pagination';
import { SortHead, useSort } from '@/components/ui/sort';
import { Table, TableBody, TableCell, TableHeader, TableRow } from '@/components/ui/table';
import { DrillPanel } from '@/drill/DrillPanel';
import { openRow, rowName } from '@/drill/openRow';
import { useDrill } from '@/drill/useDrill';
import { sayError } from '@/lib/errorMessage';
import { useLoaded } from '@/lib/useLoaded';
import { cn } from '@/lib/utils';
import LoadingState from '@/components/LoadingState';
import { getPartnerPanel, getPartnerPeople, type PartnerCompanyCard, type PartnerPeopleColumn } from './api';
import { useDebounced } from '@/lib/useDebounced';
import { useResetOn } from '@/lib/useResetOn';

const peopleText = (card: PartnerCompanyCard) => `${card.people.toLocaleString('pt-BR')} ${card.people === 1 ? 'pessoa' : 'pessoas'}${card.maxPeople ? ` de ${card.maxPeople.toLocaleString('pt-BR')}` : ''}`;

const readPanel = () => getPartnerPanel();

/**
 * The partner's collaborators, one company at a time: the page starts with the companies and how many people each has,
 * and the people appear only after one is chosen, which the address keeps. Nobody is listed mixed with another company's
 * people.
 */
export default function PartnerPeoplePage() {
  const { answer: panel, down } = useLoaded(readPanel, sayError);
  const [params, setParams] = useSearchParams();
  const company = panel?.cards.find(card => card.id === params.get('empresa'));
  return (
    <Page>
      <PageHeader description="Escolha uma empresa para ver as pessoas dela. Cadastrar, mudar de unidade e liberar o acesso é dentro de cada empresa."
        eyebrow="Acompanhamento" title="Colaboradores" />
      {!panel && !down && <LoadingState>Carregando as empresas...</LoadingState>}
      {down && <EmptyState description={down} title="Não foi possível carregar as empresas" />}
      {panel && (company
        ? <CompanyPeople company={company} onBack={() => setParams({})} />
        : panel.cards.length === 0
          ? <EmptyState description="Quando você tiver empresas, as pessoas delas aparecem aqui, empresa por empresa." title="Nenhuma empresa ainda" />
          : <ul className="m-0 grid list-none grid-cols-[repeat(auto-fill,minmax(min(100%,21rem),1fr))] gap-3 p-0">
            {panel.cards.map(card => (
              <li key={card.id}>
                <button className="group flex w-full cursor-pointer items-center gap-4 rounded-2xl border-0 bg-card p-4 text-left shadow-card transition-[box-shadow,translate] duration-200 hover:-translate-y-0.5 hover:shadow-card-hover focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-ring motion-reduce:hover:translate-y-0"
                  onClick={() => setParams({ empresa: card.id })} type="button">
                  <CompanyAvatar className="size-12 rounded-xl p-1 text-base" logo={card.logoReference} name={card.name} />
                  <span className="grid min-w-0 flex-1 gap-0.5">
                    <strong className="truncate text-base font-semibold tracking-tight" data-no-translate title={card.name}>{card.name}</strong>
                    <span className="flex items-center gap-1.5 text-sm text-muted-foreground"><Users aria-hidden="true" className="size-4" />{peopleText(card)}</span>
                  </span>
                  <ChevronRight aria-hidden="true" className="size-5 shrink-0 text-muted-foreground transition-transform duration-200 group-hover:translate-x-0.5" />
                </button>
              </li>
            ))}
          </ul>)}
    </Page>
  );
}

/** The people of one company of the partner, 100 at a time, each one with what they did, and the way into the company's own list. */
function CompanyPeople({ company, onBack }: { company: PartnerCompanyCard; onBack: () => void }) {
  const drill = useDrill();
  const [typed, setTyped] = useState('');
  const search = useDebounced(typed.trim(), 300);
  const [page, setPage] = useState(0);
  const [size, setSize] = usePageSize();
  // the words are asked for when the typing stops, not at every letter
  // by name unless a title asks the server for another order of the whole list, from its first page
  const sort = useSort<PartnerPeopleColumn>('name', 'ascending', key => (key === 'status' ? 'descending' : 'ascending'));
  const descending = sort.direction === 'descending';
  useResetOn([search, sort.key, descending], () => setPage(0));
  const read = useCallback(() => getPartnerPeople({ companyId: company.id, search, page, size, sort: sort.key, descending }), [company.id, search, page, size, sort.key, descending]);
  const { answer: people, down } = useLoaded(read, sayError);
  const open = (id: string) => drill.open(personStep(id, company.id));
  return <>
    <div className="flex flex-wrap items-center gap-x-4 gap-y-3 rounded-2xl bg-card p-4 shadow-card">
      <Button aria-label="Voltar às empresas" onClick={onBack} size="icon" variant="outline"><ArrowLeft aria-hidden="true" /></Button>
      <CompanyAvatar className="size-12 rounded-xl p-1 text-base" logo={company.logoReference} name={company.name} />
      <div className="grid min-w-0 flex-[1_1_12rem] gap-0.5">
        <h2 className="m-0 truncate text-lg font-semibold tracking-tight" data-no-translate>{company.name}</h2>
        <p className="m-0 text-sm text-muted-foreground">{peopleText(company)}</p>
      </div>
      <label className="relative min-w-56 flex-[1_1_14rem] sm:max-w-sm" htmlFor="people-search">
        <span className="sr-only">Buscar por nome ou login</span>
        <Search aria-hidden="true" className="pointer-events-none absolute top-1/2 left-3 size-4 -translate-y-1/2 text-muted-foreground" />
        <Input className="pl-9" id="people-search" onChange={event => setTyped(event.target.value)} placeholder="Buscar por nome ou login" type="search" value={typed} />
      </label>
      <OpenCompany companyId={company.id} label={`Abrir os colaboradores da ${company.name}`} page="learning">Abrir na empresa</OpenCompany>
    </div>
    {!people && !down && <LoadingState>Carregando os colaboradores...</LoadingState>}
    {down && <EmptyState description={down} title="Não foi possível carregar os colaboradores" />}
    {people && (people.total === 0
      ? <EmptyState description={search ? 'Ninguém com esse nome ou login.' : 'Quando a empresa cadastrar pessoas, elas aparecem aqui.'} title="Nenhum colaborador" />
      : <>
        <div><Table panel aria-label={`Colaboradores da ${company.name}`}>
          <TableHeader><TableRow>
            <SortHead column="name" sort={sort}>Nome</SortHead>
            <SortHead className="max-lg:hidden" column="unit" sort={sort}>Unidade</SortHead>
            <SortHead column="status" sort={sort}>Situação</SortHead>
          </TableRow></TableHeader>
          <TableBody>{people.items.map(person => <TableRow className="cursor-pointer" key={person.id} onClick={event => openRow(event, () => open(person.id))}>
            <TableCell><button className={cn(rowName, 'grid gap-0.5')} onClick={() => open(person.id)} type="button">
              <strong className="font-medium wrap-anywhere" data-no-translate>{person.name}</strong>{' '}
              <span className="text-xs text-muted-foreground wrap-anywhere">{person.login}{person.administrator ? ' · Administrador' : ''}</span>
            </button></TableCell>
            <TableCell className="text-muted-foreground max-lg:hidden" data-no-translate>{person.unit ?? '—'}</TableCell>
            <TableCell>{person.isActive ? <Badge variant="success">Ativo</Badge> : <Badge variant="neutral">Inativo</Badge>}</TableCell>
          </TableRow>)}</TableBody>
        </Table></div>
        <Pagination busy={false} label="Paginação dos colaboradores" onPage={setPage} onSize={setSize} page={page} size={size} total={people.total} />
      </>)}
    <DrillPanel drill={drill} views={{
      [personKind]: about => {
        const known = people?.items.find(person => about.startsWith(person.id));
        return personView(about, { known: known && { displayName: known.name, loginIdentifier: known.login } });
      },
    }} />
  </>;
}

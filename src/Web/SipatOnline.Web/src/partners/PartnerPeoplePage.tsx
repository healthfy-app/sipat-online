import { Search } from 'lucide-react';
import { useEffect, useState } from 'react';
import OpenCompany from '@/companies/OpenCompany';
import { Badge } from '@/components/ui/badge';
import { Input } from '@/components/ui/input';
import { EmptyState, Page, PageHeader } from '@/components/ui/page';
import { Pagination, usePageSize } from '@/components/ui/pagination';
import { Table, TableBody, TableCell, TableHead, TableHeader, TableRow } from '@/components/ui/table';
import LoadingState from '@/LoadingState';
import { getPartnerPanel, getPartnerPeople } from './api';
import { CompanyFilter, useLoaded } from './partnerLists';

/**
 * The people of every company of the partner, 100 at a time, with their company, their unit and whether they
 * administrate it. Each one is taken care of inside their company, in its list of collaborators.
 */
export default function PartnerPeoplePage() {
  const panel = useLoaded(() => getPartnerPanel(), 'panel');
  const [companyId, setCompanyId] = useState('');
  const [typed, setTyped] = useState('');
  const [search, setSearch] = useState('');
  const [page, setPage] = useState(0);
  const [size, setSize] = usePageSize();
  // the words are asked for when the typing stops, not at every letter
  useEffect(() => { const timer = window.setTimeout(() => { setSearch(typed); setPage(0); }, 300); return () => window.clearTimeout(timer); }, [typed]);
  const people = useLoaded(() => getPartnerPeople({ companyId, search, page, size }), `${companyId}|${search}|${page}|${size}`);
  const companies = panel.state === 'done' ? panel.value.cards.map(card => ({ id: card.id, name: card.name })) : [];

  return (
    <Page>
      <PageHeader description="As pessoas das suas empresas. Cadastrar, mudar de unidade e liberar o acesso é dentro de cada empresa." eyebrow="Acompanhamento" title="Colaboradores" />
      <div className="flex flex-wrap items-end gap-3">
        <CompanyFilter companies={companies} id="people-company" onChange={value => { setCompanyId(value); setPage(0); }} value={companyId} />
        <label className="relative min-w-56 flex-1 sm:max-w-sm" htmlFor="people-search">
          <span className="sr-only">Buscar por nome ou login</span>
          <Search aria-hidden="true" className="pointer-events-none absolute top-1/2 left-3 size-4 -translate-y-1/2 text-muted-foreground" />
          <Input className="pl-9" id="people-search" onChange={event => setTyped(event.target.value)} placeholder="Buscar por nome ou login" type="search" value={typed} />
        </label>
      </div>
      {people.state === 'loading' && <LoadingState>Carregando os colaboradores...</LoadingState>}
      {people.state === 'failed' && <EmptyState description={people.error} title="Não foi possível carregar os colaboradores" />}
      {people.state === 'done' && (people.value.total === 0
        ? <EmptyState description={search || companyId ? 'Ninguém com esses filtros.' : 'Quando as suas empresas cadastrarem pessoas, elas aparecem aqui.'} title="Nenhum colaborador" />
        : <>
          <div className="ops-table"><Table aria-label="Colaboradores das suas empresas">
            <TableHeader><TableRow>
              <TableHead scope="col">Nome</TableHead>
              <TableHead scope="col">Empresa</TableHead>
              <TableHead className="max-lg:hidden" scope="col">Unidade</TableHead>
              <TableHead className="max-md:hidden" scope="col">Situação</TableHead>
              <TableHead scope="col"><span className="sr-only">Abrir</span></TableHead>
            </TableRow></TableHeader>
            <TableBody>{people.value.items.map(person => <TableRow key={person.id}>
              <TableCell><span className="grid gap-0.5"><strong className="font-medium wrap-anywhere">{person.name}</strong>
                <span className="text-xs text-muted-foreground wrap-anywhere">{person.login}{person.administrator ? ' · Administrador' : ''}</span></span></TableCell>
              <TableCell className="wrap-anywhere">{person.companyName}</TableCell>
              <TableCell className="text-muted-foreground max-lg:hidden">{person.unit ?? '—'}</TableCell>
              <TableCell className="max-md:hidden">{person.isActive ? <Badge variant="success">Ativo</Badge> : <Badge variant="neutral">Inativo</Badge>}</TableCell>
              <TableCell className="text-right"><OpenCompany companyId={person.companyId} label={`Abrir os colaboradores da ${person.companyName}`} page="learning" /></TableCell>
            </TableRow>)}</TableBody>
          </Table></div>
          <Pagination busy={false} label="Paginação dos colaboradores" onPage={setPage} onSize={setSize} page={page} size={size} total={people.value.total} />
        </>)}
    </Page>
  );
}

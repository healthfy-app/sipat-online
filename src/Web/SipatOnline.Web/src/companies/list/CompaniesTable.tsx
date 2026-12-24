import { ArrowRight, CalendarClock, EllipsisVertical, FlaskConical, Gem, IdCardLanyard, LogIn, PersonStanding, Power, PowerOff, UserPlus, Users } from 'lucide-react';
import { Link } from 'react-router-dom';
import { daysUntil, termText, warningDays } from '@/access/dates';
import type { PlatformCompanyOverview } from '@/api';
import { Badge } from '@/components/ui/badge';
import { Button } from '@/components/ui/button';
import { DropdownMenu, DropdownMenuContent, DropdownMenuItem, DropdownMenuSeparator, DropdownMenuTrigger } from '@/components/ui/dropdown-menu';
import { SortHead, type Sort } from '@/components/ui/sort';
import { Table, TableBody, TableCell, TableHead, TableHeader, TableRow } from '@/components/ui/table';
import { cn } from '@/lib/utils';
import CompanyAddress from '@/companies/CompanyAddress';
import CompanyAvatar from '@/companies/CompanyAvatar';
import { CompanyName } from '@/companies/CompanyName';
import { avatarSwitch, demoSwitch, signupSwitch, type CompanySwitch } from '@/companies/plan/companySwitches';
import { PlanBadge } from '@/companies/plan/PlanSelect';
import { limitText, PeopleCount } from '@/companies/plan/PeopleLimitDialog';

export type CompanySortKey = 'name' | 'participants' | 'status';

/** What a row can do with its company; the page owns the windows that open. */
export interface CompanyRowActions {
  open: (company: PlatformCompanyOverview) => void;
  contract: (company: PlatformCompanyOverview) => void;
  admin: (company: PlatformCompanyOverview) => void;
  plan: (company: PlatformCompanyOverview) => void;
  limit: (company: PlatformCompanyOverview) => void;
  access: (company: PlatformCompanyOverview) => void;
  status: (company: PlatformCompanyOverview) => void;
  change: (company: PlatformCompanyOverview, what: CompanySwitch) => Promise<void>;
}

/** One table of companies: the clients and the demonstrations are drawn the same way, apart. */
export default function CompaniesTable({ actions, items, label, sort }: { actions: CompanyRowActions; items: PlatformCompanyOverview[]; label: string; sort: Sort<CompanySortKey> }) {
  return (
      <div><Table panel aria-label={label}>
        <TableHeader>
          <TableRow>
            <SortHead column="name" sort={sort}>Empresa</SortHead>
            <TableHead className="max-lg:hidden" scope="col">Plano</TableHead>
            <SortHead className="text-right max-md:hidden" column="participants" sort={sort}>Participantes</SortHead>
            <TableHead className="max-md:hidden" scope="col">Aberta até</TableHead>
            <SortHead className="max-sm:hidden" column="status" sort={sort}>Status</SortHead>
            <TableHead className="w-12"><span className="sr-only">Ações</span></TableHead>
          </TableRow>
        </TableHeader>
        <TableBody>
          {items.map((company) => (
            <TableRow className={cn('group/row cursor-pointer', !company.isActive && 'bg-muted/40')} key={company.id} onClick={() => actions.open(company)}>
              <TableCell>
                <div className={cn('flex min-w-0 items-center gap-3', !company.isActive && 'opacity-60')}>
                  <CompanyAvatar logo={company.logoReference} name={company.name} />
                  <div className="grid min-w-0">
                    <CompanyName company={company} />
                    <CompanyAddress companyKey={company.key} inactive={!company.isActive} />
                    {/* sold by a partner: the operation sees whose it is at a glance */}
                    {company.partnerName && <span className="truncate text-xs font-medium text-muted-foreground">Parceiro: <span data-no-translate>{company.partnerName}</span></span>}
                  </div>
                </div>
              </TableCell>
              <TableCell className="max-lg:hidden">{/* what was sold is changed where it is read: the plan and the count open the same window */}
                <button aria-label={`Plano da ${company.name}: ${company.plan}. Mudar plano e limite`} className="m-0 cursor-pointer rounded-full border-0 bg-transparent p-0 transition hover:brightness-95 focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-primary" onClick={(event) => { event.stopPropagation(); actions.contract(company); }} title="Mudar plano e limite" type="button">
                  <PlanBadge plan={company.plan} />
                </button>
              </TableCell>
              <TableCell className={cn('text-right max-md:hidden', !company.isActive && 'text-muted-foreground')}
                title={company.isActive ? undefined : 'Não entram no total: a empresa está inativa'}><button aria-label={`Pessoas da ${company.name}: ${company.employeeCount}, ${limitText(company.maxPeople ?? null)}. Mudar plano e limite`} className="m-0 cursor-pointer rounded-md border-0 bg-transparent p-0 transition hover:brightness-95 focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-primary text-inherit hover:underline" onClick={(event) => { event.stopPropagation(); actions.contract(company); }} title="Mudar plano e limite" type="button">
                  <PeopleCount company={company} />
                </button></TableCell>
              <TableCell className="whitespace-nowrap tabular-nums max-md:hidden"><AccessUntil company={company} /></TableCell>
              <TableCell className="max-sm:hidden">
                {/* active is the normal case and stays quiet; only an inactive company stands out */}
                {company.isActive
                  ? <span className="inline-flex items-center gap-1.5 text-sm text-muted-foreground"><span aria-hidden="true" className="size-1.5 rounded-full bg-success" />Ativa</span>
                  : <Badge variant="warning">Inativa</Badge>}
              </TableCell>
              <TableCell className="py-2 pr-2 text-right" onClick={(event) => event.stopPropagation()}>
                <div className="flex items-center justify-end gap-1">
                  <Link className="companies-open inline-flex items-center gap-1 rounded-md px-2.5 py-1.5 text-sm font-semibold text-primary no-underline hover:bg-accent"
                    tabIndex={-1} to={`/platform/companies/${company.id}`}>
                    Abrir <ArrowRight aria-hidden="true" className="size-4 transition-transform duration-200 ease-out motion-safe:group-hover/row:translate-x-1" />
                  </Link>
                  <DropdownMenu>
                    <DropdownMenuTrigger asChild>
                      <Button aria-label={`Ações da empresa ${company.name}`} size="icon-sm" variant="ghost"><EllipsisVertical /></Button>
                    </DropdownMenuTrigger>
                    <DropdownMenuContent>
                      <DropdownMenuItem asChild>
                        <a href={`/admin/dashboard?companyId=${encodeURIComponent(company.id)}`}><LogIn /> Entrar no painel da empresa</a>
                      </DropdownMenuItem>
                      <DropdownMenuItem onSelect={() => actions.admin(company)}><UserPlus /> Adicionar administrador</DropdownMenuItem>
                      <DropdownMenuSeparator />
                      <DropdownMenuItem onSelect={() => actions.plan(company)}><Gem /> Mudar plano</DropdownMenuItem>
                      <DropdownMenuItem onSelect={() => actions.limit(company)}><Users /> Mudar limite de pessoas</DropdownMenuItem>
                      <DropdownMenuItem onSelect={() => actions.access(company)}><CalendarClock /> Prazo de uso</DropdownMenuItem>
                      <DropdownMenuItem onSelect={() => void actions.change(company, signupSwitch)}><IdCardLanyard /> {company.loginSignup === false ? 'Ligar cadastro na tela de login' : 'Desligar cadastro na tela de login'}</DropdownMenuItem>
                      <DropdownMenuItem onSelect={() => void actions.change(company, avatarSwitch)}><PersonStanding /> {company.avatar3d ? 'Desligar personagem 3D' : 'Ligar personagem 3D'}</DropdownMenuItem>
                      <DropdownMenuItem onSelect={() => void actions.change(company, demoSwitch)}><FlaskConical /> {company.isDemo ? 'Não é demonstração' : 'Marcar como demonstração'}</DropdownMenuItem>
                      <DropdownMenuSeparator />
                      {company.isActive
                        ? <DropdownMenuItem onSelect={() => { actions.status(company); }} variant="destructive"><PowerOff /> Inativar empresa</DropdownMenuItem>
                        : <DropdownMenuItem onSelect={() => { actions.status(company); }}><Power /> Reativar empresa</DropdownMenuItem>}
                    </DropdownMenuContent>
                  </DropdownMenu>
                </div>
              </TableCell>
            </TableRow>
          ))}
        </TableBody>
      </Table></div>
  );
}

/** The last day of a company, in the colour of how near it is; a demonstration with no date says what it is. */
function AccessUntil({ company }: { company: PlatformCompanyOverview }) {
  if (company.isDemo && !company.accessUntil) return <span className="text-sm text-muted-foreground">sem prazo · demonstração</span>;
  const day = company.accessUntil ?? null;
  const left = day ? daysUntil(day) : null;
  return <span className={cn('text-sm', left === null ? 'text-muted-foreground' : left < 0 ? 'font-medium text-destructive' : left <= warningDays ? 'font-medium text-warning' : undefined)}>{termText(day)}</span>;
}

import { MoreHorizontal, Pencil, Plus, ShieldCheck, ShieldOff, Trash2, TriangleAlert, UserPlus } from 'lucide-react';
import { useCallback, useEffect, useState, type ReactNode } from 'react';
import { Link } from 'react-router-dom';
import {
  changeUserStatus, getCompanyRegistry, getCompanyTeam, listParticipantProfiles, partnerActing,
  type CompanyRegistry, type CompanyTeam, type ParticipantProfile, type TeamEvent, type TeamMember, type TeamUnit,
} from '@/api';
import { DeleteAccountsDialog, DemoteDialog, PromoteDialog, type AccountTarget } from '@/collaborators/AccountDialogs';
import EditCollaboratorDialog from '@/collaborators/EditCollaboratorDialog';
import AddAdministratorDialog from '@/companies/AddAdministratorDialog';
import { Badge } from '@/components/ui/badge';
import { Button } from '@/components/ui/button';
import { Dialog, DialogActions } from '@/components/ui/dialog';
import { DropdownMenu, DropdownMenuContent, DropdownMenuItem, DropdownMenuTrigger } from '@/components/ui/dropdown-menu';
import { EmptyState, PageHeader } from '@/components/ui/page';
import { getErrorMessage, pluralize } from '@/courseEditor/courseFormat';
import LoadingState from '@/LoadingState';
import { Avatar } from '@/profile/Avatar';
import { PeoplePicker, readPickable, type PickablePerson } from './PeoplePicker';
import DelegateDialog, { type DelegatePerson } from './DelegateDialog';

const when = new Intl.DateTimeFormat('pt-BR', { day: '2-digit', month: '2-digit', year: 'numeric', hour: '2-digit', minute: '2-digit' });

/** One line of what was given and taken, as it is told. */
export const eventText = ({ what, by, whose, unit }: TeamEvent): string => ({
  'unit.given': `${by} delegou ${unit} a ${whose}`,
  'unit.removed': `${by} retirou ${unit} de ${whose}`,
  'admin.given': `${by} deu a administração a ${whose}`,
  'admin.removed': `${by} tirou a administração de ${whose}`,
})[what];

const Section = ({ title, hint, children }: { title: string; hint: string; children: ReactNode }) => <section aria-label={title} className="grid gap-2">
  <h2 className="m-0 flex flex-wrap items-baseline gap-x-2 text-[0.6875rem] font-semibold uppercase tracking-[0.08em] text-muted-foreground">
    {title}<span className="font-medium normal-case tracking-normal">{hint}</span>
  </h2>
  {children}
</section>;

const list = 'm-0 grid list-none overflow-hidden rounded-lg bg-card p-0 shadow-card [&>li+li]:border-t [&>li+li]:border-border';

/** The operation chooses, among the collaborators, who starts administrating the company. */
function ChooseAdministrator({ onClose, onChosen }: { onClose: () => void; onChosen: (person: AccountTarget) => void }) {
  const [people, setPeople] = useState<PickablePerson[] | null>(null);
  const [picked, setPicked] = useState<string | null>(null);
  const [error, setError] = useState('');
  useEffect(() => { readPickable().then(setPeople, (failure: unknown) => setError(getErrorMessage(failure))); }, []);
  const chosen = people?.find(person => person.id === picked);
  return <Dialog description="Quem passa a administrar a empresa, com a conta que já tem." onClose={onClose} title="Escolher um colaborador">
    <div className="grid gap-4">
      {error && <p className="m-0 rounded-md bg-destructive-soft px-3 py-2 text-sm font-medium text-destructive" role="alert">{error}</p>}
      {!people && !error && <p className="m-0 text-sm text-muted-foreground" role="status">Carregando...</p>}
      {people && <PeoplePicker label="Colaboradores" onToggle={setPicked} people={people} selected={new Set(picked ? [picked] : [])} single />}
      <DialogActions>
        <Button onClick={onClose} variant="outline">Cancelar</Button>
        <Button disabled={!chosen} onClick={() => chosen && onChosen({ id: chosen.id, displayName: chosen.name })}>Continuar</Button>
      </DialogActions>
    </div>
  </Dialog>;
}

type Action =
  | { kind: 'choose' } | { kind: 'create' } | { kind: 'delegate'; people?: DelegatePerson[]; unit?: TeamUnit }
  | { kind: 'promote' | 'demote' | 'delete'; person: AccountTarget }
  | { kind: 'edit'; member: TeamMember; profile: ParticipantProfile; registry: CompanyRegistry };

/**
 * Who takes care of the company and of each unit of it, and what was given and taken: the same in the portal, where the
 * administrator delegates the units, and in the operation, which also chooses the administrators and looks after their
 * accounts.
 */
export default function AdministrationPanel({ company, unitsHref, onChanged }: {
  /** The company the operation is looking at; none in the company's own portal. */
  company?: { id: string; name: string };
  /** Where units are made. */
  unitsHref?: string;
  onChanged?: () => void;
}) {
  const [team, setTeam] = useState<CompanyTeam | null>(null);
  const [error, setError] = useState('');
  const [notice, setNotice] = useState('');
  const [action, setAction] = useState<Action | null>(null);

  const load = useCallback(async () => {
    try { setTeam(await getCompanyTeam()); } catch (failure) { setError(getErrorMessage(failure)); }
  }, []);
  useEffect(() => { void load(); }, [load]);

  async function done(message: string) {
    setAction(null); setError(''); setNotice(message);
    await load();
    onChanged?.();
  }

  async function edit(member: TeamMember) {
    setError('');
    try {
      const [profiles, registry] = await Promise.all([listParticipantProfiles(), getCompanyRegistry()]);
      const profile = profiles.find(item => item.id === member.id) ?? { id: member.id, registrationNumber: null, email: null, phone: null, unitId: member.unitId, sectorId: null };
      setAction({ kind: 'edit', member, profile, registry });
    } catch (failure) { setError(getErrorMessage(failure)); }
  }

  async function reactivate(member: TeamMember) {
    try { await changeUserStatus(member.id, true); await done(`O acesso de ${member.name} foi reativado.`); } catch (failure) { setNotice(''); setError(getErrorMessage(failure)); }
  }

  const appoints = team?.appoints ?? false;
  const target = (member: TeamMember): AccountTarget => ({ id: member.id, displayName: member.name });
  const add = <DropdownMenu modal={false}>
    <DropdownMenuTrigger asChild><Button variant="outline"><UserPlus /> Adicionar administrador</Button></DropdownMenuTrigger>
    <DropdownMenuContent>
      <DropdownMenuItem onSelect={() => setAction({ kind: 'choose' })}><ShieldCheck /> Escolher um colaborador</DropdownMenuItem>
      {/* a new account is made by the operation's own route; the partner's manager chooses among the company's people */}
      {!partnerActing() && <DropdownMenuItem onSelect={() => setAction({ kind: 'create' })}><UserPlus /> Criar uma conta nova</DropdownMenuItem>}
    </DropdownMenuContent>
  </DropdownMenu>;
  const delegate = <Button onClick={() => setAction({ kind: 'delegate' })}><Plus /> Delegar coordenação</Button>;
  const actions = team && <>{appoints && team.administrators.length > 0 && add}{delegate}</>;

  return <div className="grid min-w-0 gap-5">
    {company
      ? <div className="flex flex-wrap items-center justify-between gap-3">
        <div className="grid gap-1">
          <h2 className="m-0 text-lg font-semibold tracking-tight">Administração</h2>
          <p className="m-0 text-sm text-muted-foreground">Quem cuida da empresa e de cada unidade.</p>
        </div>
        <div className="flex flex-wrap gap-2">{actions}</div>
      </div>
      : <PageHeader actions={actions} description="Quem cuida da empresa e de cada unidade." eyebrow="Gestão da empresa" title="Administração" />}
    {notice && <p className="m-0 rounded-md bg-success-soft px-3 py-2 text-sm font-medium text-success" role="status">{notice}</p>}
    {error && <p className="m-0 rounded-md bg-destructive-soft px-3 py-2 text-sm font-medium text-destructive" role="alert">{error}</p>}
    {!team && !error && <LoadingState>Carregando a administração...</LoadingState>}

    {team && <>
      <Section hint="· alcançam a empresa inteira" title="Administradores">
        {team.administrators.length === 0
          ? <EmptyState action={appoints ? add : undefined} description="Sem um administrador, ninguém da empresa consegue cuidar dos treinamentos dela." title="Esta empresa ainda não tem administrador." />
          : <ul className={list}>
            {team.administrators.map(member => <li aria-label={member.name} className="flex flex-wrap items-center gap-x-4 gap-y-2 px-4 py-3" key={member.id}>
              <Avatar name={member.name} picture={member.picture} />
              <div className="grid min-w-0 flex-[1_1_12rem]">
                <span className="flex flex-wrap items-center gap-2"><strong className="truncate text-sm">{member.name}</strong>{!member.isActive && <Badge variant="warning">Inativo</Badge>}</span>
                <span className="truncate text-xs text-muted-foreground">{member.login}{member.unitName ? ` · ${member.unitName}` : ''}</span>
              </div>
              {appoints && !partnerActing()
                ? <div className="flex flex-wrap gap-1.5">
                  <Button aria-label={`Editar ${member.name}`} onClick={() => void edit(member)} size="sm" variant="outline"><Pencil /> Login e senha</Button>
                  {member.isActive
                    ? <>
                      <Button aria-label={`Excluir ${member.name}`} onClick={() => setAction({ kind: 'delete', person: target(member) })} size="sm" variant="danger"><Trash2 /> <span className="max-sm:sr-only">Excluir</span></Button>
                      <DropdownMenu modal={false}>
                        <DropdownMenuTrigger asChild><Button aria-label={`Ações de ${member.name}`} size="icon-sm" variant="ghost"><MoreHorizontal /></Button></DropdownMenuTrigger>
                        <DropdownMenuContent>
                          <DropdownMenuItem onSelect={() => setAction({ kind: 'demote', person: target(member) })}><ShieldOff /> Remover da administração</DropdownMenuItem>
                        </DropdownMenuContent>
                      </DropdownMenu>
                    </>
                    : <Button onClick={() => void reactivate(member)} size="sm" variant="outline">Reativar</Button>}
                </div>
                : <span className="text-xs text-muted-foreground">quem muda é a SIPAT Online</span>}
            </li>)}
          </ul>}
      </Section>

      <Section hint="· alcançam só a unidade" title="Coordenadores">
        {team.units.length === 0
          ? <EmptyState action={unitsHref && <Button asChild variant="outline"><Link to={unitsHref}>Criar unidades</Link></Button>}
            description="Um coordenador cuida de uma unidade, e a empresa ainda não tem nenhuma." title="Ainda não há unidades." />
          : <ul className={list}>
            {team.units.map(unit => <li aria-label={unit.name} className="flex flex-wrap items-center gap-x-4 gap-y-2 px-4 py-3" key={unit.id}>
              <div className="grid min-w-0 flex-[1_1_9rem]">
                <span className="flex flex-wrap items-center gap-2"><strong className="text-sm [overflow-wrap:anywhere]">{unit.name}</strong>{!unit.isActive && <Badge variant="neutral">Desativada</Badge>}</span>
                <span className="text-xs tabular-nums text-muted-foreground">{pluralize(unit.people, 'pessoa', 'pessoas')}</span>
              </div>
              <div className="flex min-w-0 flex-[2_1_14rem] flex-wrap gap-1.5">
                {unit.coordinators.length === 0
                  ? <span className="inline-flex items-center gap-1.5 text-sm text-warning"><TriangleAlert aria-hidden="true" className="size-4" /> Sem coordenador</span>
                  : unit.coordinators.map(member => <button aria-label={`Mudar a coordenação de ${member.name}`} key={member.id} type="button"
                    className="m-0 inline-flex min-h-8 max-w-full cursor-pointer items-center gap-1.5 rounded-full border border-border bg-muted/50 py-0.5 pr-3 pl-1 text-[0.8125rem] font-medium hover:bg-accent focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-ring"
                    onClick={() => setAction({ kind: 'delegate', people: [{ id: member.id, name: member.name, unitId: member.unitId }] })}>
                    <Avatar className="size-6 text-[0.625rem]" name={member.name} picture={member.picture} /><span className="truncate">{member.name}</span>
                  </button>)}
              </div>
              {unit.isActive && <Button aria-label={`${unit.coordinators.length === 0 ? 'Escolher' : 'Mudar'} quem coordena ${unit.name}`} onClick={() => setAction({ kind: 'delegate', unit })} size="sm" variant="outline">
                {unit.coordinators.length === 0 ? 'Escolher' : 'Mudar'}
              </Button>}
            </li>)}
          </ul>}
      </Section>

      <Section hint="· o que foi dado e retirado" title="Histórico">
        {team.history.length === 0
          ? <p className="m-0 text-sm text-muted-foreground">Nada foi mudado ainda.</p>
          : <ul className={`${list} max-h-80 overflow-y-auto`}>
            {team.history.map((event, index) => <li className="flex flex-wrap gap-x-3 gap-y-0.5 px-4 py-2 text-sm" key={`${event.at}-${index}`}>
              <time className="shrink-0 tabular-nums text-muted-foreground" dateTime={event.at}>{when.format(new Date(event.at))}</time>
              <span className="min-w-0">{eventText(event)}</span>
            </li>)}
          </ul>}
      </Section>
    </>}

    {action?.kind === 'choose' && <ChooseAdministrator onChosen={person => setAction({ kind: 'promote', person })} onClose={() => setAction(null)} />}
    {action?.kind === 'create' && company && <AddAdministratorDialog companyId={company.id} companyName={company.name || 'empresa'} onClose={() => setAction(null)}
      onCreated={administrator => done(`${administrator.displayName} agora administra a ${company.name || 'empresa'}.`)} />}
    {action?.kind === 'delegate' && <DelegateDialog onClose={() => setAction(null)} onDone={done} people={action.people} unit={action.unit ?? null} />}
    {action?.kind === 'promote' && <PromoteDialog onClose={() => setAction(null)} onDone={message => void done(message)} people={[action.person]} />}
    {action?.kind === 'demote' && <DemoteDialog onClose={() => setAction(null)} onDone={message => void done(message)} person={action.person} />}
    {action?.kind === 'delete' && <DeleteAccountsDialog onClose={() => setAction(null)} onDone={message => void done(message)} people={[action.person]} />}
    {action?.kind === 'edit' && <EditCollaboratorDialog onClose={() => setAction(null)} onSaved={message => done(message)} profile={action.profile} registry={action.registry}
      person={{ id: action.member.id, displayName: action.member.name, loginIdentifier: action.member.login, isActive: action.member.isActive, level: 'Administrator', power: 'Account' }} />}
  </div>;
}

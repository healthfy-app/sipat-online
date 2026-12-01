import { Check, CheckCheck, ImageOff, MapPinOff, MoreHorizontal, Pencil, Search, TriangleAlert, X } from 'lucide-react';
import { useCallback, useEffect, useRef, useState, type FormEvent } from 'react';
import {
  approveSignups, correctSignup, getCompanyRegistry, listCleanSignups, listSignupRequests, refuseSignups, signupsNotMine,
  type CompanyRegistry, type SignupOutcome, type SignupQueue, type SignupWaiting,
} from '@/api';
import { sectorsOfUnit } from '@/collaborators/unitSectors';
import { Badge } from '@/components/ui/badge';
import { Button } from '@/components/ui/button';
import { Dialog, DialogActions } from '@/components/ui/dialog';
import { DropdownMenu, DropdownMenuContent, DropdownMenuItem, DropdownMenuTrigger } from '@/components/ui/dropdown-menu';
import { Field } from '@/components/ui/field';
import { Input, NativeSelect } from '@/components/ui/input';
import { EmptyState } from '@/components/ui/page';
import SelectCheck from '@/components/ui/select-check';
import { pluralize } from '@/courseEditor/courseFormat';
import { cn } from '@/lib/utils';
import LoadingState from '@/LoadingState';
import { Avatar } from '@/profile/Avatar';
import { useUnitScope } from '@/trainings/unitScope';
import { cascade } from '@/ui/motion';
import { cardBand, cardTheme } from './cardColors';
import { Cracha } from './Cracha';
import { typeface } from './look';
import { ago, alertText, say, signupChanged, whole } from './signupText';
import { plate, ribbon, steel } from './textures';

const refreshEvery = 10_000;
/** The server decides about up to a hundred at a time. */
const chunk = 100;
const people = (count: number) => pluralize(count, 'pessoa', 'pessoas');

/**
 * The people who signed up and wait to be let in, the first to come first. Who matches what the company knows goes in
 * with one button; who does not shows why, and is decided one by one. New people show up by themselves. A coordinator has
 * the ones who said one of their units, and hands back to the administration who is not of it.
 */
export function SignupQueuePanel({ company, logo, color, onChanged, onList }: {
  company: string; logo: string | null; color: string | null; onChanged: () => void;
  /** Opens the HR list, for who has it. */
  onList?: () => void;
}) {
  const { place, mine } = useUnitScope();
  const [query, setQuery] = useState('');
  const [search, setSearch] = useState('');
  const [queue, setQueue] = useState<SignupQueue | null>(null);
  const [offset, setOffset] = useState(0);
  const [selected, setSelected] = useState<Set<string>>(new Set());
  const [error, setError] = useState('');
  const [notice, setNotice] = useState('');
  const [working, setWorking] = useState('');
  const [looking, setLooking] = useState<SignupWaiting | null>(null);
  const [correcting, setCorrecting] = useState<SignupWaiting | null>(null);

  useEffect(() => {
    const timer = window.setTimeout(() => { setSearch(query.trim()); setOffset(0); }, 300);
    return () => window.clearTimeout(timer);
  }, [query]);
  useEffect(() => { setOffset(0); setSelected(new Set()); }, [place]);

  const asked = useRef(0);
  const load = useCallback(async (quiet = false) => {
    const turn = ++asked.current;
    try {
      const found = await listSignupRequests({ place, q: search, offset });
      if (turn !== asked.current) return;
      setQueue(found);
      if (!quiet) setError('');
      // who was decided elsewhere is not selected any more
      setSelected(current => new Set([...current].filter(id => found.items.some(item => item.id === id))));
    } catch (failed) { if (turn === asked.current && !quiet) setError(say(failed)); }
  }, [place, search, offset]);
  useEffect(() => { void load(); }, [load]);
  // who signs up appears at once (see useSignupPulse); the slower round is for what changes without anyone arriving
  useEffect(() => {
    const refresh = () => { if (!document.hidden && !working) void load(true); };
    const timer = window.setInterval(refresh, refreshEvery);
    window.addEventListener(signupChanged, refresh);
    return () => { window.clearInterval(timer); window.removeEventListener(signupChanged, refresh); };
  }, [load, working]);
  // the last of a page was decided: the page before it
  useEffect(() => { if (queue && queue.items.length === 0 && offset > 0) setOffset(0); }, [queue, offset]);

  const told = (outcome: SignupOutcome, verb: [one: string, many: string]) => {
    setNotice(outcome.done > 0 ? `${people(outcome.done)} ${outcome.done === 1 ? verb[0] : verb[1]}.` : '');
    setError(outcome.left.map(item => `${item.name}: ${item.reason}`).join(' '));
  };
  /** Decides about many, in pieces, telling how far it got; what a piece refuses (the contracted limit) stops it there. */
  async function decide(ids: string[], doing: string, verb: [one: string, many: string], act: (ids: string[]) => Promise<SignupOutcome>): Promise<boolean> {
    setNotice(''); setError('');
    let complete = false;
    const total: SignupOutcome = { done: 0, left: [] };
    try {
      for (let at = 0; at < ids.length; at += chunk) {
        setWorking(ids.length > chunk ? `${doing} ${whole(at)} de ${whole(ids.length)}…` : `${doing}…`);
        const part = await act(ids.slice(at, at + chunk));
        total.done += part.done;
        total.left.push(...part.left);
      }
      told(total, verb);
      complete = total.done === ids.length;
    } catch (failed) {
      told(total, verb);
      setError(say(failed));
    }
    setWorking('');
    setSelected(new Set());
    await load(true);
    onChanged();
    window.dispatchEvent(new Event(signupChanged));
    return complete;
  }
  /** Lets in who was chosen, asking again when something is against one of them. Null is who thought better of it. */
  const approve = async (items: SignupWaiting[], withoutPicture = false): Promise<boolean | null> => {
    const doubtful = items.filter(item => item.alerts.length > 0);
    if (doubtful.length > 0 && !window.confirm(items.length === 1
      ? `${items[0].name}: ${items[0].alerts.map(alert => alertText(alert, items[0])).join('. ')}.\n\nLiberar mesmo assim?`
      : `${people(doubtful.length)} ${doubtful.length === 1 ? 'tem' : 'têm'} alerta. Você conhece todas? Quem for liberado passa a acessar os treinamentos da empresa.`)) return null;
    return decide(items.map(item => item.id), 'Liberando', ['liberada', 'liberadas'], ids => approveSignups(ids, withoutPicture));
  };
  const refuse = async (items: SignupWaiting[]): Promise<boolean | null> => {
    if (!window.confirm(`Recusar ${items.length === 1 ? items[0].name : people(items.length)}? Os dados e a foto são apagados na hora.`)) return null;
    return decide(items.map(item => item.id), 'Recusando', ['recusada', 'recusadas'], refuseSignups);
  };
  const notMine = async (items: SignupWaiting[]): Promise<void> => {
    if (!window.confirm(`Tirar ${items.length === 1 ? items[0].name : people(items.length)} da sua fila? O pedido fica sem unidade, e quem decide é o administrador da empresa.`)) return;
    await decide(items.map(item => item.id), 'Passando ao administrador', ['passada ao administrador', 'passadas ao administrador'], signupsNotMine);
  };
  async function approveClean() {
    if (!queue || !window.confirm(`Liberar ${people(queue.clean)}? Quem for liberado passa a acessar os treinamentos da empresa. Quem tem alerta fica para você decidir um a um.`)) return;
    setWorking('Conferindo…');
    try { await decide((await listCleanSignups(place)).ids, 'Liberando', ['liberada', 'liberadas'], ids => approveSignups(ids)); } catch (failed) { setError(say(failed)); setWorking(''); }
  }

  const items = queue?.items ?? [];
  const chosen = items.filter(item => selected.has(item.id));
  const allChosen = items.length > 0 && chosen.length === items.length;
  const busy = working !== '';

  return <div className="grid gap-4">
    <div className="flex flex-wrap items-center gap-3">
      {items.length > 0 && <span className="inline-flex items-center gap-2 text-sm font-medium text-muted-foreground">
        <SelectCheck checked={allChosen} label="Selecionar todos os listados" mixed={chosen.length > 0} onChange={on => setSelected(on ? new Set(items.map(item => item.id)) : new Set())} />Selecionar
      </span>}
      <label className="relative flex min-w-48 flex-1 items-center text-muted-foreground sm:max-w-sm">
        <Search aria-hidden="true" className="pointer-events-none absolute left-3 size-4" />
        <Input aria-label="Buscar por nome ou matrícula" className="pl-9" onChange={event => setQuery(event.target.value)} placeholder="Buscar por nome ou matrícula" type="search" value={query} />
      </label>
      {queue && queue.clean > 1 && !search && chosen.length === 0 && <Button className="ml-auto max-sm:ml-0 max-sm:w-full" disabled={busy} onClick={() => void approveClean()}>
        <CheckCheck aria-hidden="true" />Liberar {queue.clean === queue.total ? `todas as ${whole(queue.clean)}` : `as ${whole(queue.clean)} sem alerta`}
      </Button>}
    </div>
    {queue && !queue.listed && queue.total > 0 && <p className="m-0 flex flex-wrap items-center gap-x-3 gap-y-1 text-sm text-muted-foreground">
      Sem a lista do RH não há com o que conferir: olhe cada pessoa antes de liberar.
      {onList && <Button onClick={onList} size="sm" variant="link">Adicionar a lista do RH</Button>}
    </p>}

    <p aria-live="polite" className={cn('m-0 rounded-md bg-success-soft px-3 py-2 text-sm font-medium text-success', !notice && !working && 'sr-only')} role="status">{working || notice}</p>
    {error && <p className="m-0 rounded-md bg-destructive-soft px-3 py-2 text-sm font-medium text-destructive" role="alert">{error}</p>}

    {chosen.length > 0 && <div aria-label="Ações para os selecionados" className="flex flex-wrap items-center gap-2 rounded-lg bg-accent px-3 py-2" role="group">
      <strong className="text-sm">{pluralize(chosen.length, 'selecionada', 'selecionadas')}</strong>
      <Button disabled={busy} onClick={() => void approve(chosen)} size="sm"><Check aria-hidden="true" />Liberar</Button>
      <Button disabled={busy} onClick={() => void refuse(chosen)} size="sm" variant="destructive"><X aria-hidden="true" />Recusar</Button>
      {mine && <Button disabled={busy} onClick={() => void notMine(chosen)} size="sm" variant="outline"><MapPinOff aria-hidden="true" />Não é da minha unidade</Button>}
      <Button disabled={busy} onClick={() => setSelected(new Set())} size="sm" variant="ghost">Limpar seleção</Button>
    </div>}

    {!queue && !error && <LoadingState className="list-state">Carregando quem está esperando...</LoadingState>}
    {queue && queue.total === 0 && (search
      ? <EmptyState description="Tente outro nome ou matrícula." title="Ninguém encontrado" />
      : <div className="overflow-clip rounded-lg border border-dashed border-border">
        <BlankBadge color={color} />
        <EmptyState className="border-0 pt-4" description="Quem se cadastrar pela tela de login ou por um link aparece aqui, sem precisar recarregar a página." title="Ninguém esperando" />
      </div>)}

    {items.length > 0 && <ul className={cn('m-0 grid list-none grid-cols-[repeat(auto-fill,minmax(min(100%,20rem),1fr))] gap-3 p-0', cascade)}>
      {items.map(item => {
        const on = selected.has(item.id);
        return <li className={cn('flex flex-col gap-3 rounded-lg border bg-card p-4 shadow-card transition-colors', on ? 'border-primary' : 'border-transparent')} key={item.id}>
          <div className="flex items-start gap-3">
            <SelectCheck checked={on} className="mt-0.5" label={`Selecionar ${item.name}`} onChange={value => setSelected(current => { const next = new Set(current); if (value) next.add(item.id); else next.delete(item.id); return next; })} />
            <button aria-label={`Ver o crachá de ${item.name}`} className="m-0 cursor-pointer rounded-full border-0 bg-transparent p-0 focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-ring" onClick={() => setLooking(item)} type="button">
              <Avatar className="size-16 text-lg" name={item.name} picture={item.picture} />
            </button>
            <div className="grid min-w-0 flex-1 gap-0.5">
              <strong className="text-[0.9375rem] leading-snug font-semibold wrap-anywhere">{item.name}</strong>
              <span className="text-[0.8125rem] leading-snug text-foreground wrap-anywhere">{item.registration ? `Matrícula ${item.registration}` : `Sem matrícula · login ${item.login}`}</span>
              {(item.sector || item.unit) && <span className="text-[0.8125rem] leading-snug text-muted-foreground wrap-anywhere">{[item.sector, item.unit].filter(Boolean).join(' · ')}</span>}
              {(item.email || item.phone) && <span className="text-[0.8125rem] leading-snug text-muted-foreground wrap-anywhere">{[item.email, item.phone].filter(Boolean).join(' · ')}</span>}
              <span className="text-xs leading-snug text-muted-foreground wrap-anywhere"><time dateTime={item.createdAt} title={new Date(item.createdAt).toLocaleString('pt-BR')}>{ago(item.createdAt)}</time> · {item.link}</span>
            </div>
            <DropdownMenu modal={false}>
              <DropdownMenuTrigger asChild><Button aria-label={`Opções de ${item.name}`} className="-mt-1 -mr-1 rounded-full" disabled={busy} size="icon-sm" variant="ghost"><MoreHorizontal aria-hidden="true" /></Button></DropdownMenuTrigger>
              <DropdownMenuContent>
                <DropdownMenuItem onSelect={() => setCorrecting(item)}><Pencil aria-hidden="true" />Corrigir os dados</DropdownMenuItem>
                {item.picture && <DropdownMenuItem onSelect={() => void approve([item], true)}><ImageOff aria-hidden="true" />Liberar sem a foto</DropdownMenuItem>}
                {mine && <DropdownMenuItem onSelect={() => void notMine([item])}><MapPinOff aria-hidden="true" />Não é da minha unidade</DropdownMenuItem>}
              </DropdownMenuContent>
            </DropdownMenu>
          </div>
          {item.alerts.length > 0 && <ul aria-label="Alertas" className="m-0 grid list-none gap-1.5 p-0">
            {item.alerts.map(alert => <li key={alert}><Badge className="w-full items-start justify-start rounded-md px-2 py-1.5 leading-snug whitespace-normal" variant="warning"><TriangleAlert aria-hidden="true" className="mt-0.5 size-3.5!" />{alertText(alert, item)}</Badge></li>)}
          </ul>}
          <div className="mt-auto grid grid-cols-2 gap-2">
            <Button aria-label={`Liberar ${item.name}`} disabled={busy} onClick={() => void approve([item])} variant={item.alerts.length > 0 ? 'outline' : 'default'}><Check aria-hidden="true" />Liberar</Button>
            <Button aria-label={`Recusar ${item.name}`} disabled={busy} onClick={() => void refuse([item])} variant="destructive"><X aria-hidden="true" />Recusar</Button>
          </div>
        </li>;
      })}
    </ul>}

    {queue && queue.total > items.length && <div className="flex flex-wrap items-center justify-between gap-3 text-sm text-muted-foreground">
      <span>{whole(offset + 1)} a {whole(offset + items.length)} de {whole(queue.total)}</span>
      <div className="flex gap-2">
        <Button disabled={offset === 0 || busy} onClick={() => setOffset(Math.max(0, offset - 60))} size="sm" variant="outline">Anteriores</Button>
        <Button disabled={offset + items.length >= queue.total || busy} onClick={() => setOffset(offset + items.length)} size="sm" variant="outline">Próximas</Button>
      </div>
    </div>}

    {looking && <BadgeDialog color={color} company={company} logo={logo} onApprove={() => approve([looking])} onClose={() => setLooking(null)} onRefuse={() => refuse([looking])} person={looking} />}
    {correcting && <CorrectDialog onClose={() => setCorrecting(null)} onSaved={async () => { setCorrecting(null); setNotice('Dados corrigidos.'); await load(true); }} person={correcting} />}
  </div>;
}

/** The strap with a badge nobody's yet, over a queue with nobody in it. */
function BlankBadge({ color }: { color: string | null }) {
  return <div aria-hidden="true" className="grid justify-items-center" style={cardTheme(color)}>
    <div className="grid origin-top justify-items-center motion-safe:animate-hang">
      <div className="grid origin-top justify-items-center motion-safe:animate-sway">
        <span className="block h-9 w-3" style={ribbon} />
        <span className="relative z-10 -mt-px block h-2.5 w-4.5 rounded-[3px] shadow-[0_1px_2px_rgb(0_0_0/35%)] ring-1 ring-black/10" style={steel} />
        <div className="relative -mt-1 grid w-24 justify-items-center overflow-hidden rounded-xl bg-card shadow-card-hover ring-1 ring-black/5">
          <span className={cn('relative block h-11 w-full', cardBand)}><span className="absolute top-2 left-1/2 h-1.5 w-7 -translate-x-1/2 rounded-full bg-[#0b1512]/70" /></span>
          <span className="relative -mt-5 block size-10 rounded-full border-[3px] border-card bg-(--company-soft)" />
          <span className="mt-2 block h-2 w-14 rounded-full bg-muted" /><span className="mt-1.5 block h-1.5 w-9 rounded-full bg-muted" />
          <span className="mt-3 block h-3.5 w-full bg-(--company-soft)" />
        </div>
      </div>
    </div>
  </div>;
}

/** The badge of someone who waits, hanging as on their own phone: let in from here, it takes its seal before it goes. */
function BadgeDialog({ person, company, logo, color, onApprove, onRefuse, onClose }: {
  person: SignupWaiting; company: string; logo: string | null; color: string | null; onApprove: () => Promise<boolean | null>; onRefuse: () => Promise<boolean | null>; onClose: () => void;
}) {
  const [state, setState] = useState<'pending' | 'approved'>('pending');
  const [busy, setBusy] = useState(false);
  const asked = `Pediu ${ago(person.createdAt)}, ${person.atLogin ? 'pela tela de login' : `pelo link ${person.link}`}.`;
  const close = useRef(onClose);
  close.current = onClose;
  useEffect(() => {
    if (state !== 'approved') return;
    const timer = window.setTimeout(() => close.current(), 2000);
    return () => window.clearTimeout(timer);
  }, [state]);
  // null: thought better of it, and the badge stays; refused by the server: what it said is on the page behind
  const act = async (work: () => Promise<boolean | null>, seal: boolean) => {
    setBusy(true);
    const done = await work();
    setBusy(false);
    if (done === true && seal) setState('approved');
    else if (done !== null) close.current();
  };
  return <Dialog busy={busy} className={cn('grid-rows-[minmax(0,1fr)] bg-forest text-white [&>div]:p-0', '[&>header]:absolute [&>header]:top-0 [&>header]:right-0 [&>header]:z-30 [&>header]:border-0 [&>header>div]:sr-only',
    '[&>header>button]:text-white/75 [&>header>button]:hover:bg-white/10 [&>header>button]:hover:text-white', typeface)}
    description={asked} onClose={onClose} size="sm" title={person.name}>
    <div className="relative isolate grid justify-items-center gap-5 overflow-clip px-5 pb-6" style={cardTheme(color)}>
      <span aria-hidden="true" className="absolute inset-0 -z-10 bg-[radial-gradient(90%_60%_at_50%_-8%,rgb(127_224_166/20%),transparent_70%)]" />
      <span aria-hidden="true" className="absolute inset-0 -z-10 opacity-[0.07]" style={plate} />
      <Cracha className="origin-top motion-safe:animate-hang" company={company} login={person.login} logo={logo} name={person.name} picture={person.picture}
        place={[person.sector, person.unit].filter(Boolean).join(' · ')} state={state} />
      <div className="grid w-full max-w-74 gap-3">
        {person.alerts.length > 0 && state === 'pending' && <ul aria-label="Alertas" className="m-0 grid list-none gap-1.5 p-0">
          {person.alerts.map(alert => <li className="flex items-start gap-2 rounded-lg bg-[#fff5d9] px-3 py-2 text-sm leading-snug font-semibold text-[#705300]" key={alert}><TriangleAlert aria-hidden="true" className="mt-px size-4 shrink-0" />{alertText(alert, person)}</li>)}
        </ul>}
        <p aria-live="polite" className="m-0 text-center text-sm text-white/80">{state === 'approved' ? `${person.name.split(' ')[0]} já pode entrar.` : asked}</p>
        <div className={cn('grid grid-cols-2 gap-2', state === 'approved' && 'invisible')}>
          <Button className="bg-signal text-[#0b241f] hover:bg-[#ffdc85]" disabled={busy} onClick={() => void act(onApprove, true)} size="lg"><Check aria-hidden="true" />Liberar</Button>
          <Button className="border-white/30 bg-transparent text-white hover:border-white/50 hover:bg-white/10 hover:text-white" disabled={busy} onClick={() => void act(onRefuse, false)} size="lg" variant="outline"><X aria-hidden="true" />Recusar</Button>
        </div>
      </div>
    </div>
  </Dialog>;
}

/** A name or a number typed wrong, put right before letting the person in: the login follows the registration. A coordinator keeps them in a unit of theirs. */
function CorrectDialog({ person, onClose, onSaved }: { person: SignupWaiting; onClose: () => void; onSaved: () => Promise<void> }) {
  const { mine } = useUnitScope();
  const [form, setForm] = useState({ name: person.name, registration: person.registration ?? '', unitId: person.unitId ?? '', sectorId: person.sectorId ?? '' });
  const [registry, setRegistry] = useState<CompanyRegistry | null>(null);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState('');
  useEffect(() => { getCompanyRegistry().then(setRegistry, () => undefined); }, []);
  const units = registry?.units.filter(unit => unit.isActive || unit.id === person.unitId) ?? [];
  const sectors = sectorsOfUnit(registry, form.unitId || null, person.unitId === (form.unitId || null) ? person.sectorId : null);

  async function save(event: FormEvent) {
    event.preventDefault();
    setBusy(true); setError('');
    try {
      await correctSignup(person.id, { name: form.name, registration: form.registration.trim() || null, unitId: form.unitId || null, sectorId: form.sectorId || null });
      await onSaved();
    } catch (failed) { setError(say(failed)); } finally { setBusy(false); }
  }
  return <Dialog busy={busy} description="A pessoa continua esperando. Se a matrícula mudar, o login muda junto, e a tela dela mostra o novo." onClose={onClose} title="Corrigir os dados">
    <form className="grid gap-4" onSubmit={event => void save(event)}>
      {error && <p className="m-0 rounded-md bg-destructive-soft px-3 py-2 text-sm font-medium text-destructive" role="alert">{error}</p>}
      <Field htmlFor="signup-name" label="Nome completo"><Input data-autofocus id="signup-name" maxLength={150} onChange={event => setForm({ ...form, name: event.target.value })} required value={form.name} /></Field>
      <Field htmlFor="signup-registration" label="Matrícula"><Input id="signup-registration" maxLength={64} onChange={event => setForm({ ...form, registration: event.target.value })} value={form.registration} /></Field>
      {units.length > (mine ? 1 : 0) && <Field htmlFor="signup-unit" label="Unidade">
        <NativeSelect id="signup-unit" onChange={event => setForm({ ...form, unitId: event.target.value, sectorId: '' })} value={form.unitId}>
          {!mine && <option value="">Sem unidade</option>}{units.map(unit => <option key={unit.id} value={unit.id}>{unit.name}</option>)}
        </NativeSelect>
      </Field>}
      {sectors.length > 0 && <Field htmlFor="signup-sector" label="Setor">
        <NativeSelect id="signup-sector" onChange={event => setForm({ ...form, sectorId: event.target.value })} value={form.sectorId}>
          <option value="">Sem setor</option>{sectors.map(sector => <option key={sector.id} value={sector.id}>{sector.name}</option>)}
        </NativeSelect>
      </Field>}
      <DialogActions>
        <Button disabled={busy} onClick={onClose} variant="outline">Cancelar</Button>
        <Button disabled={busy} type="submit">{busy ? 'Salvando...' : 'Salvar'}</Button>
      </DialogActions>
    </form>
  </Dialog>;
}

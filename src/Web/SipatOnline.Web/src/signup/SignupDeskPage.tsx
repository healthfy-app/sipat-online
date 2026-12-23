import { Link2 } from 'lucide-react';
import { useCallback, useEffect, useRef, useState, type ReactNode, type Ref } from 'react';
import { useSearchParams } from 'react-router-dom';
import { getCompanyAdministrationId, getPlatformDashboard, getSignupDesk, type SignupDesk } from '@/api';
import { addressBeside } from '@/companies/insideCompanyAddress';
import { Button } from '@/components/ui/button';
import { Page, PageHeader, Stat } from '@/components/ui/page';
import { cn } from '@/lib/utils';
import LoadingState from '@/LoadingState';
import { useUnitScope } from '@/trainings/unitScope';
import { SignupDoorCard } from './SignupDoorCard';
import { SignupLinksPanel } from './SignupLinksPanel';
import { SignupQueuePanel } from './SignupQueuePanel';
import { SignupRosterPanel } from './SignupRosterPanel';
import { say, signupChanged, whole } from './signupText';
import { useRetryLater } from './useRetryLater';
import { SAFETY_NET, useSignupPulse } from './useSignupPulse';

/**
 * The signup of the company's people: who is waiting to be let in, the ways in (the login page and the links handed out)
 * and the HR list, side by side, each scrolling by itself so that the three are always in sight. The operation uses the same page inside a company; the links are always of the company's own address.
 * A coordinator has who waits for their units and the links of them: the login page and the HR list are of the company.
 * `changesDoor`: whoever looks is of the operation, the only one who changes the signup of the login page.
 */
export default function SignupDeskPage({ company, logo, companyId, changesDoor = false }: { company: string; logo: string | null; companyId?: string; changesDoor?: boolean }) {
  const { mine } = useUnitScope();
  const [params] = useSearchParams();
  const [desk, setDesk] = useState<SignupDesk | null>(null);
  const [identity, setIdentity] = useState({ company, logo });
  const [error, setError] = useState('');
  const [creating, setCreating] = useState(false);
  const [adding, setAdding] = useState(false);

  const retry = useRetryLater();
  const load = useCallback(async function read(): Promise<void> {
    retry.cancel();
    try { setDesk(await getSignupDesk()); setError(''); } catch (failed) {
      setError(say(failed));
      // the pulse does not tell twice about the same change
      retry.again(() => void read());
    }
  }, [retry]);
  useEffect(() => { void load(); }, [load]);
  // the numbers follow what is decided here and who signs up meanwhile
  useSignupPulse();
  useEffect(() => {
    const refresh = () => void load();
    const timer = window.setInterval(() => { if (!document.hidden) refresh(); }, SAFETY_NET);
    window.addEventListener(signupChanged, refresh);
    return () => { window.clearInterval(timer); window.removeEventListener(signupChanged, refresh); };
  }, [load]);
  // from the operation's own address the page is of the operation: whose badge and poster it is comes from the company
  useEffect(() => {
    if (!companyId) { setIdentity({ company, logo }); return; }
    let current = true;
    getPlatformDashboard().then(companies => {
      const found = companies.find(item => item.id === companyId);
      if (current && found) setIdentity({ company: found.name, logo: found.logoReference ?? null });
    }, () => undefined);
    return () => { current = false; };
  }, [companyId, company, logo]);

  // an address with "aba" leads to its column, where they are one under the other
  const asked = params.get('aba');
  const links = useRef<HTMLElement>(null);
  const list = useRef<HTMLElement>(null);
  const ready = desk !== null;
  useEffect(() => { if (ready) (asked === 'links' ? links : asked === 'lista' ? list : null)?.current?.scrollIntoView?.({ block: 'nearest' }); }, [asked, ready]);
  const showLinks = () => links.current?.scrollIntoView?.({ behavior: 'smooth', block: 'start' });
  const origin = desk && (companyId || getCompanyAdministrationId()) ? addressBeside(desk.companyKey) : window.location.origin;
  const changed = async () => { await load(); window.dispatchEvent(new Event(signupChanged)); };
  const guarded = desk?.links.filter(link => link.guarded && link.state === 'open') ?? [];
  const full = desk?.maxPeople !== null && desk !== null && desk.people >= (desk.maxPeople ?? Infinity);

  return <div className="page-content xl:-mb-8 xl:h-[calc(100dvh-3rem)] xl:min-h-[34rem] xl:grid-rows-[minmax(0,1fr)]">
    <Page className="xl:flex xl:flex-col">
      <PageHeader actions={<Button data-write onClick={() => setCreating(true)}><Link2 aria-hidden="true" />Novo link</Button>}
        description={mine ? 'As pessoas da unidade se cadastram sozinhas. Isso só deixa pedir: quem põe para dentro é você.'
          : 'As pessoas se cadastram sozinhas, pela tela de login ou por um link da empresa. Isso só deixa pedir: quem põe para dentro é você.'}
        eyebrow={mine ? 'Gestão da unidade' : 'Gestão da empresa'} title="Autocadastro" />
      {error && <div className="flex flex-wrap items-center gap-3 rounded-md bg-destructive-soft px-3 py-2" role="alert">
        <p className="m-0 text-sm font-medium text-destructive">{error}</p><Button onClick={() => void load()} size="sm" variant="outline">Tentar novamente</Button>
      </div>}
      {!desk && !error && <LoadingState className="list-state">Carregando o autocadastro...</LoadingState>}
      {desk && <section aria-label="Resumo do autocadastro" className="grid grid-cols-[repeat(auto-fit,minmax(min(100%,11rem),1fr))] gap-3 max-[720px]:grid-cols-2 xl:[@media(max-height:820px)]:*:flex! xl:[@media(max-height:820px)]:*:items-baseline! xl:[@media(max-height:820px)]:*:justify-between! xl:[@media(max-height:820px)]:*:py-2 xl:[@media(max-height:820px)]:[&_strong]:text-lg! xl:[@media(max-height:820px)]:[&_strong+span]:hidden!">
        <Stat className="content-start" label="Esperando você" value={whole(desk.waiting)} />
        {/* how many fit and the HR list are of the whole company */}
        {!mine && <Stat className="content-start" hint={desk.maxPeople === null ? 'Sem limite de acessos' : `de ${whole(desk.maxPeople)} acessos contratados`} label="Com acesso ativo" value={whole(desk.people)} />}
        {!mine && <Stat className="content-start" hint={desk.rosterTotal === 0 ? 'Ainda vazia' : `${whole(desk.rosterClaimed)} já ${desk.rosterClaimed === 1 ? 'entrou' : 'entraram'}`} label="Na lista do RH" value={whole(desk.rosterTotal)} />}
        <Stat className="content-start" label="Links abertos" value={whole(desk.links.filter(link => link.state === 'open').length)} />
      </section>}
      {full && <p className="m-0 rounded-md bg-warning-soft px-3 py-2 text-sm font-medium text-warning" role="note">A empresa chegou ao limite de acessos contratados. Quem se cadastrar fica esperando até abrir vaga: inative alguém ou fale com a SIPAT Online.</p>}
      {guarded.length > 0 && <div className="flex flex-wrap items-center gap-x-4 gap-y-2 rounded-md bg-warning-soft px-3 py-2 text-warning" role="alert">
        <p className="m-0 min-w-0 flex-1 basis-72 text-sm font-medium">Muitas tentativas com dados que não batem {guarded.length === 1 ? `no link “${guarded[0].name}”` : `em ${whole(guarded.length)} links`}. Por segurança, ninguém entra direto: todos esperam você liberar.</p>
        <Button className="xl:hidden" onClick={showLinks} size="sm" variant="outline">Ver o link</Button>
      </div>}

      {desk?.door?.full && <div className="flex flex-wrap items-center gap-x-4 gap-y-2 rounded-md bg-warning-soft px-3 py-2 text-warning" role="alert">
        <p className="m-0 min-w-0 flex-1 basis-72 text-sm font-medium">A fila da tela de login está cheia: ninguém mais consegue pedir por ali até você decidir quem já está nela.</p>
      </div>}

      {/* the login page is one way in for the whole company: a band over the columns */}
      {desk?.door && <div className="shrink-0"><SignupDoorCard canChange={changesDoor} door={desk.door} onChanged={changed} origin={origin} /></div>}

      {desk && <div className={cn('grid gap-x-6 gap-y-8 xl:min-h-0 xl:flex-1 xl:grid-rows-[minmax(0,1fr)]', mine ? 'xl:grid-cols-2' : 'xl:grid-cols-3')}>
        <Column count={desk.links.length} label="Links" ref={links}><SignupLinksPanel color={desk.primaryColor} company={identity.company} creating={creating} desk={desk} logo={identity.logo} onChanged={changed} onCreating={setCreating} origin={origin} /></Column>
        <Column count={desk.waiting} label="Esperando" urgent={desk.waiting > 0}><SignupQueuePanel color={desk.primaryColor} company={identity.company} logo={identity.logo} onChanged={() => void load()} /></Column>
        {!mine && <Column count={desk.rosterTotal} label="Lista do RH" ref={list}><SignupRosterPanel adding={adding} onAdding={setAdding} onChanged={load} /></Column>}
      </div>}
    </Page>
  </div>;
}

/** One of the three parts of the signup: its name and count stay, and what it has scrolls under them. */
function Column({ label, count, urgent = false, ref, children }: { label: string; count: number; urgent?: boolean; ref?: Ref<HTMLElement>; children: ReactNode }) {
  return <section aria-label={label} className="flex min-w-0 scroll-mt-6 flex-col xl:min-h-0" ref={ref}>
    <h2 className="m-0 flex shrink-0 items-center gap-2 border-b border-border pb-2.5 text-[0.9375rem] leading-snug font-semibold">
      {label} <span className={cn('min-w-6 rounded-full px-1.5 py-px text-center text-xs tabular-nums', urgent ? 'bg-signal font-bold text-[#3d2c00]' : 'bg-muted font-medium text-muted-foreground')}>{whole(count)}</span>
    </h2>
    {/* the room around it is for the shadow of the cards, that the scroll would cut */}
    <div className="-mx-1 grid flex-1 grid-cols-[minmax(0,1fr)] px-1 pt-4 pb-2 xl:min-h-0 xl:overflow-y-auto xl:[scrollbar-width:thin]">{children}</div>
  </section>;
}

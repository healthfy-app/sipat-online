import { X } from 'lucide-react';
import { useCallback, useEffect, useMemo, useRef, useState } from 'react';
import { useSearchParams } from 'react-router-dom';
import { getPlatformDashboard, listEntries, type EntryRow, type PlatformCompanyOverview } from '@/api';
import { brasiliaToday, dayLabel } from '@/access/dates';
import { Button } from '@/components/ui/button';
import { Page, PageHeader } from '@/components/ui/page';
import { TabCount, Tabs, TabsContent, TabsList, TabsTrigger } from '@/components/ui/tabs';
import { getErrorMessage } from '@/courseEditor/courseFormat';
import { cn } from '@/lib/utils';
import LoadingState from '@/LoadingState';
import CompanyAccessDialog from './CompanyAccessDialog';
import LifecycleFlow from './LifecycleFlow';
import LifecycleList from './LifecycleList';
import { type LifeCompany } from './lifecycleLook';
import type { Move } from './lifecycleMoves';
import LifecycleMoveDialog from './LifecycleMoveDialog';
import { lifecycleStage, stages, type Stage } from './lifecycleStage';
import LifecycleSummary from './LifecycleSummary';

const tabs = { fluxo: 'Fluxo', empresas: 'Empresas' } as const;
type Tab = keyof typeof tabs;
const isTab = (value: string | null): value is Tab => value !== null && value in tabs;
const isStage = (value: string | null): value is Stage => stages.includes(value as Stage);
const noticeFor = 10_000;

/**
 * "Ciclo de vida", for the operation: in the tab Fluxo, the stages of a company as boxes with the companies in each, which
 * the operator carries from one to another; in the tab Empresas, the list with the stage of each. Every move asks first,
 * goes through a route that already exists, and the screen reads everything again after it: it never makes up a state.
 */
export default function LifecyclePage() {
  const [params, setParams] = useSearchParams();
  const tab: Tab = isTab(params.get('aba')) ? params.get('aba') as Tab : 'fluxo';
  const asked = params.get('etapa');
  const stage = isStage(asked) ? asked : null;
  const [companies, setCompanies] = useState<PlatformCompanyOverview[] | null>(null);
  const [entries, setEntries] = useState<EntryRow[]>([]);
  const [entriesDown, setEntriesDown] = useState(false);
  const [down, setDown] = useState('');
  const [notice, setNotice] = useState('');
  const [opened, setOpened] = useState<LifeCompany | null>(null);
  const [moving, setMoving] = useState<{ life: LifeCompany; move: Move } | null>(null);
  const [dating, setDating] = useState<LifeCompany | null>(null);
  const today = brasiliaToday();

  // only the last reading counts: one asked before a move is older than what the move answered
  const reading = useRef(0);
  const load = useCallback(async () => {
    const turn = ++reading.current;
    const [listed, waiting] = await Promise.allSettled([getPlatformDashboard(), listEntries()]);
    if (turn !== reading.current) return;
    if (listed.status === 'rejected') { setDown(getErrorMessage(listed.reason)); return; }
    setDown('');
    setCompanies(listed.value);
    setEntries(waiting.status === 'fulfilled' ? waiting.value.entries : []);
    setEntriesDown(waiting.status === 'rejected');
  }, []);
  useEffect(() => { void load(); return () => { reading.current++; }; }, [load]);
  useEffect(() => {
    if (!notice) return;
    const timer = window.setTimeout(() => setNotice(''), noticeFor);
    return () => window.clearTimeout(timer);
  }, [notice]);

  const lives = useMemo<LifeCompany[]>(() => {
    // the order that opened a company and waits for the operation; a renewal that waits does not take an open company out
    // of its stage, it is only marked on it
    const waiting = new Map(entries.filter(row => row.entry === 'Waiting' && !row.renewal && row.companyId).map(row => [row.companyId as string, row]));
    const renewing = new Set(entries.filter(row => row.entry === 'Waiting' && row.renewal && row.companyId).map(row => row.companyId as string));
    return (companies ?? []).map(company => {
      const entry = waiting.get(company.id) ?? null;
      return { company, entry, renewalWaiting: renewing.has(company.id), stage: lifecycleStage({ ...company, entry: entry?.entry }, today) };
    });
  }, [companies, entries, today]);
  const groups = useMemo(() => {
    const byStage = Object.fromEntries(stages.map(each => [each, [] as LifeCompany[]])) as Record<Stage, LifeCompany[]>;
    for (const life of lives) byStage[life.stage].push(life);
    // the nearest end first; the ones with no date by name
    for (const each of stages) byStage[each].sort((a, b) => (a.company.accessUntil ?? '9999').localeCompare(b.company.accessUntil ?? '9999') || a.company.name.localeCompare(b.company.name, 'pt-BR'));
    return byStage;
  }, [lives]);

  const show = (next: Tab, nextStage: Stage | null) => setParams(() => {
    const query = new URLSearchParams();
    if (next !== 'fluxo') query.set('aba', next);
    if (next === 'empresas' && nextStage) query.set('etapa', nextStage);
    return query;
  }, { replace: true });
  const done = (message: string) => { setMoving(null); setDating(null); setNotice(message); void load(); };
  const choose = (life: LifeCompany, move: Move) => { setOpened(null); setNotice(''); setMoving({ life, move }); };

  return <Page>
    <PageHeader description="Em que etapa está cada empresa. Arraste uma empresa para outra caixa, ou abra o resumo dela e escolha Mover para." eyebrow="OPERAÇÃO" title="Ciclo de vida" />
    <div className={notice ? 'sticky top-3 z-20 max-[860px]:top-[4.5rem]' : 'sr-only'}>
      <p className={cn('m-0 flex items-center gap-2 rounded-md bg-success-soft py-1 pr-1 pl-3 text-sm font-medium text-success shadow-card', !notice && 'sr-only')} role="status">
        <span className="min-w-0 flex-1 py-1">{notice}</span>
        {notice && <Button aria-label="Fechar o aviso" onClick={() => setNotice('')} size="icon-sm" variant="ghost"><X aria-hidden="true" /></Button>}
      </p>
    </div>
    {!companies && down && <div className="flex flex-wrap items-center gap-3 rounded-md bg-destructive-soft px-3 py-2" role="alert">
      <p className="m-0 text-sm font-medium text-destructive">{down}</p>
      <Button onClick={() => void load()} size="sm" variant="outline">Tentar novamente</Button>
    </div>}
    {!companies && !down && <LoadingState className="list-state">Carregando as empresas...</LoadingState>}
    {companies && entriesDown && <p className="m-0 rounded-md bg-warning-soft px-3 py-2 text-sm font-medium text-warning" role="status">
      Não foi possível ler as empresas pendentes agora: quem espera a liberação pode estar em Inativas.
    </p>}

    {companies && <Tabs onValueChange={next => show(next as Tab, stage)} value={tab}>
      <TabsList aria-label="Ciclo de vida">
        <TabsTrigger value="fluxo">{tabs.fluxo}</TabsTrigger>
        <TabsTrigger value="empresas">{tabs.empresas} <TabCount>{lives.length}</TabCount></TabsTrigger>
      </TabsList>
      <TabsContent value="fluxo">
        <LifecycleFlow groups={groups} onMove={choose} onOpen={setOpened} onStage={each => show('empresas', each)} today={today} />
      </TabsContent>
      <TabsContent value="empresas">
        <LifecycleList lives={lives} onAccess={setDating} onOpen={setOpened} onStage={each => show('empresas', each)} stage={stage} />
      </TabsContent>
    </Tabs>}

    {opened && <LifecycleSummary life={opened} onClose={() => setOpened(null)} onMove={move => choose(opened, move)} today={today} />}
    {moving && <LifecycleMoveDialog life={moving.life} move={moving.move} onClose={() => setMoving(null)} onDone={done} today={today} />}
    {dating && <CompanyAccessDialog accessUntil={dating.company.accessUntil ?? null} companyId={dating.company.id} companyName={dating.company.name} isDemo={dating.company.isDemo} onClose={() => setDating(null)}
      onSaved={day => done(day ? `${dating.company.name}: aberta até ${dayLabel(day)}.` : `${dating.company.name}: sem prazo.`)} />}
  </Page>;
}

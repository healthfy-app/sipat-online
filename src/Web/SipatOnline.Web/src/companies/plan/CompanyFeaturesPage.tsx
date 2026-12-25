import { Gift, type LucideIcon, LogIn, MessageCircle, MessagesSquare, LifeBuoy, Shapes, Trophy, FlaskConical } from 'lucide-react';
import { useCallback, useState } from 'react';
import {
  changeCompanyAvatar3d, changeCompanyDemo, changeCompanyDraw, changeCompanySignup, getCompanyFeatures,
  getRankingSettings, saveCommentSettings, saveRankingSettings, setChatCompany, setChatHelp,
  type CompanyFeatures, type PlatformCompanyOverview,
} from '@/api';
import { Switch } from '@/components/ui/field';
import { ErrorNote } from '@/components/ui/note';
import { Page, PageHeader } from '@/components/ui/page';
import { useLoaded } from '@/lib/useLoaded';
import LoadingState from '@/components/LoadingState';
import { cn } from '@/lib/utils';
import { offers, planHas, type PlanLock } from '@/plans/offers';
import { DRAW_CHANGED } from '@/draws/drawWords';
import CompanyPlanButton from './CompanyPlanButton';
import PeopleLimitButton from './PeopleLimitButton';
import VideoQuotaButton from './VideoQuotaButton';
import { readCompany } from '@/companies/oneCompany';
import { planInfo } from '@/plans/planCatalog';
import { LockTag } from '@/plans/PlanPieces';
import { getErrorMessage } from '@/lib/errorMessage';

type Key = 'draw' | 'ranking' | 'chat' | 'help' | 'comments' | 'avatar3d' | 'signup' | 'demo';
type State = Record<Key, boolean>;

interface Feature {
  key: Key; icon: LucideIcon; label: string; on: string; off: string;
  /** The plan that sells it: below it the switch waits for the plan. */
  lock?: PlanLock;
  /** Only with another switch on. */
  needs?: Key;
  turn: (enabled: boolean, companyId: string) => Promise<unknown>;
}

const groups: { title: string; text: string; features: Feature[] }[] = [
  {
    title: 'Para os participantes', text: 'O que cada pessoa da empresa encontra nos treinamentos.', features: [
      { key: 'draw', icon: Gift, label: 'Sorteio de encerramento', on: 'O admin sorteia prêmios no fim de cada treinamento, por empresa ou por unidade.', off: 'Ninguém da empresa vê o sorteio.', turn: (enabled, id) => changeCompanyDraw(id, enabled) },
      { key: 'ranking', icon: Trophy, label: 'Ranking dos jogos', lock: 'ranking', on: 'Os participantes veem o ranking.', off: 'Fechado: os pontos continuam contando.', turn: async enabled => saveRankingSettings({ ...await getRankingSettings(), visible: enabled }) },
      { key: 'comments', icon: MessagesSquare, label: 'Comentários nos vídeos', lock: 'comments', on: 'Cada vídeo tem comentários.', off: 'Os comentários somem dos vídeos; nada é apagado.', turn: enabled => saveCommentSettings(enabled) },
      { key: 'chat', icon: MessageCircle, label: 'Chat', lock: 'chat', on: 'O chat aparece sobre todas as telas.', off: 'Sem chat; as conversas ficam guardadas.', turn: (enabled, id) => setChatCompany(id, enabled) },
      { key: 'help', icon: LifeBuoy, label: 'Pedidos de ajuda no chat', lock: 'chat', needs: 'chat', on: 'Participante pede ajuda ao admin, admin à SIPAT Online.', off: 'Sem pedidos de ajuda.', turn: (enabled, id) => setChatHelp(id, enabled) },
      { key: 'avatar3d', icon: Shapes, label: 'Personagem 3D', on: 'O personagem que cada pessoa montou se mexe.', off: 'O personagem aparece parado.', turn: (enabled, id) => changeCompanyAvatar3d(id, enabled) },
    ],
  },
  {
    title: 'Entrada e conta', text: 'Como as pessoas chegam e como a empresa conta para a operação.', features: [
      { key: 'signup', icon: LogIn, label: 'Cadastro na tela de login', on: 'Quem não tem login pede para entrar pela tela de login.', off: 'Só se cadastra quem tiver um link da empresa.', turn: (enabled, id) => changeCompanySignup(id, enabled) },
      { key: 'demo', icon: FlaskConical, label: 'Empresa de demonstração', on: 'Não conta como cliente nos números da operação.', off: 'Conta como cliente.', turn: (enabled, id) => changeCompanyDemo(id, enabled) },
    ],
  },
];

const sayUnread = () => 'Não foi possível ler as funcionalidades desta empresa.';

const stateOf = (features: CompanyFeatures, company: PlatformCompanyOverview | null): State => ({
  draw: features.draw, ranking: features.ranking, comments: features.comments, chat: features.chat, help: features.help,
  avatar3d: features.avatar3d, signup: company?.loginSignup !== false, demo: company?.isDemo === true,
});

/**
 * Everything the operation turns on or off for one company, in one place: each switch is the same one its own page
 * has, so changing it here or there is the same. What the plan does not sell waits, locked, for the plan.
 */
export default function CompanyFeaturesPage({ companyId }: { companyId: string }) {
  const [busy, setBusy] = useState<Key | null>(null);
  const [note, setNote] = useState<{ text: string; failed: boolean } | null>(null);
  const read = useCallback(() => Promise.all([getCompanyFeatures(companyId), readCompany(companyId)])
    .then(([features, company]) => ({ company, plan: features.plan, state: stateOf(features, company) })), [companyId]);
  const { answer, setAnswer, down, load } = useLoaded(read, sayUnread);

  if (!answer) return down ? <Page><ErrorNote retry={load}>{down}</ErrorNote></Page> : <LoadingState>Carregando funcionalidades...</LoadingState>;
  const { company, plan, state } = answer;

  const locked = (feature: Feature) => feature.lock !== undefined && !planHas(plan, feature.lock);
  const flip = async (feature: Feature) => {
    const enabled = !state[feature.key];
    setBusy(feature.key); setNote(null);
    try {
      await feature.turn(enabled, companyId);
      setAnswer(current => current && { ...current, state: { ...current.state, [feature.key]: enabled } });
      setNote({ text: `${feature.label}: ${enabled ? 'ligado' : 'desligado'}.`, failed: false });
      if (feature.key === 'draw') window.dispatchEvent(new Event(DRAW_CHANGED));
    } catch (failure) {
      setNote({ text: getErrorMessage(failure, `Não foi possível alterar: ${feature.label}.`), failed: true });
    } finally { setBusy(null); }
  };
  const total = groups.flatMap(group => group.features).filter(feature => !locked(feature));
  const on = total.filter(feature => state[feature.key]).length;

  return <Page>
    <ErrorNote retry={load}>{down}</ErrorNote>
    <PageHeader description="Tudo o que pode ser ligado ou desligado nesta empresa. Muda na hora, para todo mundo dela." title="Funcionalidades" />

    <section aria-label="Plano e limite" className="flex flex-wrap items-center gap-x-6 gap-y-3 rounded-lg bg-card p-5 shadow-card">
      <div className="grid gap-1">
        <span className="text-xs font-semibold tracking-wide text-muted-foreground uppercase">Plano</span>
        <CompanyPlanButton companyId={companyId} onChanged={next => { setAnswer(current => current && { ...current, plan: next }); void load(); }} plan={plan} />
      </div>
      {company && <div className="grid gap-1">
        <span className="text-xs font-semibold tracking-wide text-muted-foreground uppercase">Pessoas</span>
        <PeopleLimitButton company={company} onChanged={() => void load()} />
      </div>}
      <div className="grid gap-1">
        <span className="text-xs font-semibold tracking-wide text-muted-foreground uppercase">Espaço de vídeos</span>
        <VideoQuotaButton companyId={companyId} />
      </div>
      <p className="m-0 ml-auto text-sm text-muted-foreground">
        <strong className="text-foreground tabular-nums">{on}</strong> de <span className="tabular-nums">{total.length}</span> ligadas · {planInfo(plan).summary}
      </p>
    </section>

    {groups.map(group => <section aria-labelledby={`features-${group.title}`} className="grid gap-3" key={group.title}>
      <div className="grid gap-0.5">
        <h2 className="m-0 text-base font-semibold" id={`features-${group.title}`}>{group.title}</h2>
        <p className="m-0 text-sm text-muted-foreground">{group.text}</p>
      </div>
      <div className="grid gap-3 md:grid-cols-2">
        {group.features.map(feature => {
          const blocked = locked(feature);
          const waiting = feature.needs !== undefined && !state[feature.needs];
          const Icon = feature.icon;
          return <div className="relative" key={feature.key}>
            <Switch
              checked={!blocked && state[feature.key]}
              className={cn('pr-12', feature.key === 'draw' && state.draw && 'border-signal/70 bg-signal/10')}
              description={blocked ? `Vem com o plano ${offers[feature.lock!].from}.` : waiting ? 'Ligue o chat primeiro.' : state[feature.key] ? feature.on : feature.off}
              disabled={blocked || waiting || busy !== null}
              id={`feature-${feature.key}`}
              label={<span className="inline-flex items-center gap-2"><Icon aria-hidden="true" className="size-4 text-primary" />{feature.label}</span>}
              onChange={() => void flip(feature)}
            />
            {blocked && <LockTag className="absolute top-3.5 right-3.5" lock={feature.lock!} />}
          </div>;
        })}
      </div>
    </section>)}

    {note && <p className={cn('m-0 text-sm', note.failed ? 'font-medium text-destructive' : 'text-muted-foreground')} role={note.failed ? 'alert' : 'status'}>{note.text}</p>}
  </Page>;
}

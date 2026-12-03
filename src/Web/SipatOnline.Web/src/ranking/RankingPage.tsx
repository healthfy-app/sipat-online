import { AnimatePresence, MotionConfig, motion, type Variants } from 'motion/react';
import { Crown, Gift, Pencil, RefreshCw, Star, Trophy, Users } from 'lucide-react';
import { useCallback, useEffect, useRef, useState, useSyncExternalStore, type ReactNode } from 'react';
import { Link } from 'react-router-dom';
import {
  getRanking,
  type ParticipantRanking, type RankingBy, type RankingGroup, type RankingPeriod, type RankingPerson, type RankingScope,
} from '@/api';
import { CountUp } from '@/components/ui/count-up';
import { Sparkle } from '@/components/ui/sparkle';
import { prefersReducedMotion } from '@/games/gameKit';
import { stagePlatform } from '@/branding';
import LearnerBuddy from '@/learning/buddy/LearnerBuddy';
import { defaultLook, modelUrl } from '@/learning/buddy/catalog';
import { cn } from '@/lib/utils';
import { playFanfare } from './fanfare';
import { ActionButton, Eyebrow, Segmented, Stage } from './Stage';

const whole = (value: number) => value.toLocaleString('pt-BR');
const plural = (count: number, one: string, many: string) => `${whole(count)} ${count === 1 ? one : many}`;
/** How often the ranking is read again while the page is open and on screen. */
const refreshEvery = 60_000;
/** Where a participant chooses the character that stands for them here. */
export const avatarEditor = '/learning/avatar';

type Shown = Exclude<ParticipantRanking, { visible: false }>;

/** What a place on the podium or a row of the list shows, whether it is a person, a sector or a unit. */
interface Entry {
  key: string; position: number; name: string; detail: string | null; value: number; mine: boolean;
  /** People only: the stars they made. */
  stars?: number;
  /** People only: the picture they chose. */
  picture?: string | null;
  /** Sectors and units only: how many of their people played. */
  players?: number; members?: number;
}

const personEntry = (person: RankingPerson): Entry => ({
  key: `${person.position}-${person.name}`, position: person.position, name: person.name,
  detail: [person.sector, person.unit].filter(Boolean).join(' · ') || null, value: person.points, mine: person.isMe, stars: person.stars,
  picture: person.picture,
});
const groupEntry = (group: RankingGroup): Entry => ({
  key: `${group.position}-${group.name}-${group.within ?? ''}`, position: group.position, name: group.name, detail: group.within,
  value: group.average, mine: !!group.isMine, players: group.players, members: group.members,
});

/** A ranking that comes from nowhere: the one shown to a company whose plan has none. */
export type SampleRanking = (by: RankingBy, scope: RankingScope, period: RankingPeriod) => ParticipantRanking;

function useRanking(by: RankingBy, scope: RankingScope, period: RankingPeriod, sample?: SampleRanking) {
  const [state, setState] = useState<{ data: ParticipantRanking | null; error: string; loading: boolean }>({ data: null, error: '', loading: true });
  const asked = useRef(0);
  const load = useCallback((quiet = false) => {
    if (sample) { setState({ data: sample(by, scope, period), error: '', loading: false }); return; }
    const turn = ++asked.current;
    if (!quiet) setState(current => ({ ...current, error: '', loading: true }));
    getRanking(by, scope, period).then(
      data => { if (turn === asked.current) setState({ data, error: '', loading: false }); },
      (failure: unknown) => {
        if (turn !== asked.current) return;
        // a quiet refresh that fails leaves what is on screen as it is
        setState(current => quiet && current.data ? { ...current, loading: false }
          : { data: null, error: failure instanceof Error ? failure.message : 'Não foi possível carregar o ranking.', loading: false });
      });
  }, [by, scope, period, sample]);
  useEffect(() => { load(); }, [load]);
  useEffect(() => {
    const refresh = () => { if (document.visibilityState === 'visible') load(true); };
    const timer = window.setInterval(refresh, refreshEvery);
    document.addEventListener('visibilitychange', refresh);
    return () => { window.clearInterval(timer); document.removeEventListener('visibilitychange', refresh); };
  }, [load]);
  return { ...state, reload: () => load() };
}

export const rise: Variants = {
  hidden: { opacity: 0, y: 14 },
  shown: { opacity: 1, y: 0, transition: { duration: 0.5, ease: [0.16, 1, 0.3, 1] } },
};

/**
 * The games ranking, for the participant: a page of its own, without the portal's side bar, on a deep shade of the
 * company's colour. It opens on the whole company; the participant can look at their unit or sector, at today only, and
 * at how the sectors and the units are doing against each other. Each person stands there as the character they chose.
 */
export default function RankingPage({ tenantName, tenantLogo, brandColor, back = { to: '/learning', label: 'Meus treinamentos' }, sample, embedded = false }: {
  tenantName: string; tenantLogo?: string | null;
  /** The company's colour, which the whole page is made from. */
  brandColor?: string | null;
  /** A made-up ranking instead of the company's. */
  sample?: SampleRanking;
  /** Inside another page, which has the way back and the main landmark. */
  embedded?: boolean;
  /** Where the page came from: the trainings for a participant, the company's overview for who only manages it. */
  back?: { to: string; label: string };
}) {
  const [by, setBy] = useState<RankingBy>('people');
  const [scope, setScope] = useState<RankingScope>('all');
  const [period, setPeriod] = useState<RankingPeriod>('all');
  const { data, error, loading, reload } = useRanking(by, scope, period, sample);
  const reduced = prefersReducedMotion();
  const shown = data && data.visible !== false ? data : null;
  const head = shown?.head ?? null;
  // the participant's own character, for the column of their own; the views of sectors and units do not bring it
  const [myAvatar, setMyAvatar] = useState<string | null | undefined>(undefined);
  const seenAvatar = shown?.me ? shown.me.avatar ?? null : undefined;
  useEffect(() => { if (seenAvatar !== undefined) setMyAvatar(seenAvatar); }, [seenAvatar]);
  const buddy = !sample && myAvatar !== undefined;
  const wide = useWide();
  // a fanfare greets who comes to the ranking, once, as soon as it is on the screen
  const greeted = useRef(false);
  useEffect(() => {
    if (!shown || sample || embedded || greeted.current) return;
    greeted.current = true;
    playFanfare();
  }, [shown, sample, embedded]);

  const byOptions: { value: RankingBy; label: string }[] = [
    { value: 'people', label: 'Pessoas' },
    ...(head?.showGroups && head.hasSectors ? [{ value: 'sector' as const, label: 'Setores' }] : []),
    ...(head?.showGroups && head.hasUnits ? [{ value: 'unit' as const, label: 'Unidades' }] : []),
  ];
  const scopeOptions: { value: RankingScope; label: string }[] = by === 'unit' ? [] : [
    { value: 'all', label: 'Toda a empresa' },
    ...(head?.canScopeUnit ? [{ value: 'unit' as const, label: 'Minha unidade' }] : []),
    ...(by === 'people' && head?.canScopeSector ? [{ value: 'sector' as const, label: 'Meu setor' }] : []),
  ];
  const chooseBy = (next: RankingBy) => {
    setBy(next);
    // a sector is compared inside the company or the unit; the units, inside the company
    if (next === 'unit' || (next === 'sector' && scope === 'sector')) setScope('all');
  };

  return <MotionConfig reducedMotion="user">
    <Stage back={back} brandColor={brandColor} embedded={embedded} tenantLogo={tenantLogo} tenantName={tenantName} wide={buddy}>
      <div className={cn('mt-4 grid grid-cols-[minmax(0,1fr)] gap-5 lg:mt-8 lg:grid-cols-[minmax(0,23rem)_minmax(0,1fr)] lg:gap-14',
        buddy && 'xl:grid-cols-3 xl:gap-8 2xl:gap-12')}>
        <motion.div animate="shown" className="grid grid-cols-[minmax(0,1fr)] content-start gap-5 max-lg:contents lg:sticky lg:top-8 lg:self-start xl:static xl:self-stretch" initial={reduced ? false : 'hidden'}
          transition={{ staggerChildren: 0.07 }}>
          <motion.div className="grid min-w-0 grid-cols-[minmax(0,1fr)] justify-items-start gap-2.5 max-lg:order-1" variants={rise}>
            <Eyebrow icon={Trophy}>{tenantName}</Eyebrow>
            <h1 className="m-0 font-display text-[clamp(2rem,7vw,2.875rem)] leading-[1.04] font-bold tracking-[-0.02em] text-balance text-white">Ranking dos jogos</h1>
            <p className="m-0 max-w-prose text-[1.0625rem] leading-snug text-white/75 max-sm:text-base">
              Cada jogo concluído soma pontos para você{head?.showGroups && head.hasSectors ? ', para o seu setor' : ''}{head?.showGroups && head.hasUnits ? ' e para a sua unidade' : ''}.
            </p>
          </motion.div>

          {/* a made-up ranking has nobody's own place */}
          {shown && !sample && <motion.div className="max-lg:order-2" variants={rise}><Standing ranking={shown} /></motion.div>}

          {/* below the widest screens the character comes here, smaller, under the participant's place */}
          {buddy && !wide && <motion.div className="max-lg:order-3" variants={rise}><MyBuddy avatar={myAvatar ?? null} brandColor={brandColor} compact /></motion.div>}

          {shown && <motion.div className="grid justify-items-start gap-2 max-lg:order-4" variants={rise}>
            {byOptions.length > 1 && <Segmented label="O que comparar" onChange={chooseBy} options={byOptions} value={by} />}
            {scopeOptions.length > 1 && <Segmented label="Onde comparar" onChange={setScope} options={scopeOptions} size="sm" value={scope} />}
            <Segmented label="Período" onChange={setPeriod} options={[{ value: 'all', label: 'Geral' }, { value: 'today', label: 'Hoje' }]} size="sm" value={period} />
          </motion.div>}

          {head?.prize && <motion.p className="m-0 flex items-start gap-3 rounded-2xl bg-white/8 p-4 text-[0.9375rem] text-white/90 ring-1 ring-white/12 ring-inset max-lg:order-6" variants={rise}>
            <Gift aria-hidden="true" className="mt-0.5 size-5 shrink-0 text-signal" />{head.prize}
          </motion.p>}

          {shown && <motion.ul className="m-0 grid list-none gap-2 p-0 text-sm text-white/65 max-lg:order-7" variants={rise}>
            <Rule icon={Trophy}>Valem os jogos marcados com o troféu.</Rule>
            <Rule icon={Star}>Conta o seu melhor resultado em cada jogo.</Rule>
            {head?.showGroups && (head.hasSectors || head.hasUnits) && <Rule icon={Users}>Setores e unidades disputam pela média de pontos por pessoa.</Rule>}
          </motion.ul>}
        </motion.div>

        <section aria-busy={loading} aria-label="Classificação" className="min-w-0 max-lg:order-5">
          {error && <Message action={<ActionButton onClick={reload}><RefreshCw aria-hidden="true" className="size-4" />Tentar de novo</ActionButton>}
            text={error} title="O ranking não abriu" />}
          {data?.visible === false && <Message text="A empresa ainda não abriu o ranking. Seus pontos continuam sendo contados nos jogos que valem."
            title="Ranking fechado" />}
          {!data && !error && <Skeleton />}
          {shown && <div className={cn('transition-opacity duration-200', loading && 'opacity-60')}><Board compact={buddy && wide} ranking={shown} reduced={reduced} /></div>}
        </section>

        {/* on the widest screens, a column of its own: the participant's character, big, on its step */}
        {buddy && wide && <aside aria-label="Seu avatar" className="grid"><MyBuddy avatar={myAvatar ?? null} brandColor={brandColor} /></aside>}
      </div>
    </Stage>
  </MotionConfig>;
}

// ── The classification: podium and list ──────────────────────────────────────

/**
 * The podium and the list. `compact`: the three columns stand side by side and keep one height, so the list shows
 * the first few and then jumps, with the three dots, to where the participant is.
 */
function Board({ ranking, reduced, compact = false }: { ranking: Shown; reduced: boolean; compact?: boolean }) {
  const { head } = ranking;
  const people = head.by === 'people';
  const entries = people ? (ranking.people ?? []).map(personEntry) : (ranking.groups ?? []).map(groupEntry);
  const view = `${head.by}-${head.scope}-${head.period}`;
  const podium = entries.length >= 3 && entries[2].position === 3 ? entries.slice(0, 3) : [];
  const listed = entries.slice(podium.length);
  const mineAt = listed.findIndex(entry => entry.mine);
  const rows = compact ? listed.filter((_entry, index) => index < 4 || (mineAt >= 0 && Math.abs(index - mineAt) <= 1)) : listed;
  const best = Math.max(1, people ? 0 : ranking.best ?? entries[0]?.value ?? 0);
  // how the participant's own row is marked
  const mine = people ? 'você' : head.by === 'unit' ? 'sua unidade' : 'seu setor';
  // someone of the podium is the participant: the page celebrates it, once per view
  const onPodium = people && podium.some(entry => entry.mine);

  if (entries.length === 0) {
    return <Message icon text={head.period === 'today'
      ? 'Ninguém pontuou hoje ainda. Conclua um jogo marcado com o troféu e abra o placar do dia.'
      : 'Ninguém pontuou ainda. Conclua um jogo marcado com o troféu e seja a primeira pessoa do ranking.'}
      title="O placar está esperando por você" />;
  }

  return <AnimatePresence initial mode="wait">
    <motion.div animate={{ opacity: 1 }} className="relative grid gap-5" exit={{ opacity: 0, transition: { duration: 0.12 } }} initial={reduced ? false : { opacity: 0 }} key={view}>
      {onPodium && !reduced && <Confetti />}
      {podium.length === 3 && <ol aria-label="Os três primeiros" className="m-0 grid list-none grid-cols-[1fr_1.12fr_1fr] items-end gap-2 p-0 pt-8 sm:gap-3">
        {[podium[1], podium[0], podium[2]].map(entry => <PodiumPlace entry={entry} key={entry.key} mine={mine} people={people} reduced={reduced} />)}
      </ol>}
      {rows.length > 0 && <ol aria-label={podium.length ? 'Demais colocados' : 'Colocados'} className="m-0 list-none overflow-hidden rounded-3xl bg-white p-0 py-1.5 text-(--rank-ink) shadow-[0_28px_56px_-30px_rgb(0_0_0/80%)]">
        {rows.map((entry, index) => {
          const previous = index === 0 ? podium[podium.length - 1] : rows[index - 1];
          const jumped = !!previous && entry.position !== previous.position + 1;
          return <Row best={best} entry={entry} first={index === 0} index={index} jumped={jumped} key={entry.key} mine={mine} people={people} reduced={reduced} />;
        })}
        {/* more people below the last one shown */}
        {rows.length > 0 && rows[rows.length - 1] !== listed[listed.length - 1] && <li aria-hidden="true" className="flex justify-center gap-1.5 border-t border-[#e7e9e8] py-1.5">
          {[0, 1, 2].map(dot => <span className="size-1 rounded-full bg-[#bfc4c2]" key={dot} />)}
        </li>}
      </ol>}
      <p className="m-0 text-center text-sm text-white/55">
        {people
          ? `${plural(ranking.ranked, 'pessoa', 'pessoas')} no ranking${ranking.participants ? ` · ${whole(Math.max(0, ranking.participants - ranking.ranked))} ainda sem pontos` : ''}`
          : plural(ranking.ranked, head.by === 'unit' ? 'unidade' : 'setor', head.by === 'unit' ? 'unidades' : 'setores')}
      </p>
    </motion.div>
  </AnimatePresence>;
}

const steps = {
  1: { order: 2, height: '7.75rem', avatar: 'size-[4.5rem] text-xl ring-4 ring-signal', step: 'bg-linear-to-b from-signal to-[#e0b23a] text-[#3b2a00]' },
  2: { order: 1, height: '5.75rem', avatar: 'size-14 text-base ring-2 ring-white/70', step: 'bg-linear-to-b from-white/22 to-white/10 text-white' },
  3: { order: 0, height: '4.5rem', avatar: 'size-14 text-base ring-2 ring-white/45', step: 'bg-linear-to-b from-white/14 to-white/6 text-white' },
} as const;

function PodiumPlace({ entry, people, mine, reduced }: { entry: Entry; people: boolean; mine: string; reduced: boolean }) {
  const place = steps[entry.position as 1 | 2 | 3];
  // third arrives, then second, then the first
  const delay = 0.15 + place.order * 0.16;
  return <li className="flex min-w-0 flex-col items-center text-center">
    <motion.div animate={{ opacity: 1, y: 0, scale: 1 }} className="relative grid justify-items-center" initial={reduced ? false : { opacity: 0, y: 18, scale: 0.8 }}
      transition={{ delay: delay + 0.2, type: 'spring', stiffness: 320, damping: 20 }}>
      {entry.position === 1 && <>
        <motion.span animate={{ opacity: 1, y: 0, rotate: 0 }} aria-hidden="true" className="absolute -top-7 z-10 text-signal drop-shadow-[0_4px_10px_rgb(255_209_102/55%)]"
          initial={reduced ? false : { opacity: 0, y: -22, rotate: -18 }} transition={{ delay: delay + 0.55, type: 'spring', stiffness: 300, damping: 14 }}>
          <Crown className="size-7" fill="currentColor" />
        </motion.span>
        <Sparkle className="absolute -top-2 -right-4 size-3.5 text-signal opacity-0 motion-safe:animate-twinkle" />
        <Sparkle className="absolute top-8 -left-5 size-2.5 text-white opacity-0 motion-safe:animate-twinkle [animation-delay:900ms]" />
        <Sparkle className="absolute -right-6 bottom-1 size-2 text-(--rank-tint) opacity-0 motion-safe:animate-twinkle [animation-delay:1500ms]" />
      </>}
      <Avatar className={cn(place.avatar, entry.mine ? 'bg-white text-(--rank-ink)' : 'bg-white/14 text-white')} key={entry.picture} name={entry.name} picture={entry.picture} />
    </motion.div>
    <motion.div animate={{ height: place.height }} className={cn('mt-2.5 grid w-full content-start justify-items-center overflow-hidden rounded-t-2xl pt-2.5 shadow-[inset_0_1px_0_rgb(255_255_255/35%)]', place.step)}
      initial={reduced ? false : { height: 0 }} transition={{ delay, duration: 0.7, ease: [0.16, 1, 0.3, 1] }}>
      <span className="font-display text-2xl leading-none font-bold">{entry.position}º</span>
      <span className="mt-1 text-sm leading-tight font-bold tabular-nums"><CountUp delay={delay + 0.2} value={entry.value} /> pts</span>
      {!people && <span className="text-[0.6875rem] leading-tight opacity-75">por pessoa</span>}
    </motion.div>
    <strong className="mt-2.5 line-clamp-2 max-w-full text-[0.9375rem] leading-tight font-bold [overflow-wrap:anywhere] text-white">{entry.name}</strong>
    {entry.mine && <span className="mt-1 rounded-full bg-white px-2 py-0.5 text-[0.6875rem] leading-tight font-bold tracking-[0.04em] text-(--rank-ink) uppercase">{mine}</span>}
    {entry.detail && <span className="mt-0.5 line-clamp-1 max-w-full text-xs text-white/60">{entry.detail}</span>}
  </li>;
}

function Row({ entry, index, first, jumped, people, mine, best, reduced }: {
  entry: Entry; index: number; first: boolean; jumped: boolean; people: boolean; mine: string; best: number; reduced: boolean;
}) {
  const delay = 0.3 + Math.min(index, 10) * 0.045;
  return <>
    {/* the list skips from the first ones to where the participant is */}
    {jumped && <li aria-hidden="true" className="flex justify-center gap-1.5 border-t border-[#e7e9e8] py-1.5">
      {[0, 1, 2].map(dot => <span className="size-1 rounded-full bg-[#bfc4c2]" key={dot} />)}
    </li>}
    <motion.li animate={{ opacity: 1, x: 0 }} className={cn('relative flex items-center gap-3 px-4 py-2.5 sm:px-5', !first && 'border-t border-[#e7e9e8]', entry.mine && 'bg-(--rank-soft)')}
      initial={reduced ? false : { opacity: 0, x: 18 }} transition={{ delay, duration: 0.4, ease: [0.16, 1, 0.3, 1] }}>
      {entry.mine && <span aria-hidden="true" className="absolute inset-y-2 left-0 w-1 rounded-r-full bg-(--rank-strong)" />}
      <span className="w-9 shrink-0 font-display text-base font-bold tabular-nums text-[#5b6461]">{entry.position}º</span>
      <Avatar className={cn('size-10 text-sm text-white', entry.mine ? 'bg-(--rank-strong)' : 'bg-(--rank-ink)')} key={entry.picture} name={entry.name} picture={entry.picture} />
      <span className="grid min-w-0 flex-1 gap-0.5">
        <strong className="flex min-w-0 items-center gap-1.5 text-base leading-tight font-bold">
          <span className="truncate">{entry.name}</span>
          {entry.mine && <span className="shrink-0 rounded-full bg-(--rank-strong) px-2 py-0.5 text-[0.6875rem] leading-tight font-bold tracking-[0.04em] text-white uppercase">{mine}</span>}
        </strong>
        <span className="flex min-w-0 items-center gap-1 text-[0.8125rem] leading-tight text-[#5b6461]">
          {people && !!entry.stars && <span className="inline-flex shrink-0 items-center gap-0.5 font-semibold text-[#8a6100]">
            <Star aria-hidden="true" className="size-3 text-[#f5b301]" fill="currentColor" /><span className="tabular-nums">{entry.stars}</span>
            <span className="sr-only"> estrelas</span>{entry.detail && <span aria-hidden="true"> ·</span>}
          </span>}
          <span className="truncate">
            {people ? entry.detail : [entry.detail, `${entry.players} de ${entry.members} jogaram`].filter(Boolean).join(' · ')}
          </span>
        </span>
        {!people && <span aria-hidden="true" className="mt-1 block h-1.5 overflow-hidden rounded-full bg-[#e3e6e5]">
          <motion.span animate={{ width: `${Math.max(3, Math.round(entry.value / best * 100))}%` }} className="block h-full rounded-full bg-(--rank-strong)"
            initial={reduced ? false : { width: 0 }} transition={{ delay: delay + 0.1, duration: 0.7, ease: [0.16, 1, 0.3, 1] }} />
        </span>}
      </span>
      <span className="grid shrink-0 justify-items-end leading-tight">
        <strong className="font-display text-lg font-bold tabular-nums">{whole(entry.value)}</strong>
        <span className="text-xs text-[#5b6461]">{people ? 'pontos' : 'por pessoa'}</span>
      </span>
    </motion.li>
  </>;
}

// ── Where the participant stands ─────────────────────────────────────────────

function Standing({ ranking }: { ranking: Shown }) {
  const { head } = ranking;
  const where = head.scope === 'unit' ? `em ${head.myUnit ?? 'sua unidade'}` : head.scope === 'sector' ? `no setor ${head.mySector ?? ''}`.trim() : 'na empresa';

  if (head.by !== 'people') {
    const mine = ranking.myGroup;
    const kind = head.by === 'unit' ? 'unidade' : 'setor';
    if (!mine) return <Aside title={`Você ainda não está em ${head.by === 'unit' ? 'uma unidade' : 'um setor'}`}>
      Peça à sua empresa para colocar você {head.by === 'unit' ? 'na sua unidade' : 'no seu setor'} e entre nesta disputa.
    </Aside>;
    return <Card position={mine.position}>
      <strong className="font-display text-lg leading-tight font-bold">{head.by === 'unit' ? 'Sua' : 'Seu'} {kind}: {mine.name}</strong>
      <span className="text-[0.9375rem] leading-snug text-(--rank-ink)/80">
        <span className="font-bold tabular-nums">{whole(mine.average)}</span> pontos por pessoa. {mine.players} de {plural(mine.members, 'pessoa já jogou', 'pessoas já jogaram')}.
      </span>
    </Card>;
  }

  const me = ranking.me;
  // the administration reads the ranking without playing: it has no card
  if (!me) return null;
  if (me.position === null) return <Aside title={`Você tem 0 pontos${head.period === 'today' ? ' hoje' : ''}`}>
    Conclua um jogo que vale pontos, os marcados com o troféu, para entrar na lista{head.period === 'today' ? ' de hoje' : ''}.
  </Aside>;
  const gap = me.ahead ? Math.max(1, me.ahead.points - me.points + 1) : 0;
  return <Card position={me.position}>
    <strong className="font-display text-lg leading-tight font-bold"><CountUp value={me.points} /> {me.points === 1 ? 'ponto' : 'pontos'} {where}</strong>
    <span className="text-[0.9375rem] leading-snug text-(--rank-ink)/80">
      {me.ahead ? `${gap === 1 ? 'Falta 1 ponto' : `Faltam ${whole(gap)} pontos`} para passar ${me.ahead.name}.` : 'Você está em primeiro lugar. Continue assim!'}
    </span>
    <span className="mt-1 flex flex-wrap gap-1.5 text-[0.8125rem] font-bold">
      <span className="inline-flex items-center gap-1 rounded-full bg-(--rank-soft) px-2.5 py-1">
        <Star aria-hidden="true" className="size-3.5 text-[#f5b301]" fill="currentColor" />{plural(me.stars, 'estrela', 'estrelas')}
      </span>
      <span className="rounded-full bg-(--rank-soft) px-2.5 py-1">{plural(me.games, 'jogo', 'jogos')}</span>
    </span>
  </Card>;
}

/** The participant's own place: white, with the position in the company's colour. */
function Card({ position, children }: { position: number; children: ReactNode }) {
  return <div className="relative overflow-hidden rounded-3xl bg-white text-(--rank-ink) shadow-[0_24px_48px_-26px_rgb(0_0_0/70%)]">
    <div className="relative z-[1] flex items-center gap-4 p-5">
      <span className="shrink-0 font-display text-[3.25rem] leading-none font-bold tabular-nums text-(--rank-strong)"><CountUp duration={0.7} value={position} />º</span>
      <div className="grid min-w-0 flex-1 gap-1">{children}</div>
    </div>
    <span aria-hidden="true" className="pointer-events-none absolute inset-y-0 left-0 hidden w-1/5 bg-linear-to-r from-transparent via-(--rank-soft) to-transparent motion-safe:block motion-safe:animate-shine" />
  </div>;
}

function Aside({ title, children }: { title: string; children: ReactNode }) {
  return <div className="flex items-start gap-3.5 rounded-3xl bg-white/8 p-5 ring-1 ring-white/14 ring-inset">
    <span aria-hidden="true" className="grid size-11 shrink-0 place-items-center rounded-full bg-(--rank-tint) text-(--rank-ink)"><Trophy className="size-5" /></span>
    <div className="grid min-w-0 gap-1">
      <strong className="font-display text-lg leading-tight font-bold text-white">{title}</strong>
      <span className="text-[0.9375rem] leading-snug text-white/75">{children}</span>
    </div>
  </div>;
}

// ── The participant's own character ──────────────────────────────────────────

/** Screens wide enough for three columns: the character gets one of its own. */
const wideQuery = '(min-width: 80rem)';
function useWide() {
  return useSyncExternalStore(
    change => { const query = window.matchMedia(wideQuery); query.addEventListener('change', change); return () => query.removeEventListener('change', change); },
    () => window.matchMedia(wideQuery).matches,
    () => false);
}

/**
 * Only the participant's own character, alive in 3D on a step in the company's colour: tapping it makes it move. Who
 * chose none sees the first one of the library and is invited to choose.
 */
function MyBuddy({ avatar, brandColor, compact = false }: { avatar: string | null; brandColor?: string | null; compact?: boolean }) {
  const [url, setUrl] = useState<string | null>(null);
  const [platform] = useState(() => stagePlatform(brandColor));
  const slug = avatar ?? defaultLook;
  useEffect(() => {
    let current = true;
    void modelUrl(slug).then(found => { if (current && found) setUrl(found); });
    return () => { current = false; };
  }, [slug]);
  return <div className={cn('relative overflow-hidden rounded-[2rem] bg-white/6 ring-1 ring-white/12 ring-inset', !compact && 'grid h-full grid-rows-[minmax(24rem,1fr)_auto]')}>
    <div aria-hidden="true" className="pointer-events-none absolute inset-0 bg-[radial-gradient(70%_55%_at_50%_40%,var(--rank-glow)_0%,transparent_100%)] opacity-80" />
    <div className={cn('relative', compact && 'h-64 sm:h-72')}>
      {url && <LearnerBuddy className="absolute inset-0" done={0} modelUrl={url} platform={platform} stage storageKey="ranking" total={0} />}
    </div>
    <Link className="relative flex min-h-12 items-center justify-center gap-2 border-t border-white/10 px-5 font-display text-[0.9375rem] font-bold text-white no-underline transition-colors hover:bg-white/8 focus-visible:outline-2 focus-visible:-outline-offset-2 focus-visible:outline-(--rank-tint)"
      to={avatarEditor}>
      <Pencil aria-hidden="true" className="size-4 text-(--rank-tint)" />{avatar ? 'Editar avatar' : 'Escolha o seu avatar'}
    </Link>
  </div>;
}

// ── Small pieces ─────────────────────────────────────────────────────────────

/** The picture the person chose, or the initials of their name. */
function Avatar({ name, picture, className }: { name: string; picture?: string | null; className?: string }) {
  const [broken, setBroken] = useState(false);
  if (picture && !broken) {
    return <img alt="" className={cn('shrink-0 rounded-full object-cover', className)} decoding="async" loading="lazy" onError={() => setBroken(true)} src={picture} />;
  }
  const words = name.trim().split(/\s+/).filter(Boolean);
  const initials = `${words[0]?.[0] ?? ''}${words.length > 1 ? words[words.length - 1][0] : ''}`.toLocaleUpperCase('pt-BR');
  return <span aria-hidden="true" className={cn('grid shrink-0 place-items-center rounded-full font-display font-bold', className)}>{initials}</span>;
}

function Rule({ icon: Icon, children }: { icon: typeof Trophy; children: ReactNode }) {
  return <li className="flex items-start gap-2.5"><Icon aria-hidden="true" className="mt-0.5 size-4 shrink-0 text-(--rank-tint)" />{children}</li>;
}

function Message({ title, text, action, icon = false }: { title: string; text: string; action?: ReactNode; icon?: boolean }) {
  return <div className="grid justify-items-center gap-3 rounded-3xl bg-white/8 px-6 py-12 text-center ring-1 ring-white/12 ring-inset" role="status">
    {icon && <span aria-hidden="true" className="relative mb-1 grid size-16 place-items-center rounded-full bg-signal text-[#3b2a00]">
      <Trophy className="size-7" />
      <Sparkle className="absolute -top-2 -right-3 size-3.5 text-signal opacity-0 motion-safe:animate-twinkle" />
      <Sparkle className="absolute bottom-0 -left-4 size-2.5 text-white opacity-0 motion-safe:animate-twinkle [animation-delay:1100ms]" />
    </span>}
    <h2 className="m-0 font-display text-xl font-bold text-white">{title}</h2>
    <p className="m-0 max-w-md text-[0.9375rem] text-white/75">{text}</p>
    {action}
  </div>;
}

function Skeleton() {
  return <div aria-hidden="true" className="grid gap-5">
    <div className="grid grid-cols-[1fr_1.12fr_1fr] items-end gap-3 pt-8">
      {['h-36', 'h-44', 'h-32'].map(height => <div className={cn('animate-pulse rounded-t-2xl bg-white/8 motion-reduce:animate-none', height)} key={height} />)}
    </div>
    <div className="grid gap-px overflow-hidden rounded-3xl bg-white/6">
      {[0, 1, 2, 3, 4, 5].map(row => <div className="h-[3.75rem] animate-pulse bg-white/6 motion-reduce:animate-none" key={row} />)}
    </div>
  </div>;
}

const confettiColors = ['#ffd166', 'var(--rank-tint)', '#ffffff', 'var(--rank-strong)', '#ffd166'];
function Confetti() {
  const [pieces] = useState(() => Array.from({ length: 40 }, (_, index) => ({
    id: index,
    x: (Math.random() - 0.5) * 620,
    y: 220 + Math.random() * 280,
    rotate: (Math.random() - 0.5) * 720,
    delay: 0.9 + Math.random() * 0.3,
    color: confettiColors[index % confettiColors.length],
    wide: index % 3 === 0,
  })));
  return <div aria-hidden="true" className="pointer-events-none absolute inset-x-0 top-12 z-10 flex justify-center">
    {pieces.map(piece => <motion.span animate={{ x: piece.x, y: piece.y, rotate: piece.rotate, opacity: [0, 1, 1, 0] }}
      className={cn('absolute rounded-[2px]', piece.wide ? 'h-2 w-3' : 'h-3 w-1.5')} initial={{ x: 0, y: 0, opacity: 0 }} key={piece.id}
      style={{ backgroundColor: piece.color }} transition={{ duration: 1.9, delay: piece.delay, ease: [0.2, 0.7, 0.4, 1] }} />)}
  </div>;
}

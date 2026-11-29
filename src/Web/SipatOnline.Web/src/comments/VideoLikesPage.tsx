import { Building2, ChevronDown, Heart, Lightbulb, MessageCircle, MessageCircleHeart, MessageSquareHeart, Percent, Play, Quote, TrendingDown, TrendingUp, Users, Video, type LucideIcon } from 'lucide-react';
import { AnimatePresence, motion, useReducedMotion } from 'motion/react';
import { useCallback, useEffect, useRef, useState, type ReactNode } from 'react';
import {
  getVideoLikeConversation, getVideoLikeReport, type VideoLikeAttention, type VideoLikeConversation, type VideoLikeReport, type VideoLikeRow, type VideoLikeThread, type VideoLikeTopComment,
  type VideoLikeWords,
} from '@/api';
import { Button } from '@/components/ui/button';
import { CountUp } from '@/components/ui/count-up';
import { Field } from '@/components/ui/field';
import { NativeSelect } from '@/components/ui/input';
import { EmptyState, Page, PageHeader } from '@/components/ui/page';
import { Sparkle } from '@/components/ui/sparkle';
import LoadingState from '@/LoadingState';
import { cn } from '@/lib/utils';
import { cascade, lift } from '@/ui/motion';
import { commentTime } from './commentText';

const heartRed = '#ff4d6d';
const whole = (value: number) => value.toLocaleString('pt-BR');
const plural = (count: number, one: string, many: string) => `${whole(count)} ${count === 1 ? one : many}`;
/** Gold, silver and bronze for the first three, as in the ranking. */
/**
 * The scroll of the lists inside the squares: a thin rounded bar in the green of the platform, stronger under the
 * pointer, never the browser's grey one (the standard properties where they exist, the webkit ones elsewhere).
 */
const scroll = [
  'overflow-y-auto overscroll-contain [scrollbar-width:thin] [scrollbar-color:rgb(18_51_44/22%)_transparent] hover:[scrollbar-color:rgb(18_51_44/42%)_transparent]',
  '[&::-webkit-scrollbar]:w-1.5 [&::-webkit-scrollbar-track]:bg-transparent [&::-webkit-scrollbar-thumb]:rounded-full [&::-webkit-scrollbar-thumb]:bg-[rgb(18_51_44/22%)]',
  'hover:[&::-webkit-scrollbar-thumb]:bg-[rgb(18_51_44/42%)]',
].join(' ');
const medals = ['bg-signal text-forest', 'bg-[#dfe6e3] text-foreground', 'bg-[#f1d9c2] text-[#6b3c12]'];
const periods = [{ value: '', label: 'Todo o período' }, { value: '7', label: 'Últimos 7 dias' }, { value: '30', label: 'Últimos 30 dias' }, { value: '90', label: 'Últimos 90 dias' }];
type Order = 'likes' | 'rate' | 'feedbacks';
const orders: { value: Order; label: string }[] = [{ value: 'likes', label: 'Mais curtidos' }, { value: 'rate', label: 'Maior taxa' }, { value: 'feedbacks', label: 'Mais feedbacks' }];
const dayLabel = new Intl.DateTimeFormat('pt-BR', { weekday: 'short', day: '2-digit', month: '2-digit', timeZone: 'UTC' });
const shortDay = new Intl.DateTimeFormat('pt-BR', { day: '2-digit', month: '2-digit', timeZone: 'UTC' });
const asDate = (day: string) => new Date(`${day}T00:00:00Z`);

/**
 * The operation's view of the likes: which videos people like the most, in every company or in one, over a period;
 * how much of who watched liked them, the feedbacks of the likes (the box after liking) and the comments under the
 * videos, the days with more likes, and the videos many watched and few liked.
 */
export default function VideoLikesPage() {
  const [companyId, setCompanyId] = useState('');
  const [period, setPeriod] = useState('');
  const [report, setReport] = useState<VideoLikeReport | null>(null);
  const [companies, setCompanies] = useState<VideoLikeReport['companies']>([]);
  const [error, setError] = useState('');
  const [open, setOpen] = useState<string | null>(null);
  const [order, setOrder] = useState<Order>('likes');

  const load = useCallback(() => {
    let current = true;
    setError('');
    getVideoLikeReport(companyId || undefined, period ? Number(period) : undefined).then(
      loaded => {
        if (!current) return;
        setReport(loaded);
        // the filter keeps every company that has likes, whichever one is chosen
        if (!companyId) setCompanies(loaded.companies);
      },
      (failure: unknown) => { if (current) setError(failure instanceof Error ? failure.message : 'Não foi possível carregar as curtidas.'); });
    return () => { current = false; };
  }, [companyId, period]);
  useEffect(() => load(), [load]);

  const choose = (reference: string) => {
    setOpen(reference);
    // the row of the video, opened, comes into sight
    window.requestAnimationFrame(() => document.getElementById(`like-row-${reference}`)?.scrollIntoView({ behavior: 'smooth', block: 'center' }));
  };
  const companyName = companies.find(item => item.id === companyId)?.name;
  const periodName = periods.find(item => item.value === period)?.label.toLowerCase() ?? '';
  const sorted = report ? [...report.rows].sort((a, b) =>
    order === 'rate' ? b.rate - a.rate || b.likes - a.likes
      : order === 'feedbacks' ? b.feedbacks - a.feedbacks || b.likes - a.likes
        : 0) : [];

  return (
    <Page>
      <PageHeader
        actions={<>
          {companies.length > 0 && <Field className="min-w-56" htmlFor="likes-company" label="Empresa">
            <NativeSelect id="likes-company" onChange={event => { setCompanyId(event.target.value); setOpen(null); }} value={companyId}>
              <option value="">Todas as empresas</option>
              {companies.map(company => <option key={company.id} value={company.id}>{company.name} ({whole(company.likes)})</option>)}
            </NativeSelect>
          </Field>}
          <Field className="min-w-44" htmlFor="likes-period" label="Período">
            <NativeSelect id="likes-period" onChange={event => { setPeriod(event.target.value); setOpen(null); }} value={period}>
              {periods.map(item => <option key={item.value} value={item.value}>{item.label}</option>)}
            </NativeSelect>
          </Field>
        </>}
        description={companyName ? `Os vídeos que as pessoas da ${companyName} mais curtiram.` : 'Os vídeos que as pessoas mais curtiram, em todas as empresas.'}
        eyebrow="OPERAÇÃO"
        title="Curtidas dos vídeos"
      />

      {error && <div className="flex flex-wrap items-center gap-3 rounded-md bg-destructive-soft px-3 py-2" role="alert">
        <p className="m-0 text-sm font-medium text-destructive">{error}</p>
        <Button onClick={load} size="sm" variant="outline">Tentar novamente</Button>
      </div>}
      {!report && !error && <LoadingState className="list-state">Carregando as curtidas...</LoadingState>}

      {report && <>
        <Hero period={period} report={report} />
        {/* three squares side by side: the days, the latest feedbacks and the most liked comments */}
        <div className="grid items-stretch gap-4 lg:grid-cols-2 xl:grid-cols-3">
          <DaysChart days={report.days} title={period ? `Curtidas por dia · ${periodName}` : 'Curtidas por dia · últimos 90 dias'} />
          <LatestFeedback items={report.latestFeedback} />
          <TopComments items={report.topComments} />
        </div>
        {report.rows.length === 0
          ? <EmptyState description="Quando os participantes curtirem os vídeos dos treinamentos, eles aparecem aqui, dos mais curtidos aos menos." title={period ? 'Nenhuma curtida neste período' : 'Nenhuma curtida ainda'} />
          : <section aria-labelledby="likes-top" className="grid gap-3">
              <h2 className="m-0 text-base font-semibold" id="likes-top">Os mais curtidos</h2>
              <ol className={cn('m-0 grid list-none grid-cols-[repeat(auto-fill,minmax(min(100%,16rem),1fr))] gap-4 p-0', cascade)}>
                {report.rows.slice(0, 3).map((row, index) => <li key={row.reference}><TopCard onOpen={() => choose(row.reference)} position={index + 1} row={row} /></li>)}
              </ol>
            </section>}
        {report.attention.length > 0 && <Attention items={report.attention} />}
        {report.rows.length > 0 && <section aria-labelledby="likes-all" className="grid gap-3">
          <div className="flex flex-wrap items-end justify-between gap-3">
            <h2 className="m-0 text-base font-semibold" id="likes-all">Todos os vídeos curtidos <span className="font-normal text-muted-foreground">· {whole(report.rows.length)}</span></h2>
            <div aria-label="Ordenar os vídeos" className="inline-flex rounded-lg bg-muted p-1" role="group">
              {orders.map(item => <button aria-pressed={order === item.value}
                className={cn('m-0 min-h-8 cursor-pointer rounded-md border-0 px-3 text-[0.8125rem] font-medium transition-[background-color,color,box-shadow] duration-150',
                  order === item.value ? 'bg-card text-foreground shadow-card' : 'bg-transparent text-muted-foreground hover:text-foreground')}
                key={item.value} onClick={() => setOrder(item.value)} type="button">{item.label}</button>)}
            </div>
          </div>
          <ol className={cn('m-0 grid list-none gap-3 p-0', cascade)}>
            {sorted.map(row => <Row expanded={open === row.reference} key={row.reference} onToggle={() => setOpen(open === row.reference ? null : row.reference)}
              companyId={companyId} position={report.rows.indexOf(row) + 1} row={row} />)}
          </ol>
        </section>}
      </>}
    </Page>
  );
}

/** The totals, on the dark green of the platform: how many likes (and how it moved), from how many people, on how many videos. */
function Hero({ report, period }: { report: VideoLikeReport; period: string }) {
  // with nothing in the period before, a percentage would mean nothing: it says so in words
  const change = report.previousLikes === null || report.previousLikes === 0 ? null
    : Math.round((report.likes - report.previousLikes) / report.previousLikes * 100);
  const withFeedback = report.likes > 0 ? Math.round(report.feedbacks / report.likes * 100) : 0;
  return <section aria-label="Números das curtidas"
    className="relative grid items-center gap-6 overflow-hidden rounded-2xl bg-[radial-gradient(120%_120%_at_0%_0%,#1d4a3f_0%,var(--color-forest-deep)_62%)] p-6 text-white shadow-[0_24px_48px_-28px_rgb(11_36_31/70%)] md:p-8 xl:grid-cols-[auto_minmax(0,1fr)]">
    <div className="flex items-center gap-5">
      <span aria-hidden="true" className="relative grid size-16 shrink-0 place-items-center rounded-full bg-white/8 ring-1 ring-white/12 ring-inset">
        <Heart className="size-8" fill={heartRed} stroke={heartRed} />
        <Sparkle className="absolute -top-1 -right-1 size-3.5 text-signal opacity-0 motion-safe:animate-twinkle" />
        <Sparkle className="absolute -bottom-0.5 -left-1.5 size-2.5 text-white opacity-0 motion-safe:animate-twinkle motion-safe:[animation-delay:900ms]" />
      </span>
      <div className="grid gap-1">
        <strong className="text-[clamp(2.25rem,5vw,3rem)] leading-none font-semibold tracking-tight tabular-nums"><CountUp value={report.likes} /></strong>
        <span className="text-[0.9375rem] text-white/70">{report.likes === 1 ? 'curtida' : 'curtidas'} nos vídeos</span>
        {change !== null && <span className={cn('inline-flex w-max items-center gap-1 rounded-full px-2 py-0.5 text-xs font-semibold tabular-nums',
          change > 0 ? 'bg-mint/15 text-mint' : change < 0 ? 'bg-[#ff8fa3]/15 text-[#ffb3c0]' : 'bg-white/10 text-white/70')}>
          {change > 0 ? <TrendingUp aria-hidden="true" className="size-3.5" /> : change < 0 ? <TrendingDown aria-hidden="true" className="size-3.5" /> : null}
          {change > 0 ? '+' : ''}{change}% frente aos {period} dias anteriores
        </span>}
        {report.previousLikes === 0 && <span className="inline-flex w-max rounded-full bg-white/10 px-2 py-0.5 text-xs font-semibold text-white/70">
          Nenhuma nos {period} dias anteriores
        </span>}
      </div>
    </div>
    <dl className="m-0 grid grid-cols-2 gap-3 sm:grid-cols-3">
      <HeroFigure icon={Video} label="Vídeos curtidos" value={report.videos} />
      <HeroFigure icon={Users} label="Pessoas que curtiram" value={report.people} />
      <HeroFigure icon={Percent} label="Taxa de curtida" note="de quem assistiu" suffix="%" value={report.rate} />
      <HeroFigure icon={MessageSquareHeart} label="Feedbacks" note={`${withFeedback}% das curtidas`} value={report.feedbacks} />
      <HeroFigure icon={MessageCircle} label="Comentários e respostas" note={`${plural(report.comments, 'comentário', 'comentários')} · ${plural(report.replies, 'resposta', 'respostas')}`}
        value={report.comments + report.replies} />
      <HeroFigure icon={Heart} label="Curtidas em comentários" value={report.commentLikes}
        note={report.comments + report.replies > 0 ? `${(report.commentLikes / (report.comments + report.replies)).toLocaleString('pt-BR', { maximumFractionDigits: 1 })} por comentário ou resposta` : 'nos comentários e respostas'} />
    </dl>
  </section>;
}

function HeroFigure({ icon: Icon, label, value, suffix = '', note }: { icon: LucideIcon; label: string; value: number; suffix?: string; note?: string }) {
  return <div className="grid content-start gap-1 rounded-xl bg-white/6 px-4 py-3 ring-1 ring-white/10 ring-inset">
    <dt className="flex items-center gap-1.5 text-xs font-medium text-white/65"><Icon aria-hidden="true" className="size-3.5 text-mint" />{label}</dt>
    <dd className="m-0 text-2xl leading-tight font-semibold tabular-nums"><CountUp delay={0.15} value={value} />{suffix}</dd>
    {note && <dd className="m-0 text-xs text-white/50">{note}</dd>}
  </div>;
}

/** The likes of each day as thin bars, with the number of the day under the pointer. A table says the same for screen readers. */
function DaysChart({ days, title }: { days: VideoLikeReport['days']; title: string }) {
  const reduced = useReducedMotion();
  const [hover, setHover] = useState<number | null>(null);
  const top = Math.max(1, ...days.map(day => day.likes));
  const total = days.reduce((sum, day) => sum + day.likes, 0);
  const best = days.reduce((found, day) => (day.likes > found.likes ? day : found), days[0] ?? { day: '', likes: 0 });
  const marks = days.length > 1 ? [0, Math.floor((days.length - 1) / 2), days.length - 1] : [0];
  const shown = hover === null ? null : days[hover];
  return <section aria-labelledby="likes-days" className="grid gap-4 rounded-lg bg-card p-5 shadow-card">
    <header className="flex flex-wrap items-baseline justify-between gap-2">
      <h2 className="m-0 text-base font-semibold" id="likes-days">{title}</h2>
      <p className="m-0 text-[0.8125rem] text-muted-foreground">
        {total === 0 ? 'Nenhuma curtida nestes dias' : <>Melhor dia: <strong className="font-semibold text-foreground">{dayLabel.format(asDate(best.day))}</strong> · {plural(best.likes, 'curtida', 'curtidas')}</>}
      </p>
    </header>
    <div aria-hidden="true" className="relative">
      <div className="pointer-events-none absolute inset-x-0 top-0 flex items-center gap-2 text-[0.6875rem] text-muted-foreground tabular-nums">
        <span>{whole(top)}</span><span className="h-px flex-1 border-t border-dashed border-border" />
      </div>
      <div className="flex h-40 items-end gap-[2px] border-b border-border pt-5" onMouseLeave={() => setHover(null)}>
        {days.map((day, index) => <div className="group relative flex h-full min-w-0 flex-1 cursor-default items-end" key={day.day} onMouseEnter={() => setHover(index)}>
          <motion.span animate={{ height: day.likes ? `${Math.max(4, day.likes / top * 100)}%` : '2px' }}
            className={cn('block w-full rounded-t-[4px] transition-colors duration-150', day.likes ? (hover === index ? 'bg-[#e0334f]' : 'bg-[#ff4d6d]') : 'bg-border')}
            initial={reduced ? false : { height: 0 }} transition={{ duration: 0.6, delay: reduced ? 0 : Math.min(index * 0.008, 0.4), ease: [0.16, 1, 0.3, 1] }} />
        </div>)}
      </div>
      {shown && hover !== null && <div className="pointer-events-none absolute -top-2 z-10 -translate-x-1/2 -translate-y-full rounded-lg bg-forest-deep px-2.5 py-1.5 text-xs whitespace-nowrap text-white shadow-overlay"
        style={{ left: `${(hover + 0.5) / days.length * 100}%` }}>
        <strong className="font-semibold tabular-nums">{plural(shown.likes, 'curtida', 'curtidas')}</strong> · {dayLabel.format(asDate(shown.day))}
      </div>}
      <div className="relative mt-1.5 h-4 text-[0.6875rem] text-muted-foreground tabular-nums">
        {marks.map((index, position) => days[index] && <span className={cn('absolute', position === 0 ? 'left-0' : position === marks.length - 1 ? 'right-0' : '-translate-x-1/2')}
          key={index} style={position > 0 && position < marks.length - 1 ? { left: `${(index + 0.5) / days.length * 100}%` } : undefined}>{shortDay.format(asDate(days[index].day))}</span>)}
      </div>
    </div>
    <table className="sr-only">
      <caption>{title}</caption>
      <thead><tr><th scope="col">Dia</th><th scope="col">Curtidas</th></tr></thead>
      <tbody>{days.filter(day => day.likes > 0).map(day => <tr key={day.day}><td>{dayLabel.format(asDate(day.day))}</td><td>{day.likes}</td></tr>)}</tbody>
    </table>
  </section>;
}

/**
 * The comments under the videos that people liked the most: the first three with a medal, the rest (up to ten) one tap
 * away. Each one carries its video as a small card with its picture, so it is clear what the words are about.
 */
function TopComments({ items }: { items: VideoLikeTopComment[] }) {
  // only the first one in sight: the list is as tall as it, and the rest (up to ten) scroll under it, one at a time
  const list = useRef<HTMLOListElement>(null);
  const [height, setHeight] = useState<number>();
  useEffect(() => {
    const first = list.current?.firstElementChild as HTMLElement | null;
    if (!first) return undefined;
    const measure = () => setHeight(first.offsetHeight);
    measure();
    if (typeof ResizeObserver === 'undefined') return undefined;
    const observer = new ResizeObserver(measure);
    observer.observe(first);
    return () => observer.disconnect();
  }, [items]);
  return <section aria-labelledby="likes-top-comments" className="grid content-start gap-3 rounded-lg bg-card p-5 shadow-card lg:max-xl:col-span-2">
    <h2 className="m-0 flex items-center gap-1.5 text-base font-semibold" id="likes-top-comments">
      <MessageCircleHeart aria-hidden="true" className="size-4 text-[#ff4d6d]" />Comentários mais curtidos
    </h2>
    {items.length === 0
      ? <p className="m-0 text-sm text-muted-foreground">Quando os colegas curtirem os comentários embaixo dos vídeos, os mais curtidos aparecem aqui.</p>
      : <>
          <ol aria-label="Ranking dos comentários mais curtidos" className={cn('m-0 grid snap-y snap-mandatory list-none gap-2.5 p-0 pr-1.5', scroll)}
            ref={list} style={height ? { maxHeight: height } : undefined} tabIndex={items.length > 1 ? 0 : undefined}>
            {items.map((item, index) => <li className="grid snap-start grid-cols-[auto_minmax(0,1fr)] gap-x-3 gap-y-2 rounded-lg bg-muted/50 p-3" key={`${item.sentAt}-${index}`}>
              <span className={cn('inline-grid h-7 min-w-7 place-items-center self-start rounded-full px-1.5 text-xs font-bold tabular-nums', medals[index] ?? 'bg-card text-muted-foreground ring-1 ring-border ring-inset')}>{index + 1}º</span>
              <div className="grid min-w-0 gap-1">
                <div className="flex items-start justify-between gap-2">
                  <p className="m-0 line-clamp-3 min-w-0 text-sm leading-relaxed whitespace-pre-wrap [overflow-wrap:anywhere]">“{item.body}”</p>
                  <span className="inline-flex shrink-0 items-center gap-1 rounded-full bg-[#ff4d6d]/10 px-2 py-0.5 text-xs font-bold text-[#d6284a] tabular-nums">
                    <Heart aria-hidden="true" className="size-3.5" fill={heartRed} stroke={heartRed} />{whole(item.likes)}<span className="sr-only"> curtidas</span>
                  </span>
                </div>
                <span className="text-xs text-muted-foreground"><strong className="font-semibold text-foreground">{item.author}</strong> · {item.company} · {commentTime(item.sentAt)}{item.answer && ' · resposta'}</span>
              </div>
              {/* the video it is under, as a small card of its own */}
              <div className="col-start-2 flex min-w-0 items-center gap-2.5 rounded-md bg-card p-1.5 pr-3 ring-1 ring-border ring-inset">
                <span className="relative w-14 shrink-0">
                  <Picture className="rounded-[5px]" frame={item.frame} picture={item.picture} />
                  <span aria-hidden="true" className="absolute inset-0 grid place-items-center"><span className="grid size-5 place-items-center rounded-full bg-black/45 text-white"><Play className="ml-px size-2.5" fill="currentColor" /></span></span>
                </span>
                <span className="grid min-w-0">
                  <span className="text-[0.6875rem] font-semibold tracking-[0.04em] text-muted-foreground uppercase">No vídeo</span>
                  <span className="truncate text-[0.8125rem] font-semibold text-foreground" title={item.video}>{item.video}</span>
                </span>
              </div>
            </li>)}
          </ol>
          {items.length > 1 && <p className="m-0 flex items-center justify-center gap-1 text-xs text-muted-foreground">
            <ChevronDown aria-hidden="true" className="size-3.5" />Role para ver o ranking até o {items.length}º
          </p>}
        </>}
  </section>;
}

/** The last feedbacks of the likes, from every video: what people said when they liked. */
function LatestFeedback({ items }: { items: VideoLikeWords[] }) {
  return <section aria-labelledby="likes-feedback" className="grid content-start gap-3 rounded-lg bg-card p-5 shadow-card">
    <h2 className="m-0 flex items-center gap-1.5 text-base font-semibold" id="likes-feedback"><MessageSquareHeart aria-hidden="true" className="size-4 text-[#ff4d6d]" />Últimos feedbacks</h2>
    {items.length === 0
      ? <p className="m-0 text-sm text-muted-foreground">Quando alguém curtir um vídeo e contar o que achou, aparece aqui.</p>
      : <ul className={cn('m-0 grid max-h-80 list-none gap-2.5 p-0 pr-1.5', scroll, cascade)}>
          {items.map((words, index) => <li className="grid gap-1 rounded-lg bg-muted/50 p-3" key={`${words.sentAt}-${index}`}>
            <p className="m-0 line-clamp-3 text-sm leading-relaxed whitespace-pre-wrap [overflow-wrap:anywhere]">“{words.body}”</p>
            <span className="text-xs text-muted-foreground"><strong className="font-semibold text-foreground">{words.author}</strong> · {words.company} · {commentTime(words.sentAt)}</span>
            {words.video && <span className="truncate text-xs text-muted-foreground" title={words.video}><Video aria-hidden="true" className="mr-1 inline size-3 align-[-1px]" />{words.video}</span>}
          </li>)}
        </ul>}
  </section>;
}

/** The videos many watched and few liked: the ones worth a look. */
function Attention({ items }: { items: VideoLikeAttention[] }) {
  return <section aria-labelledby="likes-attention" className="grid gap-3">
    <div className="grid gap-0.5">
      <h2 className="m-0 flex items-center gap-1.5 text-base font-semibold" id="likes-attention"><Lightbulb aria-hidden="true" className="size-4 text-warning" />Pedem atenção</h2>
      <p className="m-0 text-[0.8125rem] text-muted-foreground">Muito assistidos e pouco curtidos: vale rever o vídeo ou o lugar dele no treinamento.</p>
    </div>
    <ul className={cn('m-0 grid list-none grid-cols-[repeat(auto-fill,minmax(min(100%,17rem),1fr))] gap-3 p-0', cascade)}>
      {items.map(item => <li className="flex items-center gap-3 rounded-lg bg-card p-3 shadow-card" key={item.reference}>
        <Picture className="w-24 shrink-0 rounded-md" frame={item.frame} picture={item.picture} />
        <span className="grid min-w-0 gap-1.5">
          <strong className="truncate text-sm font-semibold" title={item.title}>{item.title}</strong>
          <RateBar rate={item.rate} />
          <span className="text-xs text-muted-foreground tabular-nums">{item.rate}% curtiram · {plural(item.viewers, 'pessoa assistiu', 'pessoas assistiram')}</span>
        </span>
      </li>)}
    </ul>
  </section>;
}

/** The picture of a video; without one, a frame of the video itself (asked for only near the screen); else the mark of a video. */
function Picture({ picture, frame, className }: { picture: string | null; frame: string | null; className?: string }) {
  const [broken, setBroken] = useState(false);
  const box = useRef<HTMLSpanElement>(null);
  const [near, setNear] = useState(false);
  useEffect(() => {
    const node = box.current;
    if (picture || !frame || !node) return undefined;
    if (typeof IntersectionObserver === 'undefined') { setNear(true); return undefined; }
    const observer = new IntersectionObserver(entries => { if (entries.some(entry => entry.isIntersecting)) { setNear(true); observer.disconnect(); } }, { rootMargin: '200px' });
    observer.observe(node);
    return () => observer.disconnect();
  }, [picture, frame]);
  return <span className={cn('relative block aspect-video overflow-hidden bg-forest', className)} ref={box}>
    {picture && !broken
      ? <img alt="" className="size-full object-cover" loading="lazy" onError={() => setBroken(true)} src={picture} />
      : frame && !broken
        ? near && <video aria-hidden="true" className="pointer-events-none size-full object-cover" muted onError={() => setBroken(true)} playsInline preload="metadata" src={`${frame}#t=1`} tabIndex={-1} />
        : <span aria-hidden="true" className="grid size-full place-items-center bg-[radial-gradient(circle_at_30%_20%,#1d4a3f,var(--color-forest-deep))] text-white/50"><Play className="size-6" /></span>}
  </span>;
}

/** One of the three most liked: the picture with its medal, the name and how much it was liked. */
function TopCard({ row, position, onOpen }: { row: VideoLikeRow; position: number; onOpen: () => void }) {
  return <button className={cn('m-0 grid w-full cursor-pointer overflow-hidden rounded-xl border-0 bg-card p-0 text-left shadow-card focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-ring', lift)}
    onClick={onOpen} type="button">
    <span className="relative">
      <Picture frame={row.frame} picture={row.picture} />
      <span className={cn('absolute top-3 left-3 inline-grid min-w-9 place-items-center rounded-full px-2.5 py-1 text-sm font-bold tabular-nums shadow-[0_6px_16px_-6px_rgb(0_0_0/50%)]', medals[position - 1])}>{position}º</span>
      <span className="absolute right-3 bottom-3 inline-flex items-center gap-1.5 rounded-full bg-white/95 px-3 py-1 text-sm font-bold text-foreground tabular-nums shadow-[0_6px_16px_-6px_rgb(0_0_0/50%)]">
        <Heart aria-hidden="true" className="size-4" fill={heartRed} stroke={heartRed} />{whole(row.likes)}
      </span>
    </span>
    <span className="grid gap-2.5 p-4">
      <strong className="line-clamp-2 text-[0.9375rem] leading-snug font-semibold text-foreground [overflow-wrap:anywhere]">{row.title}</strong>
      <RateBar rate={row.rate} />
      <span className="text-[0.8125rem] text-muted-foreground">{row.rate}% de quem assistiu curtiu · {plural(row.feedbacks, 'feedback', 'feedbacks')} · {plural(row.comments, 'comentário', 'comentários')}</span>
    </span>
  </button>;
}

/** The part of who watched that liked, as a thin bar that fills when it arrives. */
function RateBar({ rate }: { rate: number }) {
  const reduced = useReducedMotion();
  return <span aria-hidden="true" className="block h-1.5 overflow-hidden rounded-full bg-muted">
    <motion.span animate={{ width: `${Math.max(rate, rate > 0 ? 3 : 0)}%` }} className="block h-full rounded-full bg-[linear-gradient(90deg,#ff8fa3,#ff4d6d)]"
      initial={reduced ? false : { width: 0 }} transition={{ duration: 0.9, delay: 0.2, ease: [0.16, 1, 0.3, 1] }} />
  </span>;
}

/** A video in the list: its place, how much it was liked, and, opened, where, the feedbacks of the likes and what was said under it. */
function Row({ row, position, expanded, companyId, onToggle }: {
  row: VideoLikeRow; position: number; expanded: boolean; companyId: string; onToggle: () => void;
}) {
  const reduced = useReducedMotion();
  const panel = `like-panel-${row.reference}`;
  return <li className={cn('overflow-hidden rounded-lg bg-card shadow-card transition-shadow duration-200', expanded && 'shadow-card-hover')} id={`like-row-${row.reference}`}>
    <button aria-controls={panel} aria-expanded={expanded}
      className="m-0 grid w-full cursor-pointer grid-cols-[auto_auto_minmax(0,1fr)_auto] items-center gap-x-4 gap-y-2 border-0 bg-transparent px-4 py-3 text-left transition-colors hover:bg-muted/60 focus-visible:outline-2 focus-visible:-outline-offset-2 focus-visible:outline-ring max-sm:grid-cols-[auto_minmax(0,1fr)_auto]"
      onClick={onToggle} type="button">
      <span className={cn('inline-grid min-w-8 place-items-center rounded-full px-2 py-0.5 text-sm font-semibold tabular-nums', medals[position - 1] ?? 'text-muted-foreground')}>{position}º</span>
      <Picture className="w-28 rounded-md max-sm:hidden" frame={row.frame} picture={row.picture} />
      <span className="grid min-w-0 gap-1.5">
        <strong className="truncate text-[0.9375rem] font-semibold text-foreground" title={row.title}>{row.title}</strong>
        <span className="flex items-center gap-3">
          <span className="w-full max-w-56"><RateBar rate={row.rate} /></span>
          <span className="shrink-0 text-[0.8125rem] text-muted-foreground tabular-nums">{row.rate}% de {plural(row.viewers, 'que assistiu', 'que assistiram')}</span>
        </span>
      </span>
      <span className="flex items-center gap-4">
        <Figure icon={<Heart aria-hidden="true" className="size-4" fill={heartRed} stroke={heartRed} />} label="curtidas" value={row.likes} />
        <Figure className="max-sm:hidden" icon={<MessageSquareHeart aria-hidden="true" className="size-4 text-[#ff4d6d]" />} label="feedbacks" value={row.feedbacks} />
        <Figure className="max-sm:hidden" icon={<MessageCircle aria-hidden="true" className="size-4 text-primary" />} label="comentários" value={row.comments} />
        <ChevronDown aria-hidden="true" className={cn('size-4 shrink-0 text-muted-foreground transition-transform duration-200', expanded && 'rotate-180')} />
      </span>
    </button>
    <AnimatePresence initial={false}>
      {expanded && <motion.div animate={{ height: 'auto', opacity: 1 }} className="overflow-hidden" exit={{ height: 0, opacity: 0 }} id={panel}
        initial={reduced ? false : { height: 0, opacity: 0 }} transition={{ duration: 0.3, ease: [0.16, 1, 0.3, 1] }}>
        <div className="grid gap-5 border-t border-border bg-muted/40 p-5 lg:grid-cols-[minmax(0,0.8fr)_minmax(0,1fr)_minmax(0,1fr)]">
          <div className="grid content-start gap-2.5">
            <h3 className="m-0 flex items-center gap-1.5 text-sm font-semibold"><Building2 aria-hidden="true" className="size-4 text-primary" />{companyId ? 'Curtidas nesta empresa' : 'Onde mais curtiram'}</h3>
            <ul className="m-0 grid list-none gap-2 p-0">
              {row.companies.map(company => <li className="grid gap-1" key={company.id}>
                <span className="flex items-baseline justify-between gap-3 text-sm">
                  <span className="min-w-0 truncate font-medium">{company.name}</span>
                  <span className="shrink-0 font-semibold tabular-nums">{whole(company.likes)}</span>
                </span>
                <span aria-hidden="true" className="block h-1 overflow-hidden rounded-full bg-card">
                  <span className="block h-full rounded-full bg-primary/70" style={{ width: `${Math.round(company.likes / Math.max(1, row.likes) * 100)}%` }} />
                </span>
              </li>)}
            </ul>
            <p className="m-0 text-xs text-muted-foreground">Última curtida {commentTime(row.lastLikedAt)}.</p>
          </div>
          <Conversation companyId={companyId} reference={row.reference} />
        </div>
      </motion.div>}
    </AnimatePresence>
  </li>;
}

function Figure({ icon, label, value, className }: { icon: ReactNode; label: string; value: number; className?: string }) {
  return <span className={cn('grid justify-items-end gap-0.5', className)}>
    <span className="flex items-center gap-1 text-base font-semibold tabular-nums">{icon}{whole(value)}</span>
    <span className="text-xs text-muted-foreground">{label}</span>
  </span>;
}

/**
 * Everything said about the video, asked for when its row opens: every feedback of its likes, and every comment under
 * it with the whole conversation (the answers under each one).
 */
function Conversation({ reference, companyId }: { reference: string; companyId: string }) {
  const [conversation, setConversation] = useState<VideoLikeConversation | null>(null);
  const [error, setError] = useState('');
  useEffect(() => {
    let current = true;
    getVideoLikeConversation(reference, companyId || undefined).then(
      loaded => { if (current) setConversation(loaded); },
      (failure: unknown) => { if (current) setError(failure instanceof Error ? failure.message : 'Não foi possível carregar.'); });
    return () => { current = false; };
  }, [reference, companyId]);
  const replies = conversation?.comments.reduce((sum, item) => sum + item.replies.length, 0) ?? 0;
  return <>
    <Words count={conversation?.feedback.length} empty="Ninguém deixou feedback ao curtir este vídeo." error={error}
      icon={<MessageSquareHeart aria-hidden="true" className="size-4 text-[#ff4d6d]" />} title="Feedbacks">
      {conversation?.feedback.map((words, index) => <Said key={`${words.sentAt}-${index}`} words={words} />)}
    </Words>
    <Words count={conversation?.comments.length} empty="Ninguém comentou este vídeo ainda." error={error}
      icon={<Quote aria-hidden="true" className="size-4 text-primary" />} note={replies > 0 ? plural(replies, 'resposta', 'respostas') : undefined} title="O que disseram">
      {conversation?.comments.map((thread, index) => <Said key={`${thread.sentAt}-${index}`} words={thread}>
        {thread.replies.length > 0 && <ul className="m-0 mt-1 grid list-none gap-2 border-0 border-l-2 border-solid border-border p-0 pl-3">
          {thread.replies.map((reply, position) => <li className="grid gap-0.5" key={`${reply.sentAt}-${position}`}>
            <p className="m-0 text-sm leading-relaxed whitespace-pre-wrap [overflow-wrap:anywhere]">{reply.body}</p>
            <Byline words={reply} />
          </li>)}
        </ul>}
      </Said>)}
    </Words>
  </>;
}

/** A column of words about the video, the newest first. */
function Words({ title, icon, count, note, empty, error, children }: {
  title: string; icon: ReactNode; count: number | undefined; note?: string; empty: string; error: string; children: ReactNode;
}) {
  return <div className="grid content-start gap-2.5">
    <h3 className="m-0 flex items-center gap-1.5 text-sm font-semibold">{icon}{title}
      {count !== undefined && count > 0 && <span className="font-normal text-muted-foreground">· {whole(count)}{note && ` · ${note}`}</span>}</h3>
    {error
      ? <p className="m-0 text-sm text-destructive" role="alert">{error}</p>
      : count === undefined
        ? <p className="m-0 text-sm text-muted-foreground" role="status">Carregando...</p>
        : count === 0
          ? <p className="m-0 text-sm text-muted-foreground">{empty}</p>
          : <ul className={cn('m-0 grid max-h-[24rem] list-none content-start gap-2.5 p-0 pr-1.5', scroll, cascade)}>{children}</ul>}
  </div>;
}

function Said({ words, children }: { words: VideoLikeWords | VideoLikeThread; children?: ReactNode }) {
  return <li className="grid gap-1 rounded-lg bg-card p-3.5 shadow-card">
    <p className="m-0 text-sm leading-relaxed whitespace-pre-wrap [overflow-wrap:anywhere]">“{words.body}”</p>
    <Byline words={words} />
    {children}
  </li>;
}

function Byline({ words }: { words: { author: string; company: string; sentAt: string; likes?: number } }) {
  return <span className="flex flex-wrap items-center gap-x-1 text-xs text-muted-foreground"><strong className="font-semibold text-foreground">{words.author}</strong> · {words.company} · {commentTime(words.sentAt)}
    {(words.likes ?? 0) > 0 && <span className="ml-1 inline-flex items-center gap-1 rounded-full bg-[#ff4d6d]/10 px-1.5 py-px font-semibold text-[#d6284a] tabular-nums"><Heart aria-hidden="true" className="size-3" fill={heartRed} stroke={heartRed} />{whole(words.likes ?? 0)}<span className="sr-only"> curtidas</span></span>}
  </span>;
}

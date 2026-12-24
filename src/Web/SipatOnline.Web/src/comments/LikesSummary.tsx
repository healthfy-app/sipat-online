import { ChevronDown, Heart, Lightbulb, MessageCircle, MessageCircleHeart, MessageSquareHeart, Percent, Play, TrendingDown, TrendingUp, Users, Video, type LucideIcon } from 'lucide-react';
import { motion, useReducedMotion } from 'motion/react';
import { useEffect, useRef, useState } from 'react';
import { type VideoLikeAttention, type VideoLikeReport, type VideoLikeTopComment, type VideoLikeWords } from '@/api';
import { CountUp } from '@/components/ui/count-up';
import { Sparkle } from '@/components/ui/sparkle';
import { cn } from '@/lib/utils';
import { cascade, easeOut } from '@/ui/motion';
import { heartRed } from './commentStyles';
import { commentTime } from './commentText';
import { From, medals, Picture, RateBar, scroll } from './likesLook';
import { plural, whole, calendarDay } from '@/lib/format';

const weekdayAndDate = new Intl.DateTimeFormat('pt-BR', { weekday: 'short', day: '2-digit', month: '2-digit', timeZone: 'UTC' });
const asDate = (day: string) => new Date(`${day}T00:00:00Z`);

/** The totals, on the dark green of the platform: how many likes (and how it moved), from how many people, on how many videos. */
export function Hero({ report, period }: { report: VideoLikeReport; period: string }) {
  // with nothing in the period before, a percentage would mean nothing: it says so in words
  const change = report.previousLikes === null || report.previousLikes === 0 ? null
    : Math.round((report.likes - report.previousLikes) / report.previousLikes * 100);
  const withFeedback = report.likes > 0 ? Math.round(report.feedbacks / report.likes * 100) : 0;
  return <section aria-label="Números das curtidas"
    className="relative grid items-center gap-6 overflow-hidden rounded-2xl bg-[radial-gradient(120%_120%_at_0%_0%,var(--color-fern-626)_0%,var(--color-forest-deep)_62%)] p-6 text-white shadow-[0_24px_48px_-28px_--alpha(var(--color-forest-deep)/70%)] md:p-8 xl:grid-cols-[auto_minmax(0,1fr)]">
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
          change > 0 ? 'bg-mint/15 text-mint' : change < 0 ? 'bg-coral-225/15 text-coral-158' : 'bg-white/10 text-white/70')}>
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
export function DaysChart({ days, title }: { days: VideoLikeReport['days']; title: string }) {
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
        {total === 0 ? 'Nenhuma curtida nestes dias' : <>Melhor dia: <strong className="font-semibold text-foreground">{weekdayAndDate.format(asDate(best.day))}</strong> · {plural(best.likes, 'curtida', 'curtidas')}</>}
      </p>
    </header>
    <div aria-hidden="true" className="relative">
      <div className="pointer-events-none absolute inset-x-0 top-0 flex items-center gap-2 text-[0.6875rem] text-muted-foreground tabular-nums">
        <span>{whole(top)}</span><span className="h-px flex-1 border-t border-dashed border-border" />
      </div>
      <div className="flex h-40 items-end gap-[2px] border-b border-border pt-5" onMouseLeave={() => setHover(null)}>
        {days.map((day, index) => <div className="group relative flex h-full min-w-0 flex-1 cursor-default items-end" key={day.day} onMouseEnter={() => setHover(index)}>
          <motion.span animate={{ height: day.likes ? `${Math.max(4, day.likes / top * 100)}%` : '2px' }}
            className={cn('block w-full rounded-t-[4px] transition-colors duration-150', day.likes ? (hover === index ? 'bg-coral-401' : 'bg-heart') : 'bg-border')}
            initial={reduced ? false : { height: 0 }} transition={{ duration: 0.6, delay: reduced ? 0 : Math.min(index * 0.008, 0.4), ease: easeOut }} />
        </div>)}
      </div>
      {shown && hover !== null && <div className="pointer-events-none absolute -top-2 z-10 -translate-x-1/2 -translate-y-full rounded-lg bg-forest-deep px-2.5 py-1.5 text-xs whitespace-nowrap text-white shadow-overlay"
        style={{ left: `${(hover + 0.5) / days.length * 100}%` }}>
        <strong className="font-semibold tabular-nums">{plural(shown.likes, 'curtida', 'curtidas')}</strong> · {weekdayAndDate.format(asDate(shown.day))}
      </div>}
      <div className="relative mt-1.5 h-4 text-[0.6875rem] text-muted-foreground tabular-nums">
        {marks.map((index, position) => days[index] && <span className={cn('absolute', position === 0 ? 'left-0' : position === marks.length - 1 ? 'right-0' : '-translate-x-1/2')}
          key={index} style={position > 0 && position < marks.length - 1 ? { left: `${(index + 0.5) / days.length * 100}%` } : undefined}>{calendarDay(days[index].day, true)}</span>)}
      </div>
    </div>
    <table className="sr-only">
      <caption>{title}</caption>
      <thead><tr><th scope="col">Dia</th><th scope="col">Curtidas</th></tr></thead>
      <tbody>{days.filter(day => day.likes > 0).map(day => <tr key={day.day}><td>{weekdayAndDate.format(asDate(day.day))}</td><td>{day.likes}</td></tr>)}</tbody>
    </table>
  </section>;
}

/**
 * The comments under the videos that people liked the most: the first three with a medal, the rest (up to ten) one tap
 * away. Each one carries its video as a small card with its picture, so it is clear what the words are about.
 */
export function TopComments({ items }: { items: VideoLikeTopComment[] }) {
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
      <MessageCircleHeart aria-hidden="true" className="size-4 text-heart" />Comentários mais curtidos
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
                  <p className="m-0 line-clamp-3 min-w-0 text-sm leading-relaxed whitespace-pre-wrap [overflow-wrap:anywhere]" data-no-translate>“{item.body}”</p>
                  <span className="inline-flex shrink-0 items-center gap-1 rounded-full bg-heart/10 px-2 py-0.5 text-xs font-bold text-heart-deep tabular-nums">
                    <Heart aria-hidden="true" className="size-3.5" fill={heartRed} stroke={heartRed} />{whole(item.likes)}<span className="sr-only"> curtidas</span>
                  </span>
                </div>
                <span className="text-xs text-muted-foreground"><strong className="font-semibold text-foreground" data-no-translate="name">{item.author}</strong><From company={item.company} /> · {commentTime(item.sentAt)}{item.answer && ' · resposta'}</span>
              </div>
              {/* the video it is under, as a small card of its own */}
              <div className="col-start-2 flex min-w-0 items-center gap-2.5 rounded-md bg-card p-1.5 pr-3 ring-1 ring-border ring-inset">
                <span className="relative w-14 shrink-0">
                  <Picture className="rounded-[5px]" frame={item.frame} picture={item.picture} />
                  <span aria-hidden="true" className="absolute inset-0 grid place-items-center"><span className="grid size-5 place-items-center rounded-full bg-black/45 text-white"><Play className="ml-px size-2.5" fill="currentColor" /></span></span>
                </span>
                <span className="grid min-w-0">
                  <span className="text-[0.6875rem] font-semibold tracking-[0.04em] text-muted-foreground uppercase">No vídeo</span>
                  <span className="truncate text-[0.8125rem] font-semibold text-foreground" data-no-translate="name" title={item.video}>{item.video}</span>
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
export function LatestFeedback({ items }: { items: VideoLikeWords[] }) {
  return <section aria-labelledby="likes-feedback" className="grid content-start gap-3 rounded-lg bg-card p-5 shadow-card">
    <h2 className="m-0 flex items-center gap-1.5 text-base font-semibold" id="likes-feedback"><MessageSquareHeart aria-hidden="true" className="size-4 text-heart" />Últimos feedbacks</h2>
    {items.length === 0
      ? <p className="m-0 text-sm text-muted-foreground">Quando alguém curtir um vídeo e contar o que achou, aparece aqui.</p>
      : <ul className={cn('m-0 grid max-h-80 list-none gap-2.5 p-0 pr-1.5', scroll, cascade)}>
          {items.map((words, index) => <li className="grid gap-1 rounded-lg bg-muted/50 p-3" key={`${words.sentAt}-${index}`}>
            <p className="m-0 line-clamp-3 text-sm leading-relaxed whitespace-pre-wrap [overflow-wrap:anywhere]" data-no-translate>“{words.body}”</p>
            <span className="text-xs text-muted-foreground"><strong className="font-semibold text-foreground" data-no-translate="name">{words.author}</strong><From company={words.company} /> · {commentTime(words.sentAt)}</span>
            {words.video && <span className="truncate text-xs text-muted-foreground" data-no-translate="name" title={words.video}><Video aria-hidden="true" className="mr-1 inline size-3 align-[-1px]" />{words.video}</span>}
          </li>)}
        </ul>}
  </section>;
}

/** The videos many watched and few liked: the ones worth a look. */
export function Attention({ items }: { items: VideoLikeAttention[] }) {
  return <section aria-labelledby="likes-attention" className="grid gap-3">
    <div className="grid gap-0.5">
      <h2 className="m-0 flex items-center gap-1.5 text-base font-semibold" id="likes-attention"><Lightbulb aria-hidden="true" className="size-4 text-warning" />Pedem atenção</h2>
      <p className="m-0 text-[0.8125rem] text-muted-foreground">Muito assistidos e pouco curtidos: vale rever o vídeo ou o lugar dele no treinamento.</p>
    </div>
    <ul className={cn('m-0 grid list-none grid-cols-1 gap-3 p-0 sm:grid-cols-2 xl:grid-cols-3', cascade)}>
      {items.map(item => <li className="flex items-center gap-3 rounded-lg bg-card p-3 shadow-card" key={item.reference}>
        <Picture className="w-24 shrink-0 rounded-md" frame={item.frame} picture={item.picture} />
        <span className="grid min-w-0 gap-1.5">
          <strong className="truncate text-sm font-semibold" data-no-translate="name" title={item.title}>{item.title}</strong>
          <RateBar rate={item.rate} />
          <span className="text-xs text-muted-foreground tabular-nums">{item.rate}% curtiram · {plural(item.viewers, 'pessoa assistiu', 'pessoas assistiram')}</span>
        </span>
      </li>)}
    </ul>
  </section>;
}

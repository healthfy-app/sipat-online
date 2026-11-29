import { Building2, ChevronDown, Heart, MessageCircle, Play, Quote, Users, Video, type LucideIcon } from 'lucide-react';
import { AnimatePresence, motion, useReducedMotion } from 'motion/react';
import { useCallback, useEffect, useState } from 'react';
import { getVideoLikeReport, type VideoLikeReport, type VideoLikeRow } from '@/api';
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
/** How much of who watched the video liked it. */
const rateOf = (row: VideoLikeRow) => (row.viewers > 0 ? Math.round(row.likes / row.viewers * 100) : 0);
/** Gold, silver and bronze for the first three, as in the ranking. */
const medals = ['bg-signal text-forest', 'bg-[#dfe6e3] text-foreground', 'bg-[#f1d9c2] text-[#6b3c12]'];

/**
 * The operation's view of the likes: which videos people like the most, in every company or in one, how much of who
 * watched them liked them, where, and the last things said under them.
 */
export default function VideoLikesPage() {
  const [companyId, setCompanyId] = useState('');
  const [report, setReport] = useState<VideoLikeReport | null>(null);
  const [companies, setCompanies] = useState<VideoLikeReport['companies']>([]);
  const [error, setError] = useState('');
  const [open, setOpen] = useState<string | null>(null);

  const load = useCallback(() => {
    let current = true;
    setError('');
    getVideoLikeReport(companyId || undefined).then(
      loaded => {
        if (!current) return;
        setReport(loaded);
        // the filter keeps every company that has likes, whichever one is chosen
        if (!companyId) setCompanies(loaded.companies);
      },
      (failure: unknown) => { if (current) setError(failure instanceof Error ? failure.message : 'Não foi possível carregar as curtidas.'); });
    return () => { current = false; };
  }, [companyId]);
  useEffect(() => load(), [load]);

  const choose = (reference: string) => {
    setOpen(reference);
    // the row of the video, opened, comes into sight
    window.requestAnimationFrame(() => document.getElementById(`like-row-${reference}`)?.scrollIntoView({ behavior: 'smooth', block: 'center' }));
  };
  const companyName = companies.find(item => item.id === companyId)?.name;

  return (
    <Page>
      <PageHeader
        actions={companies.length > 0 && <Field className="min-w-56" htmlFor="likes-company" label="Empresa">
          <NativeSelect id="likes-company" onChange={event => { setCompanyId(event.target.value); setOpen(null); }} value={companyId}>
            <option value="">Todas as empresas</option>
            {companies.map(company => <option key={company.id} value={company.id}>{company.name} ({whole(company.likes)})</option>)}
          </NativeSelect>
        </Field>}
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
        <Hero report={report} />
        {report.rows.length === 0
          ? <EmptyState description="Quando os participantes curtirem os vídeos dos treinamentos, eles aparecem aqui, dos mais curtidos aos menos." title="Nenhuma curtida ainda" />
          : <>
              <section aria-labelledby="likes-top" className="grid gap-3">
                <h2 className="m-0 text-base font-semibold" id="likes-top">Os mais curtidos</h2>
                <ol className={cn('m-0 grid list-none grid-cols-[repeat(auto-fill,minmax(min(100%,16rem),1fr))] gap-4 p-0', cascade)}>
                  {report.rows.slice(0, 3).map((row, index) => <li key={row.reference}><TopCard onOpen={() => choose(row.reference)} position={index + 1} row={row} /></li>)}
                </ol>
              </section>
              <section aria-labelledby="likes-all" className="grid gap-3">
                <h2 className="m-0 text-base font-semibold" id="likes-all">Todos os vídeos curtidos <span className="font-normal text-muted-foreground">· {whole(report.rows.length)}</span></h2>
                <ol className={cn('m-0 grid list-none gap-3 p-0', cascade)}>
                  {report.rows.map((row, index) => <Row expanded={open === row.reference} key={row.reference} onToggle={() => setOpen(open === row.reference ? null : row.reference)}
                    position={index + 1} row={row} showCompanies={!companyId} />)}
                </ol>
              </section>
            </>}
      </>}
    </Page>
  );
}

/** The totals, on the dark green of the platform: how many likes, from how many people, on how many videos. */
function Hero({ report }: { report: VideoLikeReport }) {
  return <section aria-label="Números das curtidas"
    className="relative grid items-center gap-6 overflow-hidden rounded-2xl bg-[radial-gradient(120%_120%_at_0%_0%,#1d4a3f_0%,var(--color-forest-deep)_62%)] p-6 text-white shadow-[0_24px_48px_-28px_rgb(11_36_31/70%)] md:grid-cols-[auto_minmax(0,1fr)] md:p-8">
    <div className="flex items-center gap-5">
      <span aria-hidden="true" className="relative grid size-16 shrink-0 place-items-center rounded-full bg-white/8 ring-1 ring-white/12 ring-inset">
        <Heart className="size-8" fill={heartRed} stroke={heartRed} />
        <Sparkle className="absolute -top-1 -right-1 size-3.5 text-signal opacity-0 motion-safe:animate-twinkle" />
        <Sparkle className="absolute -bottom-0.5 -left-1.5 size-2.5 text-white opacity-0 motion-safe:animate-twinkle motion-safe:[animation-delay:900ms]" />
      </span>
      <div className="grid gap-0.5">
        <strong className="text-[clamp(2.25rem,5vw,3rem)] leading-none font-semibold tracking-tight tabular-nums"><CountUp value={report.likes} /></strong>
        <span className="text-[0.9375rem] text-white/70">{report.likes === 1 ? 'curtida' : 'curtidas'} nos vídeos</span>
      </div>
    </div>
    <dl className="m-0 grid grid-cols-3 gap-3 max-sm:grid-cols-1">
      <HeroFigure icon={Video} label="Vídeos curtidos" value={report.videos} />
      <HeroFigure icon={Users} label="Pessoas que curtiram" value={report.people} />
      <HeroFigure icon={MessageCircle} label="Comentários" value={report.comments} />
    </dl>
  </section>;
}

function HeroFigure({ icon: Icon, label, value }: { icon: LucideIcon; label: string; value: number }) {
  return <div className="grid gap-1 rounded-xl bg-white/6 px-4 py-3 ring-1 ring-white/10 ring-inset">
    <dt className="flex items-center gap-1.5 text-xs font-medium text-white/65"><Icon aria-hidden="true" className="size-3.5 text-mint" />{label}</dt>
    <dd className="m-0 text-2xl leading-tight font-semibold tabular-nums"><CountUp delay={0.15} value={value} /></dd>
  </div>;
}

/** The picture of a video, or the mark of a video when it has none. */
function Picture({ row, className }: { row: VideoLikeRow; className?: string }) {
  const [broken, setBroken] = useState(false);
  return <span className={cn('relative block aspect-video overflow-hidden bg-forest', className)}>
    {row.picture && !broken
      ? <img alt="" className="size-full object-cover" loading="lazy" onError={() => setBroken(true)} src={row.picture} />
      : <span aria-hidden="true" className="grid size-full place-items-center bg-[radial-gradient(circle_at_30%_20%,#1d4a3f,var(--color-forest-deep))] text-white/50"><Play className="size-6" /></span>}
  </span>;
}

/** One of the three most liked: the picture with its medal, the name and how much it was liked. */
function TopCard({ row, position, onOpen }: { row: VideoLikeRow; position: number; onOpen: () => void }) {
  const rate = rateOf(row);
  return <button className={cn('m-0 grid w-full cursor-pointer overflow-hidden rounded-xl border-0 bg-card p-0 text-left shadow-card focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-ring', lift)}
    onClick={onOpen} type="button">
    <span className="relative">
      <Picture row={row} />
      <span className={cn('absolute top-3 left-3 inline-grid min-w-9 place-items-center rounded-full px-2.5 py-1 text-sm font-bold tabular-nums shadow-[0_6px_16px_-6px_rgb(0_0_0/50%)]', medals[position - 1])}>{position}º</span>
      <span className="absolute right-3 bottom-3 inline-flex items-center gap-1.5 rounded-full bg-white/95 px-3 py-1 text-sm font-bold text-foreground tabular-nums shadow-[0_6px_16px_-6px_rgb(0_0_0/50%)]">
        <Heart aria-hidden="true" className="size-4" fill={heartRed} stroke={heartRed} />{whole(row.likes)}
      </span>
    </span>
    <span className="grid gap-2.5 p-4">
      <strong className="line-clamp-2 text-[0.9375rem] leading-snug font-semibold text-foreground [overflow-wrap:anywhere]">{row.title}</strong>
      <RateBar rate={rate} />
      <span className="text-[0.8125rem] text-muted-foreground">{rate}% de quem assistiu curtiu · {plural(row.comments, 'comentário', 'comentários')}</span>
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

/** A video in the list: its place, how much it was liked, and, opened, where and what was said. */
function Row({ row, position, expanded, showCompanies, onToggle }: {
  row: VideoLikeRow; position: number; expanded: boolean; showCompanies: boolean; onToggle: () => void;
}) {
  const reduced = useReducedMotion();
  const rate = rateOf(row);
  const panel = `like-panel-${row.reference}`;
  return <li className={cn('overflow-hidden rounded-lg bg-card shadow-card transition-shadow duration-200', expanded && 'shadow-card-hover')} id={`like-row-${row.reference}`}>
    <button aria-controls={panel} aria-expanded={expanded}
      className="m-0 grid w-full cursor-pointer grid-cols-[auto_auto_minmax(0,1fr)_auto] items-center gap-x-4 gap-y-2 border-0 bg-transparent px-4 py-3 text-left transition-colors hover:bg-muted/60 focus-visible:outline-2 focus-visible:-outline-offset-2 focus-visible:outline-ring max-sm:grid-cols-[auto_minmax(0,1fr)_auto]"
      onClick={onToggle} type="button">
      <span className={cn('inline-grid min-w-8 place-items-center rounded-full px-2 py-0.5 text-sm font-semibold tabular-nums', medals[position - 1] ?? 'text-muted-foreground')}>{position}º</span>
      <Picture className="w-28 rounded-md max-sm:hidden" row={row} />
      <span className="grid min-w-0 gap-1.5">
        <strong className="truncate text-[0.9375rem] font-semibold text-foreground" title={row.title}>{row.title}</strong>
        <span className="flex items-center gap-3">
          <span className="w-full max-w-56"><RateBar rate={rate} /></span>
          <span className="shrink-0 text-[0.8125rem] text-muted-foreground tabular-nums">{rate}% de {plural(row.viewers, 'que assistiu', 'que assistiram')}</span>
        </span>
      </span>
      <span className="flex items-center gap-4">
        <span className="grid justify-items-end gap-0.5">
          <span className="flex items-center gap-1 text-base font-semibold tabular-nums"><Heart aria-hidden="true" className="size-4" fill={heartRed} stroke={heartRed} />{whole(row.likes)}</span>
          <span className="text-xs text-muted-foreground">curtidas</span>
        </span>
        <span className="grid justify-items-end gap-0.5 max-sm:hidden">
          <span className="flex items-center gap-1 text-base font-semibold tabular-nums"><MessageCircle aria-hidden="true" className="size-4 text-primary" />{whole(row.comments)}</span>
          <span className="text-xs text-muted-foreground">comentários</span>
        </span>
        <ChevronDown aria-hidden="true" className={cn('size-4 shrink-0 text-muted-foreground transition-transform duration-200', expanded && 'rotate-180')} />
      </span>
    </button>
    <AnimatePresence initial={false}>
      {expanded && <motion.div animate={{ height: 'auto', opacity: 1 }} className="overflow-hidden" exit={{ height: 0, opacity: 0 }} id={panel}
        initial={reduced ? false : { height: 0, opacity: 0 }} transition={{ duration: 0.3, ease: [0.16, 1, 0.3, 1] }}>
        <div className="grid gap-5 border-t border-border bg-muted/40 p-5 md:grid-cols-[minmax(0,1fr)_minmax(0,1.4fr)]">
          <div className="grid content-start gap-2.5">
            <h3 className="m-0 flex items-center gap-1.5 text-sm font-semibold"><Building2 aria-hidden="true" className="size-4 text-primary" />{showCompanies ? 'Onde mais curtiram' : 'Curtidas nesta empresa'}</h3>
            <ul className="m-0 grid list-none gap-2 p-0">
              {row.companies.map(company => <li className="grid gap-1" key={company.id}>
                <span className="flex items-baseline justify-between gap-3 text-sm">
                  <span className="min-w-0 truncate font-medium">{company.name}</span>
                  <span className="shrink-0 font-semibold tabular-nums">{whole(company.likes)}</span>
                </span>
                <span aria-hidden="true" className="block h-1 overflow-hidden rounded-full bg-card">
                  <span className="block h-full rounded-full bg-primary/70" style={{ width: `${Math.round(company.likes / row.likes * 100)}%` }} />
                </span>
              </li>)}
            </ul>
            <p className="m-0 text-xs text-muted-foreground">Última curtida {commentTime(row.lastLikedAt)}.</p>
          </div>
          <div className="grid content-start gap-2.5">
            <h3 className="m-0 flex items-center gap-1.5 text-sm font-semibold"><Quote aria-hidden="true" className="size-4 text-primary" />O que disseram</h3>
            {row.said.length === 0
              ? <p className="m-0 text-sm text-muted-foreground">Ninguém comentou este vídeo ainda.</p>
              : <ul className="m-0 grid list-none gap-2.5 p-0">
                  {row.said.map((words, index) => <li className="grid gap-1 rounded-lg bg-card p-3.5 shadow-card" key={`${words.sentAt}-${index}`}>
                    <p className="m-0 line-clamp-4 text-sm leading-relaxed whitespace-pre-wrap [overflow-wrap:anywhere]">“{words.body}”</p>
                    <span className="text-xs text-muted-foreground"><strong className="font-semibold text-foreground">{words.author}</strong> · {words.company} · {commentTime(words.sentAt)}</span>
                  </li>)}
                </ul>}
          </div>
        </div>
      </motion.div>}
    </AnimatePresence>
  </li>;
}

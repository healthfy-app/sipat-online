import { useCallback, useEffect, useMemo, useState, type ReactNode } from 'react';
import { getVideoLikeReport, type LikesScope, type VideoLikeCompany, type VideoLikeReport } from '@/api';
import { Field } from '@/components/ui/field';
import { NativeSelect } from '@/components/ui/input';
import { EmptyState } from '@/components/ui/page';
import LoadingState from '@/components/LoadingState';
import { ErrorNote } from '@/components/ui/note';
import { cn } from '@/lib/utils';
import { cascade } from '@/ui/motion';
import { useDrill } from '@/drill/useDrill';
import { LikesDrill } from './drill/LikesDrill';
import { likeStep } from './drill/likeSteps';
import { Attention } from './LikesAttention';
import { DaysChart } from './LikesDaysChart';
import { Hero } from './LikesHero';
import { LatestFeedback } from './LikesLatestFeedback';
import { TopComments } from './LikesTopComments';
import { Row, TopCard } from './LikesVideos';
import { ManyCompanies } from './likesLook';
import { whole } from '@/lib/format';
import { getErrorMessage } from '@/lib/errorMessage';

const periods = [{ value: '', label: 'Todo o período' }, { value: '7', label: 'Últimos 7 dias' }, { value: '30', label: 'Últimos 30 dias' }, { value: '90', label: 'Últimos 90 dias' }];
type Order = 'likes' | 'rate' | 'feedbacks';
const orders: { value: Order; label: string }[] = [{ value: 'likes', label: 'Mais curtidos' }, { value: 'rate', label: 'Maior taxa' }, { value: 'feedbacks', label: 'Mais feedbacks' }];


/** The period of the likes; empty is all the time. */
export function LikesPeriod({ value, onChange }: { value: string; onChange: (period: string) => void }) {
  return <Field className="min-w-44" htmlFor="likes-period" label="Período">
    <NativeSelect id="likes-period" onChange={event => onChange(event.target.value)} value={value}>
      {periods.map(item => <option key={item.value} value={item.value}>{item.label}</option>)}
    </NativeSelect>
  </Field>;
}

/**
 * The likes of one company, of every company (for the operation) or, with none named, of the administrator's own: which videos people like the most, over a period;
 * how much of who watched liked them, the feedbacks of the likes (the box after liking) and the comments under the
 * videos, the days with more likes, and the videos many watched and few liked.
 */
export function LikesBoard({ companyId = null, period, byCompany }: { companyId?: LikesScope; period: string; /** Shown under the totals, with the likes of each company. */ byCompany?: (likes: VideoLikeCompany[]) => ReactNode }) {
  const [report, setReport] = useState<VideoLikeReport | null>(null);
  const [error, setError] = useState('');
  const [open, setOpen] = useState<string | null>(null);
  const [order, setOrder] = useState<Order>('likes');
  const drill = useDrill();
  const days = period ? Number(period) : undefined;
  const titles = useMemo(() => new Map([...report?.rows ?? [], ...report?.attention ?? []].map(video => [video.reference, video.title])), [report]);

  const load = useCallback(() => {
    let current = true;
    setError('');
    getVideoLikeReport(companyId, days).then(
      loaded => { if (current) setReport(loaded); },
      (failure: unknown) => { if (current) setError(getErrorMessage(failure, 'Não foi possível carregar as curtidas.')); });
    return () => { current = false; };
  }, [companyId, days]);
  useEffect(() => { setOpen(null); return load(); }, [load]);

  const choose = (reference: string) => {
    setOpen(reference);
    // the row of the video, opened, comes into sight
    window.requestAnimationFrame(() => document.getElementById(`like-row-${reference}`)?.scrollIntoView({ behavior: 'smooth', block: 'center' }));
  };
  const periodName = periods.find(item => item.value === period)?.label ?? '';
  const sorted = report ? [...report.rows].sort((a, b) =>
    order === 'rate' ? b.rate - a.rate || b.likes - a.likes
      : order === 'feedbacks' ? b.feedbacks - a.feedbacks || b.likes - a.likes
        : 0) : [];

  return (
    <ManyCompanies value={companyId === 'all'}>
      <ErrorNote retry={load}>{error}</ErrorNote>
      {!report && !error && <LoadingState>Carregando as curtidas...</LoadingState>}

      {report && <>
        <Hero onOpen={drill.open} period={period} report={report} />
        {byCompany?.(report.companies)}
        {/* three squares side by side: the days, the latest feedbacks and the most liked comments */}
        <div className="grid items-stretch gap-4 lg:grid-cols-2 xl:grid-cols-3">
          <DaysChart days={report.days} onOpen={day => drill.open(likeStep.day(day))} title={period ? `Curtidas por dia · ${periodName.toLowerCase()}` : 'Curtidas por dia · últimos 90 dias'} />
          <LatestFeedback items={report.latestFeedback} />
          <TopComments items={report.topComments} onOpen={id => drill.open(likeStep.comment(id))} />
        </div>
        {report.rows.length === 0
          ? <EmptyState description="Quando os participantes curtirem os vídeos dos treinamentos, eles aparecem aqui, dos mais curtidos aos menos." title={period ? 'Nenhuma curtida neste período' : 'Nenhuma curtida ainda'} />
          : <section aria-labelledby="likes-top" className="grid gap-3">
              <h2 className="m-0 text-base font-semibold" id="likes-top">Os mais curtidos</h2>
              <ol className={cn('m-0 grid list-none grid-cols-1 gap-4 p-0 sm:grid-cols-3', cascade)}>
                {report.rows.slice(0, 3).map((row, index) => <li key={row.reference}><TopCard onOpen={() => choose(row.reference)} position={index + 1} row={row} /></li>)}
              </ol>
            </section>}
        {report.attention.length > 0 && <Attention items={report.attention} onOpen={reference => drill.open(likeStep.watchers(reference))} />}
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
              companyId={companyId} onOpen={drill.open} position={report.rows.indexOf(row) + 1} row={row} />)}
          </ol>
        </section>}
      </>}
      <LikesDrill days={days} drill={drill} period={periodName} scope={companyId} titles={titles} />
    </ManyCompanies>
  );
}

import { Heart, MessageCircle, MessageSquareHeart, Percent, TrendingDown, TrendingUp, Users, Video, type LucideIcon } from 'lucide-react';
import { type VideoLikeReport } from '@/api';
import { CountUp } from '@/components/ui/count-up';
import { Sparkle } from '@/components/ui/sparkle';
import { cn } from '@/lib/utils';
import { heartRed } from '@/comments/commentStyles';
import { DrillBox } from '@/drill/DrillBox';
import { DrillNumber } from '@/drill/DrillNumber';
import type { DrillStep } from '@/drill/drillSteps';
import { plural } from '@/lib/format';
import { likeStep } from './drill/likeSteps';

/** The totals, on the dark green of the platform: how many likes (and how it moved), from how many people, on how many videos. */
export function Hero({ report, period, onOpen }: { report: VideoLikeReport; period: string; onOpen: (step: DrillStep) => void }) {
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
        <strong className="text-[clamp(2.25rem,5vw,3rem)] leading-none font-semibold tracking-tight tabular-nums">
          <DrillNumber className="text-inherit" onOpen={() => onOpen(likeStep.likes)} says="Ver as curtidas" value={report.likes}><CountUp value={report.likes} /></DrillNumber>
        </strong>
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
      <HeroFigure icon={Users} label="Pessoas que curtiram" onOpen={() => onOpen(likeStep.people)} value={report.people} />
      <HeroFigure icon={Percent} label="Taxa de curtida" note="de quem assistiu" suffix="%" value={report.rate} />
      <HeroFigure icon={MessageSquareHeart} label="Feedbacks" note={`${withFeedback}% das curtidas`} onOpen={() => onOpen(likeStep.feedbacks)} value={report.feedbacks} />
      <HeroFigure icon={MessageCircle} label="Comentários e respostas" note={`${plural(report.comments, 'comentário', 'comentários')} · ${plural(report.replies, 'resposta', 'respostas')}`}
        onOpen={() => onOpen(likeStep.comments)} value={report.comments + report.replies} />
      <HeroFigure icon={Heart} label="Curtidas em comentários" onOpen={() => onOpen(likeStep.likedComments)} value={report.commentLikes}
        note={report.comments + report.replies > 0 ? `${(report.commentLikes / (report.comments + report.replies)).toLocaleString('pt-BR', { maximumFractionDigits: 1 })} por comentário ou resposta` : 'nos comentários e respostas'} />
    </dl>
  </section>;
}

function HeroFigure({ icon: Icon, label, value, suffix = '', note, onOpen }: { icon: LucideIcon; label: string; value: number; suffix?: string; note?: string; onOpen?: () => void }) {
  return <div className="relative grid content-start gap-1 rounded-xl bg-white/6 px-4 py-3 ring-1 ring-white/10 ring-inset">
    <dt className="flex items-center gap-1.5 text-xs font-medium text-white/65"><Icon aria-hidden="true" className="size-3.5 text-mint" />{label}</dt>
    <dd className="m-0 text-2xl leading-tight font-semibold tabular-nums"><CountUp delay={0.15} value={value} />{suffix}{onOpen && value > 0 && <DrillBox label={label} onOpen={onOpen} />}</dd>
    {note && <dd className="m-0 text-xs text-white/50">{note}</dd>}
  </div>;
}

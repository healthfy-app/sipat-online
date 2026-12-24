import { ChartColumn, Heart, MessageSquareReply, MessagesSquare, ShieldCheck, TrendingDown } from 'lucide-react';
import { container } from '../components/ui';
import { cn } from '../lib/cn';
import { CountUp, Reveal, useSeen } from '../lib/motion';
import { FromPlan, Heading, Point } from './parts';

const week = [
  { day: 'seg', likes: 62 }, { day: 'ter', likes: 88 }, { day: 'qua', likes: 74 }, { day: 'qui', likes: 100 },
  { day: 'sex', likes: 91 }, { day: 'sáb', likes: 28 }, { day: 'dom', likes: 19 },
];
const loved = [
  { title: 'Pausas que protegem', likes: 412 },
  { title: 'Uso correto de EPI', likes: 389 },
  { title: 'Ansiedade no dia a dia', likes: 344 },
];

/**
 * Likes and comments. The like analysis lives in the operation's menu (Curtidas dos vídeos): the copy says it is the
 * SIPAT Online team that reads it, which is what the platform does today.
 */
export function Listening() {
  return (
    <section className="overflow-clip bg-canvas py-16 lg:py-20">
      {/* one column that never grows past the screen: the lines the panel cuts with "…" would otherwise set its width */}
      <div className={cn(container, 'grid grid-cols-[minmax(0,1fr)] items-center gap-14 lg:grid-cols-[minmax(0,0.85fr)_minmax(0,1.15fr)] lg:gap-16')}>
        <div className="flex flex-col gap-8">
          <Heading eyebrow="Curtidas e comentários" parts={[{ text: 'Saiba o que o seu time achou ' }, { text: 'de cada vídeo.', accent: true }]}
            lead="Embaixo de cada vídeo, a pessoa curte e comenta. A empresa responde ali mesmo, e a equipe SIPAT Online analisa as curtidas para deixar os treinamentos cada vez melhores." />
          <Reveal as="ul" delay={200} className="flex flex-col gap-5">
            <Point icon={Heart} title="Curtida com um toque">Sem parar o vídeo, e com uma caixinha para dizer o que achou.</Point>
            <Point icon={MessageSquareReply} title="Comentários com resposta da empresa">A conversa fica embaixo do vídeo, só para quem é da empresa.</Point>
            <Point icon={ShieldCheck} title="Moderação">A empresa remove, analisa denúncias e silencia quem desrespeita, nos comentários e no chat.</Point>
            <Point icon={ChartColumn} title="Análise de curtidas pela equipe SIPAT Online">Os mais curtidos, a taxa de curtida e os muito vistos e pouco curtidos.</Point>
          </Reveal>
          <Reveal delay={260}><FromPlan having="chat" /></Reveal>
        </div>
        <Reveal delay={120}>
          <Dashboard />
          <Thread />
        </Reveal>
      </div>
    </section>
  );
}

function Dashboard() {
  const [ref, seen] = useSeen<HTMLDivElement>();
  return (
    <div ref={ref} aria-hidden="true" className="rounded-[32px] bg-surface p-6 shadow-[0_30px_80px_-40px_--alpha(var(--color-forest-900)/45%)] ring-1 ring-hairline sm:p-7">
      <div className="flex flex-wrap items-center justify-between gap-3">
        <p className="font-display text-lg font-extrabold">Análise de curtidas</p>
        <span className="rounded-full bg-mint-100 px-3 py-1 text-xs font-bold text-leaf">pela equipe SIPAT Online</span>
      </div>
      <div className="mt-5 grid grid-cols-3 gap-3">
        {[{ label: 'Curtidas', to: 4812, suffix: '' }, { label: 'Comentários', to: 1236, suffix: '' }, { label: 'Taxa de curtida', to: 41, suffix: '%' }].map(kpi => (
          <div key={kpi.label} className="rounded-2xl bg-canvas p-3.5">
            <p className="text-xs font-semibold text-muted">{kpi.label}</p>
            <p className="mt-1 font-display text-[clamp(1.25rem,2.4vw,1.75rem)] font-extrabold leading-none tracking-[-0.02em]"><CountUp to={kpi.to} suffix={kpi.suffix} /></p>
          </div>
        ))}
      </div>
      <div className="mt-5 grid grid-cols-[minmax(0,1fr)] gap-5 sm:grid-cols-[minmax(0,1fr)_minmax(0,1fr)]">
        <div>
          <p className="text-xs font-bold uppercase tracking-[0.06em] text-muted">Curtidas por dia</p>
          <div className="mt-3 flex h-28 items-end gap-2">
            {week.map((day, index) => (
              <div key={day.day} className="flex h-full flex-1 flex-col items-center justify-end gap-1.5">
                <div className={cn('w-full origin-bottom rounded-t-md', day.likes === 100 ? 'bg-brand' : 'bg-mint-300/70', seen ? 'motion-safe:animate-grow-y' : 'motion-safe:scale-y-0')}
                  style={{ height: `${day.likes}%`, animationDelay: `${index * 70}ms` }} />
                <span className="text-[10px] font-semibold text-muted">{day.day}</span>
              </div>
            ))}
          </div>
        </div>
        <div className="flex flex-col gap-2">
          <p className="text-xs font-bold uppercase tracking-[0.06em] text-muted">Mais curtidos</p>
          {loved.map((video, index) => (
            <div key={video.title} className="flex items-center gap-2.5 text-sm">
              <span className="w-4 font-extrabold text-muted tabular-nums">{index + 1}</span>
              <span className="min-w-0 flex-1 truncate font-semibold">{video.title}</span>
              <span className="inline-flex items-center gap-1 font-bold text-brand tabular-nums"><Heart className="size-3.5 fill-current" />{video.likes}</span>
            </div>
          ))}
          <div className="mt-1 flex items-center gap-2.5 rounded-xl bg-signal-soft px-3 py-2 text-[13px] font-semibold text-signal-ink">
            <TrendingDown className="size-4 shrink-0" /><span className="min-w-0 truncate">Muito visto e pouco curtido: Trabalho em altura</span>
          </div>
        </div>
      </div>
    </div>
  );
}

function Thread() {
  return (
    // over the dashboard's corner only: the list of the most liked stays in sight
    <div aria-hidden="true" className="relative z-10 -mt-5 ml-auto w-[min(400px,calc(100%-1rem))] rounded-3xl bg-surface p-5 shadow-[0_30px_60px_-24px_--alpha(var(--color-forest-950)/55%)] ring-1 ring-hairline sm:-mr-6 lg:-mr-10">
      <div className="flex items-center gap-2 text-xs font-bold text-muted"><MessagesSquare className="size-4" />Comentários · Pausas que protegem</div>
      <div className="mt-3 flex gap-3">
        <span className="grid size-9 shrink-0 place-items-center rounded-full bg-mint-100 text-sm font-extrabold text-brand">CM</span>
        <div className="min-w-0 flex-1">
          <p className="text-[13px]"><strong>Carlos M.</strong> <span className="text-muted">· Produção · há 2 h</span></p>
          <p className="mt-0.5 text-sm leading-snug">Dá pra fazer a pausa no posto mesmo. Bom demais!</p>
          <p className="mt-1 inline-flex items-center gap-1 text-xs font-bold text-brand"><Heart className="size-3 fill-current" />12</p>
        </div>
      </div>
      <div className="mt-3 ml-12 rounded-2xl bg-canvas p-3 motion-safe:animate-caption" style={{ animationDelay: '900ms' }}>
        <p className="text-[13px]"><strong>Administração</strong> <span className="rounded-full bg-mint-100 px-2 py-0.5 text-[11px] font-bold text-leaf">empresa</span></p>
        <p className="mt-1 text-sm leading-snug">Valeu, Carlos! Amanhã tem o vídeo de alongamento.</p>
      </div>
    </div>
  );
}

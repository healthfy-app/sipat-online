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
    <section className="overflow-hidden bg-canvas py-24 lg:py-32">
      <div className={cn(container, 'grid grid-cols-[minmax(0,1fr)] items-center gap-14 lg:grid-cols-[minmax(0,0.85fr)_minmax(0,1.15fr)] lg:gap-16')}>
        <div className="flex flex-col gap-8">
          <Heading eyebrow="Curtidas e comentários" parts={[{ text: 'Saiba o que o seu time achou de cada vídeo.' }]}
            lead="Embaixo de cada vídeo, a pessoa curte e comenta. A empresa responde ali mesmo, e a equipe SIPAT Online analisa as curtidas para deixar os treinamentos cada vez melhores." />
          <ul className="flex flex-col gap-5">
            <Point icon={Heart} title="Curtida com um toque">Sem parar o vídeo, e com uma caixinha para dizer o que achou.</Point>
            <Point icon={MessageSquareReply} title="Comentários com resposta da empresa">A conversa fica embaixo do vídeo, só para quem é da empresa.</Point>
            <Point icon={ShieldCheck} title="Moderação">A empresa remove, analisa denúncias e silencia quem desrespeita, nos comentários e no chat.</Point>
            <Point icon={ChartColumn} title="Análise de curtidas pela equipe SIPAT Online">Os mais curtidos, a taxa de curtida e os muito vistos e pouco curtidos.</Point>
          </ul>
          <FromPlan plan="Diamante" />
        </div>
        <Reveal delay={120} className="flex flex-col gap-4">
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
    <div ref={ref} aria-hidden="true" className="rounded-2xl bg-surface p-6 ring-1 ring-hairline sm:p-7">
      <div className="flex flex-wrap items-center justify-between gap-3">
        <p className="font-display text-lg font-bold">Análise de curtidas</p>
        <span className="text-xs font-semibold text-muted">pela equipe SIPAT Online</span>
      </div>
      <div className="mt-5 grid grid-cols-3 divide-x divide-hairline border-y border-hairline">
        {[{ label: 'Curtidas', to: 4812, suffix: '' }, { label: 'Comentários', to: 1236, suffix: '' }, { label: 'Taxa de curtida', to: 41, suffix: '%' }].map(kpi => (
          <div key={kpi.label} className="px-3.5 py-3.5 first:pl-0">
            <p className="text-xs font-semibold text-muted">{kpi.label}</p>
            <p className="mt-1.5 font-display text-[clamp(1.25rem,2.4vw,1.625rem)] font-bold leading-none tracking-[-0.02em] tabular-nums"><CountUp to={kpi.to} suffix={kpi.suffix} /></p>
          </div>
        ))}
      </div>
      <div className="mt-5 grid gap-5 sm:grid-cols-[minmax(0,1fr)_minmax(0,1fr)]">
        <div>
          <p className="text-xs font-semibold text-muted">Curtidas por dia</p>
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
          <p className="text-xs font-semibold text-muted">Mais curtidos</p>
          {loved.map((video, index) => (
            <div key={video.title} className="flex items-center gap-2.5 text-sm">
              <span className="w-4 font-bold text-muted tabular-nums">{index + 1}</span>
              <span className="min-w-0 flex-1 truncate font-semibold">{video.title}</span>
              <span className="inline-flex items-center gap-1 font-bold text-brand tabular-nums"><Heart className="size-3.5 fill-current" />{video.likes}</span>
            </div>
          ))}
          <div className="mt-1 flex items-center gap-2.5 rounded-lg bg-signal-soft px-3 py-2 text-[13px] font-semibold text-signal-ink">
            <TrendingDown className="size-4 shrink-0" /><span className="min-w-0 truncate">Muito visto e pouco curtido: Trabalho em altura</span>
          </div>
        </div>
      </div>
    </div>
  );
}

function Thread() {
  return (
    <div aria-hidden="true" className="rounded-2xl bg-surface p-5 ring-1 ring-hairline sm:p-6">
      <div className="flex items-center gap-2 text-xs font-bold text-muted"><MessagesSquare className="size-4" />Comentários · Pausas que protegem</div>
      <div className="mt-3 flex gap-3">
        <span className="grid size-9 shrink-0 place-items-center rounded-full bg-mint-100 text-sm font-bold text-brand">CM</span>
        <div className="min-w-0 flex-1">
          <p className="text-[13px]"><strong>Carlos M.</strong> <span className="text-muted">· Produção · há 2 h</span></p>
          <p className="mt-0.5 text-sm leading-snug">Dá pra fazer a pausa no posto mesmo. Bom demais!</p>
          <p className="mt-1 inline-flex items-center gap-1 text-xs font-bold text-brand"><Heart className="size-3 fill-current" />12</p>
        </div>
      </div>
      <div className="mt-3 ml-12 rounded-lg bg-canvas p-3">
        <p className="text-[13px]"><strong>Administração</strong> <span className="text-muted">· resposta da empresa</span></p>
        <p className="mt-1 text-sm leading-snug">Valeu, Carlos! Amanhã tem o vídeo de alongamento.</p>
      </div>
    </div>
  );
}

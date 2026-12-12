import { CheckCircle2, FileVideo, Link2, Pause, Play } from 'lucide-react';
import { useState } from 'react';
import { container } from '../components/ui';
import { cn } from '../lib/cn';
import { CountUp, Reveal } from '../lib/motion';
import { FromPlan, Heading } from './parts';
import { subjects } from './Subjects';

const shelf = [
  { title: 'Uso correto de EPI', subject: 'Segurança no trabalho', cover: '/covers/safety.jpg', minutes: 6 },
  { title: 'Postura no trabalho', subject: 'Ergonomia', cover: '/covers/ergonomics.jpg', minutes: 6 },
  { title: 'Ansiedade no dia a dia', subject: 'Saúde mental', cover: '/covers/wellbeing.jpg', minutes: 7 },
  { title: 'Comer bem no turno', subject: 'Alimentação', cover: '/covers/nutrition.jpg', minutes: 5 },
  { title: 'Liderança que previne', subject: 'Liderança', cover: '/covers/leadership.jpg', minutes: 8 },
  { title: 'Organização do posto', subject: 'Ambiente de trabalho', cover: '/covers/workplace.jpg', minutes: 4 },
];

function VideoCard({ video }: { video: (typeof shelf)[number] }) {
  return (
    <div className="mb-3 shrink-0 overflow-hidden rounded-2xl bg-forest-800 ring-1 ring-white/10">
      <img src={video.cover} alt="" className="block h-24 w-full object-cover" />
      <div className="p-3">
        <p className="text-[13px] font-bold leading-tight text-white">{video.title}</p>
        <p className="mt-1 text-[11px] text-[#9fbcae]">{video.subject} · {video.minutes} min</p>
      </div>
    </div>
  );
}

/**
 * A column of videos that rises without end: the list twice, moved by half its height. It keeps the height of its
 * cards (self-start): stretched to the frame, the cards would be squeezed and the loop would jump.
 */
function Column({ videos, slow = false, paused, className }: { videos: typeof shelf; slow?: boolean; paused: boolean; className?: string }) {
  return (
    <div className={cn('flex w-[136px] shrink-0 flex-col self-start group-hover:[animation-play-state:paused] @sm:w-[150px]', slow ? 'motion-safe:animate-marquee-up-slow' : 'motion-safe:animate-marquee-up', className)}
      style={paused ? { animationPlayState: 'paused' } : undefined}>
      {[...videos, ...videos].map((video, index) => <VideoCard key={index} video={video} />)}
    </div>
  );
}

/**
 * The library of SIPAT Online and the company's own videos and games, side by side. It says "biblioteca", not "conteúdo
 * pronto": Rafael Palma saw that "pronto" reads as if SIPAT Online made content to order (10/12/2026). Who speaks in
 * those videos comes right below it (Speakers), which is why this part ends with less room than the others.
 */
export function Content() {
  const [paused, setPaused] = useState(false);
  return (
    <section className="bg-surface pt-24 pb-14 lg:pt-32 lg:pb-16">
      <div className={container}>
        <Heading eyebrow="Conteúdos" parts={[{ text: 'Biblioteca de conteúdos. ' }, { text: 'E os vídeos da sua empresa.', accent: true }]}
          lead="Utilize a nossa biblioteca de conteúdos, organizada por assunto, e adicione os seus próprios vídeos: treinamentos internos, mensagem da diretoria e o que mais a empresa quiser mostrar." />
        <div className="mt-12 grid gap-5 lg:mt-14 lg:grid-cols-[minmax(0,1.15fr)_minmax(0,1fr)]">
          {/* the card measures itself: beside the text there are two columns of videos, one, or (narrow) they go below it */}
          <Reveal className="group @container overflow-hidden rounded-[32px] bg-forest-900 text-white">
            <div className="grid h-full @md:grid-cols-[minmax(0,1fr)_auto]">
              <div className="flex flex-col gap-5 p-8 sm:p-10">
                <p className="text-sm font-extrabold uppercase tracking-[0.08em] text-mint-300">Biblioteca de conteúdos</p>
                <p className="font-display text-[clamp(4.25rem,8vw,6rem)] font-extrabold leading-[0.9] tracking-[-0.05em] text-signal"><CountUp to={200} suffix="+" /></p>
                <p className="max-w-sm text-lg leading-relaxed text-[#d6e6de]">vídeos prontos para serem usados, de SIPAT, saúde e segurança, curtos e feitos para o celular.</p>
                <ul aria-label="Alguns assuntos" className="flex flex-wrap gap-2">
                  {subjects.slice(0, 7).map(name => <li key={name} className="rounded-full bg-white/8 px-3 py-1.5 text-[13px] font-semibold text-[#d6e6de] ring-1 ring-white/10">{name}</li>)}
                </ul>
                <button type="button" onClick={() => setPaused(value => !value)} aria-label={paused ? 'Continuar os vídeos que passam' : 'Pausar os vídeos que passam'}
                  className="mt-auto grid size-10 place-items-center self-start rounded-xl bg-white/10 text-white transition-[scale,background-color] duration-150 hover:bg-white/15 active:scale-[0.95] focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-signal motion-reduce:hidden">
                  {paused ? <Play aria-hidden="true" className="size-4" /> : <Pause aria-hidden="true" className="size-4" />}
                </button>
              </div>
              <div aria-hidden="true" className="relative h-[340px] @md:h-auto @md:w-[190px] @2xl:w-[352px]">
                <div className="absolute inset-0 flex justify-center gap-3 px-4 [mask-image:linear-gradient(transparent,black_14%,black_86%,transparent)] @md:justify-end @md:pr-6">
                  <Column videos={shelf} paused={paused} />
                  <Column videos={[...shelf.slice(3), ...shelf.slice(0, 3)]} slow paused={paused} className="@md:hidden @2xl:flex" />
                </div>
              </div>
            </div>
          </Reveal>
          <Reveal delay={120} className="flex flex-col gap-6 rounded-[32px] bg-mint-50 p-8 ring-1 ring-mint-100 sm:p-10">
            <p className="text-sm font-extrabold uppercase tracking-[0.08em] text-brand">Conteúdo próprio</p>
            <h3 className="font-display text-[clamp(1.75rem,3vw,2.25rem)] font-extrabold leading-[1.08] tracking-[-0.02em] text-balance">Os vídeos da sua empresa, ao lado dos nossos.</h3>
            <p className="text-base leading-relaxed text-muted">Envie seus próprios materiais ou integre com o YouTube e o Vimeo. Os conteúdos entram na programação de forma integrada, como os demais, com jogo, certificado e relatório.</p>
            <div aria-hidden="true" className="flex flex-col gap-3">
              <div className="flex items-center gap-3 rounded-2xl bg-surface p-3.5 ring-1 ring-hairline">
                <span className="grid size-10 shrink-0 place-items-center rounded-xl bg-mint-100 text-brand"><FileVideo className="size-5" /></span>
                <div className="min-w-0 flex-1">
                  <div className="flex items-baseline justify-between gap-2">
                    <p className="truncate text-sm font-bold">Integração 2026.mp4</p>
                    <p className="shrink-0 text-xs font-semibold text-muted">248 MB</p>
                  </div>
                  <div className="mt-2 h-1.5 overflow-hidden rounded-full bg-canvas">
                    <div className="h-full origin-left rounded-full bg-brand motion-safe:animate-upload" />
                  </div>
                </div>
              </div>
              <div className="flex flex-wrap gap-2">
                <span className="inline-flex items-center gap-2 rounded-full bg-surface px-3.5 py-2 text-[13px] font-bold ring-1 ring-hairline"><Link2 className="size-4 text-brand" />Link do YouTube</span>
                <span className="inline-flex items-center gap-2 rounded-full bg-surface px-3.5 py-2 text-[13px] font-bold ring-1 ring-hairline"><Link2 className="size-4 text-brand" />Link do Vimeo</span>
              </div>
              <div className="rounded-2xl bg-surface p-4 ring-1 ring-hairline">
                <p className="text-xs font-bold uppercase tracking-[0.06em] text-muted">Quiz da empresa</p>
                <p className="mt-1.5 text-[15px] font-bold">Onde fica o ponto de encontro da unidade?</p>
                <div className="mt-3 flex flex-col gap-2 text-sm font-semibold">
                  <span className="flex items-center justify-between rounded-xl bg-mint-100 px-3 py-2 text-leaf ring-1 ring-brand/30">No estacionamento B <CheckCircle2 className="size-4" /></span>
                  <span className="rounded-xl bg-canvas px-3 py-2 text-ink-soft">Na portaria principal</span>
                </div>
              </div>
            </div>
            <div className="mt-auto"><FromPlan plan="Diamante" /></div>
          </Reveal>
        </div>
      </div>
    </section>
  );
}

import { ArrowLeft, Bug, Rocket, Sparkles, Wrench, type LucideIcon } from 'lucide-react';
import { useMemo, useState } from 'react';
import { Link } from 'react-router-dom';
import { CountUp } from '@/components/ui/count-up';
import { Sparkle } from '@/components/ui/sparkle';
import { cn } from '@/lib/utils';
import { cascade, pageArrival } from '@/ui/motion';
import { releases, type ChangeKind, type Release } from './releases';

const kinds: Record<ChangeKind, { label: string; icon: LucideIcon; tone: string }> = {
  novo: { label: 'Novo', icon: Sparkles, tone: 'bg-mint text-forest-deep' },
  melhoria: { label: 'Melhoria', icon: Wrench, tone: 'bg-[#e6eefc] text-[#1d4a9c]' },
  correcao: { label: 'Correção', icon: Bug, tone: 'bg-[#fff1cc] text-[#7a5600]' },
};

type Filter = 'tudo' | ChangeKind;
const filters: { value: Filter; label: string }[] = [
  { value: 'tudo', label: 'Tudo' }, { value: 'novo', label: 'Novidades' }, { value: 'melhoria', label: 'Melhorias' }, { value: 'correcao', label: 'Correções' },
];

/** Which of the three numbers a release raised: the first is a generation, the middle a novelty, the last a fix. */
function step(version: string): 0 | 1 | 2 {
  const [, minor, patch] = version.split('.').map(Number);
  return patch > 0 ? 2 : minor > 0 ? 1 : 0;
}
const stepName = ['Geração', 'Novidade', 'Correção'] as const;

/**
 * The history of every version, for who is signed in: what each one brought, the newest first, and how to read the
 * version number. The version running is the one the build was given; without it, the newest of the list.
 */
export default function PatchNotesPage({ current, back }: { current: string; back: { to: string; label: string } }) {
  const [filter, setFilter] = useState<Filter>('tudo');
  const running = current || releases[0].version;
  // an environment may add a word to the version (1.5.0-dev): the three numbers are read without it
  const plain = /\d+\.\d+\.\d+/.exec(running)?.[0] ?? releases[0].version;
  const digits = plain.split('.').map(Number);
  const shown = useMemo(() => (filter === 'tudo' ? releases
    : releases.flatMap((release) => {
      const changes = release.changes.filter((change) => change.kind === filter);
      return changes.length ? [{ ...release, changes }] : [];
    })), [filter]);
  const total = useMemo(() => releases.reduce((sum, release) => sum + release.changes.length, 0), []);

  return (
    <div className="relative isolate min-h-dvh overflow-hidden bg-forest-deep font-rank text-base leading-normal text-white" id="app-content" tabIndex={-1}>
      <div aria-hidden="true" className="pointer-events-none absolute inset-0 -z-10 bg-[radial-gradient(120%_60%_at_50%_0%,#1f5446_0%,#12332c_46%,#0b241f_100%)]" />
      <div className={cn('mx-auto grid w-full max-w-3xl gap-8 px-4 pt-5 pb-20 sm:px-6 lg:pt-8', pageArrival)}>
        <header className="flex items-center justify-between gap-4">
          <Link className="group -ml-2 inline-flex min-h-11 items-center gap-2 rounded-full px-3 font-display text-[0.9375rem] font-medium text-white/80 no-underline transition-colors hover:bg-white/10 hover:text-white focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-signal" to={back.to}>
            <ArrowLeft aria-hidden="true" className="size-4 transition-transform duration-200 group-hover:-translate-x-0.5" />{back.label}
          </Link>
          <img alt="SIPAT Online" className="size-11 shrink-0 rounded-xl bg-white object-contain p-0.5" height={44} src="/sipat-online-logo.png" width={44} />
        </header>

        <section className="relative grid justify-items-start gap-3">
          <Sparkle className="absolute top-1 right-6 size-4 text-signal opacity-0 motion-safe:animate-twinkle" />
          <Sparkle className="absolute top-14 right-0 size-2.5 text-mint opacity-0 motion-safe:animate-twinkle [animation-delay:900ms]" />
          <p className="m-0 inline-flex items-center gap-1.5 rounded-full bg-mint px-3 py-1 text-xs font-bold tracking-[0.06em] text-forest-deep uppercase">
            <Rocket aria-hidden="true" className="size-3.5" />Versão {running}
          </p>
          <h1 className="m-0 font-display text-[clamp(2rem,7vw,2.875rem)] leading-[1.04] font-bold tracking-[-0.02em] text-balance">O que mudou no SIPAT Online</h1>
          <p className="m-0 max-w-prose text-[1.0625rem] leading-snug text-white/75 max-sm:text-base">
            Todas as versões desde que a plataforma foi ao ar: {releases.length} versões e {total} mudanças, da mais nova para a mais antiga.
          </p>
        </section>

        <section aria-labelledby="version-how" className="grid gap-4 rounded-3xl bg-white/8 p-5 ring-1 ring-white/12 ring-inset sm:p-6">
          <div className="grid gap-1">
            <h2 className="m-0 font-display text-xl font-bold" id="version-how">Como ler o número da versão</h2>
            <p className="m-0 text-[0.9375rem] text-white/70">São três números. Cada um sobe por um motivo, e a versão nunca volta atrás.</p>
          </div>
          <ol className={cn('m-0 grid list-none grid-cols-3 gap-3 p-0 max-sm:grid-cols-1', cascade)}>
            {[
              { name: 'Geração', text: 'Sobe numa mudança grande, que muda o jeito de usar a plataforma.' },
              { name: 'Novidade', text: 'Sobe quando chega uma funcionalidade nova.' },
              { name: 'Correção', text: 'Sobe sozinho a cada publicação de ajustes e correções.' },
            ].map((part, index) => (
              <li className="grid content-start gap-1.5 rounded-2xl bg-white p-4 text-forest shadow-[0_18px_36px_-24px_rgb(0_0_0/70%)]" key={part.name}>
                <span className="flex items-baseline gap-2">
                  <CountUp className="font-display text-4xl leading-none font-bold tabular-nums text-forest-deep" delay={0.15 + index * 0.12} value={digits[index] ?? 0} />
                  <span className="text-xs font-bold tracking-[0.06em] text-forest/60 uppercase">{index + 1}º número</span>
                </span>
                <strong className="font-display text-base font-bold">{part.name}</strong>
                <span className="text-sm leading-snug text-forest/75">{part.text}</span>
              </li>
            ))}
          </ol>
          <p className="m-0 text-sm text-white/65">
            Exemplo: de 1.4.2 para 1.5.0 chegou uma novidade (o número do meio subiu e o último voltou a zero). De 1.5.0 para 1.5.1 foi só uma correção.
          </p>
        </section>

        <section aria-labelledby="version-history" className="grid gap-4">
          <div className="flex flex-wrap items-center justify-between gap-3">
            <h2 className="m-0 font-display text-xl font-bold" id="version-history">Histórico</h2>
            <div aria-label="Mostrar" className="flex flex-wrap gap-1.5" role="group">
              {filters.map((item) => (
                <button
                  aria-pressed={filter === item.value}
                  className={cn(
                    'm-0 min-h-9 cursor-pointer rounded-full border-0 px-3.5 font-display text-sm font-semibold transition-[background-color,color,scale] duration-200 active:scale-95',
                    'focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-signal',
                    filter === item.value ? 'bg-signal text-forest-deep' : 'bg-white/10 text-white/80 hover:bg-white/16 hover:text-white',
                  )}
                  key={item.value}
                  onClick={() => setFilter(item.value)}
                  type="button"
                >
                  {item.label}
                </button>
              ))}
            </div>
          </div>

          <ol className={cn('relative m-0 grid list-none gap-4 p-0 before:absolute before:top-3 before:bottom-3 before:left-[0.6875rem] before:w-px before:bg-white/15 max-sm:before:hidden', cascade)} key={filter}>
            {shown.map((release) => <ReleaseCard isRunning={release.version === plain} key={release.version} release={release} />)}
          </ol>
          {shown.length === 0 && <p className="m-0 rounded-2xl bg-white/8 p-5 text-center text-white/75">Nada desse tipo ainda.</p>}
        </section>
      </div>
    </div>
  );
}

function ReleaseCard({ release, isRunning }: { release: Release; isRunning: boolean }) {
  const level = step(release.version);
  return (
    // far from the screen, a release is not laid out or painted until it comes near
    <li className="relative pl-9 [contain-intrinsic-size:auto_12rem] [content-visibility:auto] max-sm:pl-0">
      <span aria-hidden="true" className={cn('absolute top-5 left-0 grid size-[1.4375rem] place-items-center rounded-full ring-4 ring-forest-deep max-sm:hidden',
        level === 2 ? 'bg-white/25' : 'bg-signal')}>
        <span className={cn('size-2 rounded-full', level === 2 ? 'bg-white' : 'bg-forest-deep')} />
      </span>
      <article className="grid gap-3 rounded-3xl bg-white p-5 text-forest shadow-[0_24px_48px_-30px_rgb(0_0_0/80%)] sm:p-6">
        <header className="flex flex-wrap items-center gap-x-3 gap-y-1.5">
          <span className="font-display text-2xl leading-none font-bold tabular-nums text-forest-deep">{release.version}</span>
          <span className={cn('rounded-full px-2.5 py-0.5 text-[0.6875rem] font-bold tracking-[0.05em] uppercase', level === 2 ? 'bg-forest/8 text-forest/70' : 'bg-signal text-forest-deep')}>{stepName[level]}</span>
          {isRunning && <span className="rounded-full bg-mint px-2.5 py-0.5 text-[0.6875rem] font-bold tracking-[0.05em] text-forest-deep uppercase">No ar agora</span>}
          <time className="ml-auto text-sm tabular-nums text-forest/60">{release.date}</time>
          <h3 className="m-0 basis-full font-display text-lg leading-snug font-bold text-balance">{release.title}</h3>
        </header>
        <ul className="m-0 grid list-none gap-2.5 p-0">
          {release.changes.map((change) => {
            const kind = kinds[change.kind];
            const Icon = kind.icon;
            return (
              <li className="grid grid-cols-[auto_minmax(0,1fr)] items-start gap-3 text-[0.9375rem] leading-snug" key={change.text}>
                <span className={cn('mt-px inline-flex min-w-[5.75rem] items-center gap-1 rounded-full px-2 py-0.5 text-xs font-bold', kind.tone)}>
                  <Icon aria-hidden="true" className="size-3.5 shrink-0" />{kind.label}
                </span>
                <span>{change.text}</span>
              </li>
            );
          })}
        </ul>
      </article>
    </li>
  );
}

import { ArrowLeft, Bug, Rocket, Sparkles, Wrench, type LucideIcon } from 'lucide-react';
import { useMemo, useState } from 'react';
import { Link } from 'react-router-dom';
import { CountUp } from '@/components/ui/count-up';
import { cn } from '@/lib/utils';
import { cascade, pageArrival } from '@/ui/motion';
import { releases, type ChangeKind, type Release } from './releases';

/** How each kind of change is told apart: its picture and a soft tint, in the colours the work screens already use. */
const kinds: Record<ChangeKind, { label: string; icon: LucideIcon; tone: string }> = {
  novo: { label: 'Novo', icon: Sparkles, tone: 'bg-success-soft text-success' },
  melhoria: { label: 'Melhoria', icon: Wrench, tone: 'bg-[#e6eefc] text-[#1d4a9c]' },
  correcao: { label: 'Correção', icon: Bug, tone: 'bg-warning-soft text-warning' },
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
const tag = 'rounded-full px-2.5 py-0.5 text-[0.6875rem] font-bold tracking-[0.05em] uppercase';

/**
 * The history of every version, for who is signed in: what each one brought, the newest first, and how to read the
 * version number. It wears the work screens' own look (light page, white cards, their type), so it reads as a record
 * and not as a celebration. The version running is the one the build was given; without it, the newest of the list.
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
    <div className="min-h-dvh bg-background font-sans text-[0.9375rem] leading-normal text-foreground" id="app-content" tabIndex={-1}>
      <div className={cn('mx-auto grid w-full max-w-3xl gap-7 px-4 pt-5 pb-20 sm:px-6 lg:pt-8', pageArrival)}>
        <header className="flex items-center justify-between gap-4">
          <Link className="group -ml-3 inline-flex min-h-10 items-center gap-2 rounded-full px-3 text-sm font-semibold text-muted-foreground no-underline transition-colors hover:bg-card hover:text-foreground focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-ring" to={back.to}>
            <ArrowLeft aria-hidden="true" className="size-4 transition-transform duration-200 group-hover:-translate-x-0.5" />{back.label}
          </Link>
          <img alt="SIPAT Online" className="size-10 shrink-0" height={40} src="/favicon.svg" width={40} />
        </header>

        <section className="grid justify-items-start gap-2.5">
          <p className={cn('m-0 inline-flex items-center gap-1.5 bg-accent text-accent-foreground', tag)}><Rocket aria-hidden="true" className="size-3.5" />Versão {running}</p>
          <h1 className="m-0 text-[clamp(1.75rem,5vw,2.25rem)] leading-[1.1] font-extrabold tracking-[-0.03em] text-balance">O que mudou no SIPAT Online</h1>
          <p className="m-0 max-w-prose text-base text-muted-foreground">
            Todas as versões desde que a plataforma foi ao ar: {releases.length} versões e {total} mudanças, da mais nova para a mais antiga.
          </p>
        </section>

        <section aria-labelledby="version-how" className="grid gap-4 rounded-2xl border border-border bg-card p-5 sm:p-6">
          <div className="grid gap-1">
            <h2 className="m-0 text-lg font-bold tracking-[-0.02em]" id="version-how">Como ler o número da versão</h2>
            <p className="m-0 text-sm text-muted-foreground">São três números. Cada um sobe por um motivo, e a versão nunca volta atrás.</p>
          </div>
          <ol className={cn('m-0 grid list-none grid-cols-3 gap-3 p-0 max-sm:grid-cols-1', cascade)}>
            {[
              { name: 'Geração', text: 'Sobe numa mudança grande, que muda o jeito de usar a plataforma.' },
              { name: 'Novidade', text: 'Sobe quando chega uma funcionalidade nova.' },
              { name: 'Correção', text: 'Sobe sozinho a cada publicação de ajustes e correções.' },
            ].map((part, index) => (
              // the one touch of the product's green on the page: the three numbers
              <li className="grid content-start gap-1.5 rounded-xl bg-forest p-4 text-white" key={part.name}>
                <span className="flex items-baseline gap-2">
                  <CountUp className="text-3xl leading-none font-bold tabular-nums" delay={0.15 + index * 0.12} value={digits[index] ?? 0} />
                  <span className="text-[0.6875rem] font-bold tracking-[0.06em] text-white/60 uppercase">{index + 1}º número</span>
                </span>
                <strong className="text-[0.9375rem] font-semibold">{part.name}</strong>
                <span className="text-sm leading-snug text-white/75">{part.text}</span>
              </li>
            ))}
          </ol>
          <p className="m-0 text-sm text-muted-foreground">
            Exemplo: de 1.4.2 para 1.5.0 chegou uma novidade (o número do meio subiu e o último voltou a zero). De 1.5.0 para 1.5.1 foi só uma correção.
          </p>
        </section>

        <section aria-labelledby="version-history" className="grid gap-4">
          <div className="flex flex-wrap items-center justify-between gap-3">
            <h2 className="m-0 text-lg font-bold tracking-[-0.02em]" id="version-history">Histórico</h2>
            <div aria-label="Mostrar" className="flex flex-wrap gap-1.5" role="group">
              {filters.map((item) => (
                <button
                  aria-pressed={filter === item.value}
                  className={cn(
                    'm-0 min-h-9 cursor-pointer rounded-full border px-3.5 text-sm font-semibold transition-[background-color,border-color,color,scale] duration-200 active:scale-95',
                    'focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-ring',
                    filter === item.value ? 'border-primary bg-primary text-primary-foreground' : 'border-border bg-card text-foreground hover:border-primary',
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

          <ol className={cn('relative m-0 grid list-none gap-3 p-0 before:absolute before:top-3 before:bottom-3 before:left-[0.625rem] before:w-px before:bg-border max-sm:before:hidden', cascade)} key={filter}>
            {shown.map((release) => <ReleaseCard isRunning={release.version === plain} key={release.version} release={release} />)}
          </ol>
          {shown.length === 0 && <p className="m-0 rounded-2xl border border-dashed border-border p-5 text-center text-muted-foreground">Nada desse tipo ainda.</p>}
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
      <span aria-hidden="true" className={cn('absolute top-6 left-0 grid size-[1.3125rem] place-items-center rounded-full ring-4 ring-background max-sm:hidden',
        level === 2 ? 'border-2 border-input bg-card' : 'bg-primary')}>
        {level !== 2 && <span className="size-1.5 rounded-full bg-primary-foreground" />}
      </span>
      <article className="grid gap-3 rounded-2xl border border-border bg-card p-5 sm:p-6">
        <header className="flex flex-wrap items-center gap-x-2.5 gap-y-1.5">
          <span className="text-xl leading-none font-bold tracking-[-0.02em] tabular-nums">{release.version}</span>
          <span className={cn(tag, level === 2 ? 'bg-muted text-muted-foreground' : 'bg-accent text-accent-foreground')}>{stepName[level]}</span>
          {isRunning && <span className={cn(tag, 'bg-primary text-primary-foreground')}>No ar agora</span>}
          <time className="ml-auto text-sm tabular-nums text-muted-foreground">{release.date}</time>
          <h3 className="m-0 basis-full text-base leading-snug font-semibold text-balance">{release.title}</h3>
        </header>
        <ul className="m-0 grid list-none gap-2 border-t border-border p-0 pt-3">
          {release.changes.map((change) => {
            const kind = kinds[change.kind];
            const Icon = kind.icon;
            return (
              <li className="grid grid-cols-[auto_minmax(0,1fr)] items-start gap-x-3 leading-snug max-sm:grid-cols-1 max-sm:gap-y-1" key={change.text}>
                <span className={cn('mt-px inline-flex min-w-[5.75rem] items-center gap-1 justify-self-start rounded-full px-2 py-0.5 text-xs font-semibold', kind.tone)}>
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

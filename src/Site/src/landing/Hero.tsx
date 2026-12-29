import { ArrowDown, ArrowRight, Award, Captions, Check, Trophy } from 'lucide-react';
import type { FormEvent, ReactNode } from 'react';
import { button, container } from '../components/ui';
import { cn } from '../lib/cn';
import { digitsOf } from '../lib/forms';
import { scrollToPart, Words } from '../lib/motion';
import { bracketText, peopleFrom } from '../plans';
import { SeasonLights } from '../season/SeasonLights';
import { YearBoard } from '../season/YearBoard';

const proof = ['Sem burocracias', 'Customizável', 'Não necessita instalação de aplicativos', 'Certificados individuais'];

/** The top of the page: what it is, the price question that leads to the plans, and the participant's phone. */
export function Hero({ people, onPeople }: { people: string; onPeople: (value: string) => void }) {
  const showPlans = (event: FormEvent) => { event.preventDefault(); scrollToPart('planos'); };
  return (
    <section id="topo" className="relative isolate overflow-clip bg-forest-900 text-white">
      <Backdrop />
      <SeasonLights />
      <YearBoard />
      <div className={cn(container, 'grid items-center gap-14 pt-14 pb-20 lg:grid-cols-[minmax(0,1.08fr)_minmax(0,0.92fr)] lg:gap-10 lg:pt-20 lg:pb-28')}>
        <div className="flex min-w-0 flex-col gap-6">
          <span className="inline-flex items-center gap-2 self-start rounded-full bg-white/8 px-3.5 py-2 text-sm font-semibold text-moss-89 ring-1 ring-white/10 motion-safe:animate-rise">
            <span className="size-2 rounded-full bg-signal motion-safe:animate-pulse-dot" />
            Compra 100% online · acesso na hora
          </span>
          <h1 className="font-display text-[clamp(2.75rem,7vw,5rem)] font-extrabold leading-[0.98] tracking-[-0.035em] text-balance">
            <Words immediate delay={0} step={35} accentClassName="text-signal" parts={[{ text: 'A SIPAT da sua empresa, ' }, { text: 'no ar hoje.', accent: true }]} />
          </h1>
          <p className="max-w-[560px] text-lg leading-relaxed text-pretty text-moss-125 motion-safe:animate-rise sm:text-[19px]" style={{ animationDelay: '140ms' }}>
            Vídeos, jogos com ranking, certificado e relatório diário no celular de cada pessoa. Escolha o plano e comece hoje.
          </p>
          <form onSubmit={showPlans} className="flex max-w-[560px] flex-col gap-3 rounded-3xl bg-white/[0.07] p-5 ring-1 ring-white/15 motion-safe:animate-rise" style={{ animationDelay: '200ms' }}>
            <label htmlFor="pessoas-topo" className="text-[15px] font-bold">Quantas pessoas vão participar?</label>
            <div className="flex flex-wrap gap-2.5">
              <input id="pessoas-topo" data-theme="light" type="text" inputMode="numeric" autoComplete="off" value={people} onChange={event => onPeople(digitsOf(event.target.value))}
                className={cn('h-14 min-w-0 flex-[1_1_180px] rounded-[18px] bg-surface px-4.5 text-[22px] font-bold text-ink outline-none transition-shadow duration-150 focus:ring-4 focus:ring-signal/60')} />
              <button type="submit" className={button('signal')}>Ver o preço <ArrowRight aria-hidden="true" className="size-[18px]" /></button>
            </div>
            <p className="text-sm text-moss-165" aria-live="polite">Faixa: {bracketText(peopleFrom(people))}</p>
          </form>
          <ul className="grid grid-cols-1 justify-start gap-x-6 gap-y-2.5 sm:grid-cols-[auto_auto] text-sm font-semibold text-moss-89 motion-safe:animate-rise" style={{ animationDelay: '260ms' }}>
            {proof.map(item => (
              <li key={item} className="inline-flex items-center gap-2"><Check aria-hidden="true" className="size-[18px] text-mint-300" />{item}</li>
            ))}
          </ul>
          <a href="#como" className="inline-flex items-center gap-2 self-start rounded-lg text-sm font-semibold text-moss-89 transition-colors duration-150 hover:text-white focus-visible:outline-2 focus-visible:outline-offset-4 focus-visible:outline-signal motion-safe:animate-rise" style={{ animationDelay: '320ms' }}>
            Veja como funciona <ArrowDown aria-hidden="true" className="size-[18px] motion-safe:animate-nudge" />
          </a>
        </div>
        <Phone />
      </div>
    </section>
  );
}

/** A fine grid that fades out at the edges and two slow lights that drift behind the text. */
function Backdrop() {
  return (
    <div aria-hidden="true" className="pointer-events-none absolute inset-0 -z-10">
      <div className="absolute inset-0 [background-image:linear-gradient(rgba(255,255,255,0.045)_1px,transparent_1px),linear-gradient(90deg,rgba(255,255,255,0.045)_1px,transparent_1px)] [background-size:56px_56px] [mask-image:radial-gradient(ellipse_70%_60%_at_70%_35%,black,transparent)]" />
      <div className="absolute -top-56 -right-44 size-[760px] rounded-full bg-[radial-gradient(closest-side,--alpha(var(--color-fern-430)/50%),transparent)] motion-safe:animate-drift" />
      <div className="absolute -bottom-72 -left-52 size-[680px] rounded-full bg-[radial-gradient(closest-side,--alpha(var(--color-signal)/13%),transparent)] motion-safe:animate-drift-late" />
    </div>
  );
}

/** What a participant sees on the phone: the day, the video to continue, the day done and the day still closed. */
function Phone() {
  return (
    <div aria-hidden="true" className="relative mx-auto w-full max-w-[520px] py-3">
      <div className="motion-safe:animate-rise" style={{ animationDelay: '100ms' }}>
        <div className="mx-auto w-[282px] motion-safe:animate-float sm:w-[300px] lg:w-[320px] xl:w-[340px]">
          <div className="rounded-[46px] bg-forest-700 p-2.5 shadow-[0_40px_80px_-30px_rgba(0,0,0,0.75)] ring-1 ring-white/10">
            <img src="/produto/celular-colaborador.webp" width={780} height={1688} fetchPriority="high" alt="" className="block h-auto w-full rounded-[37px]" />
          </div>
        </div>
      </div>
      <Floating className="-bottom-4 left-0 origin-bottom-left max-sm:-bottom-12 max-sm:-left-2 max-sm:scale-90 lg:max-xl:-left-4 lg:max-xl:scale-85" delay={500}>
        <span className="flex items-center gap-3 rounded-[18px] bg-surface px-4 py-3 text-ink shadow-[0_18px_40px_-18px_rgba(0,0,0,0.6)]">
          <span className="grid size-9 place-items-center rounded-xl bg-mint-100 text-brand"><Award className="size-[18px]" /></span>
          <span><span className="block text-sm font-extrabold">Certificado emitido</span><span className="block text-xs text-muted">Maria Souza · SIPAT 2026</span></span>
        </span>
      </Floating>
      <Floating className="top-[3%] right-0 origin-top-right sm:-right-4 lg:-right-6 max-sm:hidden lg:max-xl:scale-85" delay={600} late>
        <span className="flex items-center gap-3 rounded-[18px] bg-forest-950/80 px-4 py-3 text-white shadow-[0_18px_40px_-18px_rgba(0,0,0,0.6)] ring-1 ring-white/15 backdrop-blur-md">
          <span className="grid size-9 place-items-center rounded-xl bg-white/10 text-mint-300"><Captions className="size-[18px]" /></span>
          <span><span className="block text-sm font-extrabold">Legendas automáticas</span><span className="block text-xs text-moss-165">geradas por IA</span></span>
        </span>
      </Floating>
      <Floating className="right-0 top-[51%] origin-top-right lg:-right-6 max-sm:-top-8 max-sm:-right-2 max-sm:scale-90 lg:max-xl:scale-85" delay={700} late>
        <span className="flex items-center gap-3 rounded-[18px] bg-signal px-4 py-3 text-forest-900 shadow-[0_18px_40px_-18px_rgba(0,0,0,0.6)]">
          <Trophy className="size-[22px]" />
          <span><span className="block text-sm font-extrabold">1º lugar no ranking</span><span className="block text-xs">Setor Expedição</span></span>
        </span>
      </Floating>
    </div>
  );
}
function Floating({ className, delay, late = false, children }: { className: string; delay: number; late?: boolean; children: ReactNode }) {
  return (
    <div className={cn('absolute motion-safe:animate-rise', className)} style={{ animationDelay: `${delay}ms` }}>
      <div className={late ? 'motion-safe:animate-float-late' : 'motion-safe:animate-float'}>{children}</div>
    </div>
  );
}

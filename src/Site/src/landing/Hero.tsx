import { ArrowDown, ArrowRight, Award, Captions, Check, Lock, Trophy } from 'lucide-react';
import type { FormEvent, ReactNode } from 'react';
import { button, container, numberField } from '../components/ui';
import { cn } from '../lib/cn';
import { mark } from '../lib/funnel';
import { scrollToPart, Words } from '../lib/motion';
import { bracketText, peopleFrom } from '../plans';

const proof = ['Sem reunião nem proposta', 'No celular, sem instalar', 'Certificado para cada pessoa'];

/** The top of the page: what it is, the price question that leads to the plans, and the participant's phone. */
export function Hero({ people, onPeople }: { people: string; onPeople: (value: string) => void }) {
  const showPlans = (event: FormEvent) => { event.preventDefault(); mark('viu_o_preco', { pessoas: peopleFrom(people) }); scrollToPart('planos'); };
  return (
    <section id="topo" className="relative isolate overflow-hidden bg-forest-900 text-white">
      <Backdrop />
      <div className={cn(container, 'grid items-center gap-14 pt-14 pb-20 lg:grid-cols-[minmax(0,1.08fr)_minmax(0,0.92fr)] lg:gap-10 lg:pt-20 lg:pb-28')}>
        <div className="flex min-w-0 flex-col gap-6">
          <span className="inline-flex items-center gap-2 self-start rounded-full bg-white/8 px-3.5 py-2 text-sm font-semibold text-[#d6e6de] ring-1 ring-white/10 motion-safe:animate-rise">
            <span className="size-2 rounded-full bg-signal motion-safe:animate-pulse-dot" />
            Compra 100% online · acesso na hora
          </span>
          <h1 className="font-display text-[clamp(2.75rem,7vw,5rem)] font-extrabold leading-[0.98] tracking-[-0.035em] text-balance">
            <Words immediate delay={120} step={55} accentClassName="text-signal" parts={[{ text: 'A SIPAT da sua empresa, ' }, { text: 'no ar hoje.', accent: true }]} />
          </h1>
          <p className="max-w-[560px] text-lg leading-relaxed text-pretty text-[#c9dbd2] motion-safe:animate-rise sm:text-[19px]" style={{ animationDelay: '420ms' }}>
            Treinamentos em vídeo, jogos com ranking, certificado e relatório por dia, no celular de cada pessoa. Escolha o plano, pague com Pix, cartão ou boleto e receba o acesso por e-mail na mesma hora.
          </p>
          <form onSubmit={showPlans} className="flex max-w-[560px] flex-col gap-3 rounded-3xl bg-white/[0.07] p-5 ring-1 ring-white/15 motion-safe:animate-rise" style={{ animationDelay: '520ms' }}>
            <label htmlFor="pessoas-topo" className="text-[15px] font-bold">Quantas pessoas vão participar?</label>
            <div className="flex flex-wrap gap-2.5">
              <input id="pessoas-topo" data-theme="light" type="number" inputMode="numeric" min={1} value={people} onChange={event => onPeople(event.target.value)}
                className={cn('h-14 min-w-0 flex-[1_1_180px] rounded-[18px] bg-surface px-4.5 text-[22px] font-bold text-ink outline-none transition-shadow duration-150 focus:ring-4 focus:ring-signal/60', numberField)} />
              <button type="submit" className={button('signal')}>Ver o preço <ArrowRight aria-hidden="true" className="size-[18px]" /></button>
            </div>
            <p className="text-sm text-[#b9cfc4]" aria-live="polite">Faixa: {bracketText(peopleFrom(people))}</p>
          </form>
          <ul className="flex flex-wrap gap-x-6 gap-y-2.5 text-sm font-semibold text-[#d6e6de] motion-safe:animate-rise" style={{ animationDelay: '620ms' }}>
            {proof.map(item => (
              <li key={item} className="inline-flex items-center gap-2"><Check aria-hidden="true" className="size-[18px] text-mint-300" />{item}</li>
            ))}
          </ul>
          <a href="#como" className="inline-flex items-center gap-2 self-start rounded-lg text-sm font-semibold text-[#d6e6de] transition-colors duration-150 hover:text-white focus-visible:outline-2 focus-visible:outline-offset-4 focus-visible:outline-signal motion-safe:animate-rise" style={{ animationDelay: '700ms' }}>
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
      <div className="absolute -top-56 -right-44 size-[760px] rounded-full bg-[radial-gradient(closest-side,rgba(31,140,96,0.5),transparent)] motion-safe:animate-drift" />
      <div className="absolute -bottom-72 -left-52 size-[680px] rounded-full bg-[radial-gradient(closest-side,rgba(255,209,102,0.13),transparent)] motion-safe:animate-drift-late" />
    </div>
  );
}

/** What a participant sees on the phone: the day, the video to continue, the day done and the day still closed. */
function Phone() {
  return (
    <div aria-hidden="true" className="relative mx-auto w-full max-w-[460px] py-3">
      <div className="motion-safe:animate-rise" style={{ animationDelay: '220ms' }}>
        <div className="mx-auto w-[282px] motion-safe:animate-float sm:w-[300px]">
          <div className="rounded-[46px] bg-forest-700 p-2.5 shadow-[0_40px_80px_-30px_rgba(0,0,0,0.75)] ring-1 ring-white/10">
            <div data-theme="light" className="flex h-[580px] flex-col overflow-hidden rounded-[37px] bg-canvas text-ink sm:h-[610px]">
              <div className="bg-brand px-5 pt-8 pb-5 text-white">
                <p className="text-xs text-[#cfe5da]">Boa Safra</p>
                <p className="mt-1 font-display text-[25px] font-extrabold">Olá, Maria</p>
                <p className="mt-3.5 text-[13px] font-semibold">Dia 2 de 5 · Ergonomia</p>
                <div className="mt-2 h-2 rounded-full bg-white/25">
                  <div className="h-full w-2/5 origin-left rounded-full bg-signal motion-safe:animate-grow-x" />
                </div>
              </div>
              <div className="flex flex-col gap-2.5 p-3.5">
                <div className="overflow-hidden rounded-[18px] bg-surface shadow-[0_4px_14px_-6px_rgba(14,42,34,0.2)]">
                  <img src="/covers/ergonomics.jpg" alt="" className="block h-[118px] w-full object-cover" />
                  <div className="px-3.5 pt-3 pb-3.5">
                    <p className="text-[15px] font-bold">Postura no trabalho</p>
                    <p className="mt-0.5 text-xs text-muted">Vídeo 2 de 4 · 6 min</p>
                    <span className="relative mt-2.5 block overflow-hidden rounded-xl bg-brand py-2.5 text-center text-[13px] font-bold text-white">
                      Continuar vídeo
                      <span className="absolute inset-y-0 left-0 w-1/3 bg-linear-to-r from-transparent via-white/35 to-transparent motion-safe:animate-gleam motion-reduce:hidden" />
                    </span>
                  </div>
                </div>
                <DayRow cover="/covers/safety.jpg" title="Dia 1 · Segurança" note="Concluído" done />
                <DayRow cover="/covers/wellbeing.jpg" title="Dia 3 · Saúde mental" note="Abre amanhã" />
              </div>
            </div>
          </div>
        </div>
      </div>
      <Floating className="top-[16%] left-0 max-sm:scale-90" delay={760}>
        <span className="flex items-center gap-3 rounded-[18px] bg-surface px-4 py-3 text-ink shadow-[0_18px_40px_-18px_rgba(0,0,0,0.6)]">
          <span className="grid size-9 place-items-center rounded-xl bg-mint-100 text-brand"><Award className="size-[18px]" /></span>
          <span><span className="block text-sm font-extrabold">Certificado emitido</span><span className="block text-xs text-muted">Maria Souza · Dia 1</span></span>
        </span>
      </Floating>
      <Floating className="top-[3%] right-0 max-sm:hidden" delay={900} late>
        <span className="flex items-center gap-3 rounded-[18px] bg-forest-950/80 px-4 py-3 text-white shadow-[0_18px_40px_-18px_rgba(0,0,0,0.6)] ring-1 ring-white/15 backdrop-blur-md">
          <span className="grid size-9 place-items-center rounded-xl bg-white/10 text-mint-300"><Captions className="size-[18px]" /></span>
          <span><span className="block text-sm font-extrabold">Legenda em espanhol</span><span className="block text-xs text-[#b9cfc4]">com IA aplicada</span></span>
        </span>
      </Floating>
      <Floating className="right-0 bottom-[17%] max-sm:scale-90" delay={1040} late>
        <span className="flex items-center gap-3 rounded-[18px] bg-signal px-4 py-3 text-forest-900 shadow-[0_18px_40px_-18px_rgba(0,0,0,0.6)]">
          <Trophy className="size-[22px]" />
          <span><span className="block text-sm font-extrabold">1º lugar no ranking</span><span className="block text-xs">Setor Expedição</span></span>
        </span>
      </Floating>
    </div>
  );
}

function DayRow({ cover, title, note, done = false }: { cover: string; title: string; note: string; done?: boolean }) {
  return (
    <div className="flex items-center gap-2.5 rounded-[14px] bg-surface p-2">
      <img src={cover} alt="" className="size-[46px] rounded-[10px] object-cover" />
      <div className="min-w-0 flex-1">
        <p className="text-[13px] font-bold">{title}</p>
        <p className={cn('text-xs', done ? 'font-semibold text-brand' : 'text-muted')}>{note}</p>
      </div>
      {done ? <Check className="size-[18px] text-brand" /> : <Lock className="size-[18px] text-muted" />}
    </div>
  );
}

/** A card that arrives after the phone and then floats on its own beat. */
function Floating({ className, delay, late = false, children }: { className: string; delay: number; late?: boolean; children: ReactNode }) {
  return (
    <div className={cn('absolute motion-safe:animate-rise', className)} style={{ animationDelay: `${delay}ms` }}>
      <div className={late ? 'motion-safe:animate-float-late' : 'motion-safe:animate-float'}>{children}</div>
    </div>
  );
}

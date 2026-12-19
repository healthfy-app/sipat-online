import { ArrowRight, Building2, LayoutDashboard, Palette, Presentation, ShieldCheck } from 'lucide-react';
import { useState } from 'react';
import { button, container } from '../components/ui';
import { cn } from '../lib/cn';
import { Reveal } from '../lib/motion';
import { bracketText, brackets, metal, peopleFrom, planNames, priceOf, priceText, type PlanName } from '../plans';
import { marginOf } from '../resale';
import { Heading, Point } from './parts';

/** The smallest and the largest share of the page's price that stays with the partner, over every plan and bracket. */
const shares = planNames.flatMap(plan => brackets.map(top => marginOf(plan, top)?.share ?? 0));
const range = { from: Math.min(...shares), to: Math.max(...shares) };

/**
 * For who sells the SIPAT to other companies: consultancies and outsourced safety teams. What a partner gets (its own
 * portal, every company on one panel, the way into each one, a demonstration company and the resale table), what stays
 * with it on a sale of the size typed above, and the way to ask. The resale table itself is not on the page: a partner's
 * customers read this page too. SIPAT Online approves each partner, and the page says so beside the button.
 */
export function Partners({ people, onApply }: { people: string; onApply: () => void }) {
  const count = peopleFrom(people);
  const [plan, setPlan] = useState<PlanName>('Diamante');
  const margin = marginOf(plan, count);
  const sells = priceOf(plan, count, 'cliente');
  return (
    <section id="parceiros" className="relative isolate overflow-hidden bg-forest-950 py-16 text-white lg:py-20">
      <div aria-hidden="true" className="pointer-events-none absolute -top-48 -left-40 -z-10 size-[760px] rounded-full bg-[radial-gradient(closest-side,rgba(31,140,96,0.26),transparent)] motion-safe:animate-drift" />
      <div aria-hidden="true" className="pointer-events-none absolute -right-48 -bottom-56 -z-10 size-[680px] rounded-full bg-[radial-gradient(closest-side,rgba(255,209,102,0.12),transparent)] motion-safe:animate-drift-late" />
      <div className={container}>
        <Heading light eyebrow="Parceiros revendedores" parts={[{ text: 'Leve a SIPAT Online às empresas que você atende, ' }, { text: 'com a sua marca.', accent: true }]}
          lead="Para consultorias, assessorias de SST e quem organiza SIPATs para vários clientes. Você ganha um portal próprio, uma tabela de revenda e todas as empresas em um painel só." />
        <div className="mt-10 grid gap-5 lg:mt-12 lg:grid-cols-[minmax(0,1fr)_minmax(0,460px)] lg:gap-8">
          <Reveal as="ul" className="grid content-start gap-x-8 gap-y-7 sm:grid-cols-2">
            <Point light icon={Palette} title="Portal com a sua marca">Endereço, logo e cores da sua empresa: é nele que você entra e atende os seus clientes.</Point>
            <Point light icon={LayoutDashboard} title="Todas as empresas em um painel">O plano, as pessoas e o treinamento de cada empresa, e em que pé ele está.</Point>
            <Point light icon={Building2} title="Você monta a SIPAT de cada uma">Entra em cada empresa como administrador e cuida da programação, das pessoas e da marca dela.</Point>
            <Point light icon={Presentation} title="Empresa de demonstração">Uma empresa sua, sem custo, no plano mais completo, para mostrar a plataforma antes de vender.</Point>
          </Reveal>

          <Reveal delay={120} className="relative isolate overflow-hidden rounded-[32px] bg-forest-900 p-6 ring-1 ring-white/10 sm:p-8">
            <span aria-hidden="true" className="pointer-events-none absolute inset-y-0 -left-1/3 -z-10 w-1/3 bg-linear-to-r from-transparent via-white/[0.06] to-transparent motion-safe:animate-gleam" />
            <p className="text-[13px] font-extrabold uppercase tracking-[0.08em] text-mint-300">Tabela de revenda</p>
            <p className="mt-2 font-display text-[28px] font-extrabold leading-tight tracking-[-0.02em]">
              De {range.from}% a {range.to}% do preço do site <span className="text-signal">ficam com você.</span>
            </p>
            <div role="group" aria-label="Plano do exemplo" className="mt-6 flex flex-wrap gap-2">
              {planNames.map(name => (
                <button key={name} type="button" aria-pressed={name === plan} onClick={() => setPlan(name)}
                  className={cn('rounded-full px-3.5 py-1.5 text-sm font-extrabold transition-[scale,opacity,box-shadow] duration-150 active:scale-[0.96] focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-signal',
                    metal[name], name === plan ? 'shadow-[0_0_0_3px_rgba(255,255,255,0.28)]' : 'opacity-55 hover:opacity-90')}>
                  {name}
                </button>
              ))}
            </div>
            <dl className="mt-5 flex flex-col gap-2.5" aria-live="polite">
              <div className="flex items-baseline justify-between gap-4 rounded-2xl bg-white/[0.05] px-4.5 py-3.5">
                <dt className="text-[15px] text-[#c9dbd2]">Uma SIPAT {plan}, {bracketText(count)}, no site</dt>
                <dd key={`${plan}-${count}-site`} className="shrink-0 text-lg font-extrabold tabular-nums motion-safe:animate-caption">{priceText(sells)}</dd>
              </div>
              <div className="flex items-baseline justify-between gap-4 rounded-2xl bg-signal/12 px-4.5 py-3.5 ring-1 ring-signal/40">
                <dt className="text-[15px] font-bold text-signal">Fica com você nessa venda</dt>
                <dd key={`${plan}-${count}-margem`} className="shrink-0 font-display text-[28px] font-extrabold leading-none tracking-[-0.02em] text-signal tabular-nums motion-safe:animate-caption">
                  {margin ? priceText({ kind: 'value', value: margin.value }) : 'Sob proposta'}
                </dd>
              </div>
            </dl>
            <p className="mt-3 text-[13px] leading-relaxed text-[#9fbcae]">Exemplo de quem vende pelo preço do site, com o número de pessoas escolhido em Planos. O preço final ao seu cliente é você quem define.</p>
            <button type="button" onClick={onApply} className={button('signal', 'md', 'mt-6 w-full')}>
              Quero ser parceiro<ArrowRight aria-hidden="true" className="size-[18px]" />
            </button>
            <p className="mt-4 flex items-start gap-2.5 text-sm leading-relaxed text-[#c9dbd2]">
              <ShieldCheck aria-hidden="true" className="mt-0.5 size-[18px] shrink-0 text-mint-300" />
              <span>Cadastrar-se não custa nada. <strong className="text-white">A SIPAT Online aprova cada parceiro</strong> antes de o portal abrir.</span>
            </p>
          </Reveal>
        </div>
      </div>
    </section>
  );
}

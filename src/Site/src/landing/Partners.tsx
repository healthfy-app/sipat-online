import { ArrowRight, BadgeCheck, Building2, LayoutDashboard, Palette, Presentation, Rocket, Send, ShieldCheck } from 'lucide-react';
import { button, container } from '../components/ui';
import { Reveal } from '../lib/motion';
import { Heading, Point } from './parts';

const steps = [
  { icon: Send, title: 'Peça a parceria', text: 'Os dados da sua empresa e o endereço do seu portal. Leva poucos minutos.' },
  { icon: BadgeCheck, title: 'A SIPAT Online aprova', text: 'A nossa equipe avalia o pedido e avisa você por e-mail.' },
  { icon: Rocket, title: 'Mostre e venda', text: 'Abra a sua empresa de demonstração e contrate cada cliente pela tabela de revenda.' },
];

/**
 * For who sells the SIPAT to other companies: consultancies and outsourced safety teams. What a partner gets (its own
 * portal, every company on one panel, the way into each one, a demonstration company) and how it becomes one. No price,
 * share or margin here (asked on 19/12/2026): a partner's customers read this page too, and the partner sees its table on
 * its own panel. SIPAT Online approves each partner, and the page says so beside the button.
 */
export function Partners({ onApply }: { onApply: () => void }) {
  return (
    <section id="parceiros" className="relative isolate overflow-clip bg-forest-950 py-16 text-white lg:py-20">
      <div aria-hidden="true" className="pointer-events-none absolute -top-48 -left-40 -z-10 size-[760px] rounded-full bg-[radial-gradient(closest-side,--alpha(var(--color-fern-430)/26%),transparent)] motion-safe:animate-drift" />
      <div aria-hidden="true" className="pointer-events-none absolute -right-48 -bottom-56 -z-10 size-[680px] rounded-full bg-[radial-gradient(closest-side,--alpha(var(--color-signal)/12%),transparent)] motion-safe:animate-drift-late" />
      <div className={`${container} grid gap-10 lg:grid-cols-[minmax(0,1fr)_minmax(0,420px)] lg:gap-14`}>
        <div className="flex flex-col justify-between gap-10">
          <Heading light eyebrow="Parceiros revendedores" parts={[{ text: 'Leve a SIPAT Online às empresas que você atende, ' }, { text: 'com a sua marca.', accent: true }]}
            lead="Para consultorias, assessorias de SST e quem organiza SIPATs para vários clientes. Você ganha um portal próprio, uma tabela de revenda e todas as empresas em um painel só." />
          <Reveal as="ul" className="grid content-start gap-x-8 gap-y-7 sm:grid-cols-2">
            <Point light icon={Palette} title="Portal com a sua marca">Endereço, logo e cores da sua empresa: é nele que você entra e atende os seus clientes.</Point>
            <Point light icon={LayoutDashboard} title="Todas as empresas em um painel">O plano, as pessoas e o treinamento de cada empresa, e em que pé ele está.</Point>
            <Point light icon={Building2} title="Você monta a SIPAT de cada uma">Entra em cada empresa como administrador e cuida da programação, das pessoas e da marca dela.</Point>
            <Point light icon={Presentation} title="Empresa de demonstração">Uma empresa sua, sem custo, no plano mais completo, para mostrar a plataforma antes de vender.</Point>
          </Reveal>
        </div>

        <Reveal delay={120} className="relative isolate flex flex-col overflow-clip rounded-[32px] bg-forest-900 p-6 ring-1 ring-white/10 sm:p-8">
          <span aria-hidden="true" className="pointer-events-none absolute inset-y-0 -left-1/3 -z-10 w-1/3 bg-linear-to-r from-transparent via-white/[0.06] to-transparent motion-safe:animate-gleam" />
          <p className="text-[13px] font-extrabold uppercase tracking-[0.08em] text-mint-300">Como funciona</p>
          <p className="mt-2 font-display text-[28px] font-extrabold leading-tight tracking-[-0.02em]">
            Do pedido à <span className="text-signal">primeira venda.</span>
          </p>
          <ol className="mt-7 mb-8 flex flex-1 flex-col gap-6">
            {steps.map((step, index) => (
              <li key={step.title} className="relative flex gap-4">
                {index < steps.length - 1 && <span aria-hidden="true" className="absolute top-12 -bottom-5 left-[21px] w-0.5 rounded-full bg-white/12" />}
                <span className="grid size-11 shrink-0 place-items-center rounded-2xl bg-signal text-forest-950"><step.icon aria-hidden="true" className="size-5" /></span>
                <span className="pt-0.5">
                  <strong className="block text-[17px] font-extrabold">{step.title}</strong>
                  <span className="mt-1 block text-[15px] leading-relaxed text-moss-125">{step.text}</span>
                </span>
              </li>
            ))}
          </ol>
          <button type="button" onClick={onApply} className={button('signal', 'md', 'w-full')}>
            Quero ser parceiro<ArrowRight aria-hidden="true" className="size-[18px]" />
          </button>
          <p className="mt-4 flex items-start gap-2.5 text-sm leading-relaxed text-moss-125">
            <ShieldCheck aria-hidden="true" className="mt-0.5 size-[18px] shrink-0 text-mint-300" />
            <span>Cadastrar-se não custa nada. <strong className="text-white">A SIPAT Online aprova cada parceiro</strong> antes de o portal abrir.</span>
          </p>
        </Reveal>
      </div>
    </section>
  );
}

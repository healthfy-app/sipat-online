import { ArrowDown } from 'lucide-react';
import { Signature } from '../components/Signature';
import { container } from '../components/ui';
import { cn } from '../lib/cn';
import { PriceCheck } from './PriceCheck';
import { ProductShot } from './ProductShot';

/**
 * The top of the page: what the SIPAT Online does, the price question that leads to the plans, and the product itself.
 * Behind it, the forest with a soft light and a faint grid, as before the redesign: the user liked that depth.
 */
export function Hero({ people, onPeople }: { people: string; onPeople: (value: string) => void }) {
  return (
    <section id="topo" className="relative isolate overflow-hidden bg-forest-900 text-white">
      <Backdrop />
      <div className={cn(container, 'pt-14 pb-16 sm:pt-20 sm:pb-20 lg:pt-24 lg:pb-24')}>
        <div className="grid grid-cols-[minmax(0,1fr)] items-center gap-12 lg:grid-cols-[minmax(0,1fr)_minmax(0,400px)] lg:gap-16">
          <div className="flex min-w-0 flex-col items-start">
            <p className="flex items-center gap-3 text-sm font-semibold text-[#cfe0d7]">
              <Signature onDark />
              Compra online, acesso na hora
            </p>
            <h1 className="mt-6 font-display text-[clamp(2.75rem,7vw,4.5rem)] font-extrabold leading-[0.98] tracking-[-0.035em] text-balance sm:text-wrap">
              A SIPAT da sua empresa, <span className="text-signal">no ar hoje.</span>
            </h1>
            <p className="mt-6 max-w-[36rem] text-lg leading-relaxed text-pretty text-[#c3d6cb] sm:text-[19px]">
              Organize os treinamentos de cada dia, acompanhe a participação de cada colaborador, emita os certificados e veja os
              resultados num lugar só. A equipe assiste pelo celular, sem instalar nada.
            </p>
            <a href="#como"
              className="group mt-8 inline-flex items-center gap-2 rounded-md text-[15px] font-semibold text-white/90 transition-colors duration-150 hover:text-white focus-visible:outline-2 focus-visible:outline-offset-4 focus-visible:outline-signal">
              Veja como funciona
              <ArrowDown aria-hidden="true" className="size-[18px] transition-transform duration-200 ease-out group-hover:translate-y-0.5" />
            </a>
          </div>
          <PriceCheck people={people} onPeople={onPeople} />
        </div>
        <ProductShot />
      </div>
    </section>
  );
}

function Backdrop() {
  return (
    <div aria-hidden="true" className="pointer-events-none absolute inset-0 -z-10">
      <div className="absolute inset-0 [background-image:linear-gradient(rgba(255,255,255,0.045)_1px,transparent_1px),linear-gradient(90deg,rgba(255,255,255,0.045)_1px,transparent_1px)] [background-size:56px_56px] [mask-image:radial-gradient(ellipse_70%_60%_at_70%_35%,black,transparent)]" />
      <div className="absolute -top-56 -right-44 size-[760px] rounded-full bg-[radial-gradient(closest-side,rgba(31,140,96,0.5),transparent)] motion-safe:animate-drift" />
      <div className="absolute -bottom-72 -left-52 size-[680px] rounded-full bg-[radial-gradient(closest-side,rgba(255,209,102,0.13),transparent)] motion-safe:animate-drift-late" />
    </div>
  );
}

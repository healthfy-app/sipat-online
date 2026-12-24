import { ArrowRight, ExternalLink, MessageCircle } from 'lucide-react';
import { useEffect } from 'react';
import { Link } from 'react-router-dom';
import { SiteFooter } from '../components/SiteFooter';
import { SiteHeader } from '../components/SiteHeader';
import { button, container } from '../components/ui';
import { cn } from '../lib/cn';
import { whatsapp } from '../lib/contact';
import { topics } from './topics';

/** The official texts the page rests on, as the .env names them (VITE_LAW_*). */
const sources = [
  { label: 'NR-5, na redação da Portaria MTP 422/2021', href: import.meta.env.VITE_LAW_NR5 },
  { label: 'Portaria MTP 4.219/2022: a CIPA e o assédio', href: import.meta.env.VITE_LAW_NR5_HARASSMENT },
  { label: 'Lei 14.457/2022: Programa Emprega + Mulheres', href: import.meta.env.VITE_LAW_14457 },
  { label: 'NR-1 atualizada: item 1.4.1.1', href: import.meta.env.VITE_LAW_NR1 },
  { label: 'Portaria SSMT 33/1983: a SIPAT na NR-5 de 1983', href: import.meta.env.VITE_LAW_NR5_1983 },
];

const title = 'O que é a SIPAT, o que diz a NR-5 e como fazer · SIPAT Online';
const description = 'SIPAT: o que é, o que diz a NR-5, quais empresas precisam fazer, o assédio na pauta, se pode ser online e como organizar. Com os links das normas oficiais.';

/**
 * The guide to the SIPAT that Rafael Palma asked for (10/12/2026), after two pages he sent as examples: what it is, the
 * law, who must hold it and how. It has its own address, so a search can land on it, and it ends at the plans.
 */
export default function SipatPage() {
  useEffect(() => {
    document.title = title;
    const meta = document.querySelector('meta[name="description"]');
    const before = meta?.getAttribute('content');
    meta?.setAttribute('content', description);
    return () => { if (before) meta?.setAttribute('content', before); };
  }, []);
  return (
    <>
      <a href="#conteudo" className="sr-only z-50 rounded-xl bg-signal px-4 py-3 font-bold text-forest-900 focus:not-sr-only focus:fixed focus:top-3 focus:left-3">Pular para o conteúdo</a>
      <SiteHeader />
      <main id="conteudo">
        <div id="topo" className="relative isolate overflow-hidden bg-forest-900 text-white">
          <div aria-hidden="true" className="pointer-events-none absolute inset-0 -z-10">
            <div className="absolute inset-0 [background-image:linear-gradient(rgba(255,255,255,0.045)_1px,transparent_1px),linear-gradient(90deg,rgba(255,255,255,0.045)_1px,transparent_1px)] [background-size:56px_56px] [mask-image:radial-gradient(ellipse_70%_70%_at_80%_20%,black,transparent)]" />
            <div className="absolute -top-56 -right-44 size-[680px] rounded-full bg-[radial-gradient(closest-side,--alpha(var(--color-fern-430)/50%),transparent)]" />
          </div>
          <div className={cn(container, 'flex flex-col gap-5 py-16 lg:py-24')}>
            <p className="text-sm font-extrabold uppercase tracking-[0.08em] text-mint-300">Guia da SIPAT</p>
            <h1 className="max-w-[880px] font-display text-[clamp(2.5rem,6vw,4.25rem)] font-extrabold leading-none tracking-[-0.035em] text-balance">
              O que é a SIPAT e <span className="text-signal">o que diz a lei</span>
            </h1>
            <p className="max-w-[680px] text-lg leading-relaxed text-pretty text-moss-125 sm:text-[19px]">
              A Semana Interna de Prevenção de Acidentes do Trabalho é uma obrigação anual da CIPA, prevista na NR-5 desde, pelo menos, 1983. Veja o que a norma pede, quais empresas precisam fazer e como organizar a da sua.
            </p>
            <p className="text-sm font-semibold text-moss-231">Revisado em dezembro de 2026, a partir do texto oficial das normas.</p>
          </div>
        </div>
        <div className={cn(container, 'grid gap-12 py-16 lg:grid-cols-[230px_minmax(0,1fr)] lg:gap-16 lg:py-24')}>
          <nav aria-labelledby="indice-titulo" className="lg:sticky lg:top-28 lg:self-start">
            <p id="indice-titulo" className="text-sm font-extrabold uppercase tracking-[0.08em] text-brand">Nesta página</p>
            <ol className="mt-3 flex flex-col">
              {topics.map(topic => (
                <li key={topic.id}>
                  <a href={`#${topic.id}`} className="block rounded-xl px-3 py-2 text-[15px] font-semibold text-ink-soft transition-colors duration-150 hover:bg-canvas hover:text-ink focus-visible:outline-2 focus-visible:outline-brand">{topic.title}</a>
                </li>
              ))}
            </ol>
          </nav>
          <article className="flex min-w-0 max-w-[760px] flex-col gap-14">
            {topics.map(topic => (
              <section key={topic.id} id={topic.id} aria-labelledby={`${topic.id}-titulo`} className="flex scroll-mt-28 flex-col gap-5">
                <h2 id={`${topic.id}-titulo`} className="font-display text-[clamp(1.75rem,3.2vw,2.375rem)] font-extrabold leading-tight tracking-[-0.02em] text-balance">{topic.title}</h2>
                {topic.body}
              </section>
            ))}
            <Invitation />
            <Sources />
          </article>
        </div>
      </main>
      <SiteFooter />
    </>
  );
}

/** Where the guide leads: the plans, or a talk on WhatsApp. */
function Invitation() {
  return (
    <div className="relative isolate flex flex-col gap-5 overflow-hidden rounded-[28px] bg-forest-900 p-8 text-white sm:p-10">
      <div aria-hidden="true" className="absolute -top-40 -right-32 -z-10 size-[460px] rounded-full bg-[radial-gradient(closest-side,--alpha(var(--color-fern-430)/50%),transparent)]" />
      <h2 className="font-display text-[clamp(1.75rem,3.2vw,2.375rem)] font-extrabold leading-tight tracking-[-0.02em] text-balance">
        A SIPAT da sua empresa, <span className="text-signal">no celular de cada pessoa.</span>
      </h2>
      <p className="max-w-[580px] text-lg leading-relaxed text-moss-125">
        A CIPA monta a programação com a biblioteca de conteúdos e os vídeos da empresa. Cada pessoa assiste no celular, e você vê quem assistiu, dia por dia, com o certificado de cada um.
      </p>
      <div className="flex flex-wrap gap-3">
        <Link to="/#planos" className={button('signal')}>Ver os planos <ArrowRight aria-hidden="true" className="size-[18px]" /></Link>
        <a href={whatsapp('Oi, quero organizar a SIPAT da minha empresa com a SIPAT Online.')} target="_blank" rel="noopener noreferrer" className={button('outlineLight')}>
          <MessageCircle aria-hidden="true" className="size-[18px]" />Falar no WhatsApp
        </a>
      </div>
    </div>
  );
}

function Sources() {
  return (
    <section aria-labelledby="fontes-titulo" className="flex flex-col gap-4 border-t border-line pt-10">
      <h2 id="fontes-titulo" className="text-lg font-extrabold">Fontes</h2>
      <ul className="flex flex-col gap-2.5">
        {sources.map(source => (
          <li key={source.href}>
            <a href={source.href} target="_blank" rel="noopener noreferrer" className="inline-flex items-start gap-2 text-[15px] font-semibold text-brand underline-offset-4 hover:underline">
              <ExternalLink aria-hidden="true" className="mt-0.5 size-4 shrink-0" />{source.label}
            </a>
          </li>
        ))}
      </ul>
      <p className="text-sm leading-relaxed text-muted">Conteúdo informativo, revisado em dezembro de 2026. Não substitui a leitura das normas nem a orientação do SESMT ou do jurídico da empresa.</p>
    </section>
  );
}

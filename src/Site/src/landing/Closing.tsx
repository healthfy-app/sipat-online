import { ArrowRight, MessageCircle, Ticket } from 'lucide-react';
import { Link } from 'react-router-dom';
import { button, container } from '../components/ui';
import { cn } from '../lib/cn';
import { whatsapp } from '../lib/contact';
import { CountUp, Reveal, Words } from '../lib/motion';

export function Closing() {
  return (
    <section className="relative isolate overflow-clip bg-forest-900 py-16 text-white lg:py-20">
      <div aria-hidden="true" className="pointer-events-none absolute -right-40 -bottom-64 -z-10 size-[760px] rounded-full bg-[radial-gradient(closest-side,rgba(255,209,102,0.14),transparent)] motion-safe:animate-drift" />
      <div className={cn(container, 'flex flex-col gap-12')}>
        {/* each number keeps its word: where the line is short the pairs wrap, never a word left alone */}
        <div className="flex flex-wrap items-baseline gap-x-12 gap-y-2 font-display font-extrabold leading-[0.9] tracking-[-0.05em] text-signal">
          <span className="flex items-baseline gap-x-4">
            <span className="text-[clamp(4.5rem,13vw,10.5rem)]"><CountUp to={200} suffix="+" /></span>
            <span className="text-[clamp(1.5rem,3vw,2.25rem)] tracking-[-0.02em] text-[#d6e6de]">vídeos</span>
          </span>
          <span className="flex items-baseline gap-x-4">
            <span className="text-[clamp(4.5rem,13vw,10.5rem)]"><CountUp to={200} suffix="+" /></span>
            <span className="text-[clamp(1.5rem,3vw,2.25rem)] tracking-[-0.02em] text-[#d6e6de]">jogos</span>
          </span>
          {/* the prize draw has no number: it closes the line with its own badge, and takes who reads to its part of the page */}
          <Reveal delay={150} className="w-full pt-6">
            <a href="#sorteios" className="group inline-flex items-center gap-x-4 rounded-2xl outline-offset-8">
              <span className="grid size-14 shrink-0 place-items-center rounded-2xl bg-signal text-forest-900 transition-transform duration-200 group-hover:-rotate-6 max-sm:size-12"><Ticket aria-hidden="true" className="size-7 max-sm:size-6" /></span>
              <span className="text-[clamp(1.5rem,3vw,2.25rem)] leading-[1.1] tracking-[-0.02em] text-[#d6e6de]">e <span className="text-signal">sorteio de prêmios</span> ao vivo, no telão e no celular</span>
            </a>
          </Reveal>
        </div>
        {/* the two buttons go beside the heading only where both fit in one line; below that they sit under it */}
        <div className="flex flex-col justify-between gap-8 xl:flex-row xl:items-end">
          <h2 className="max-w-[720px] font-display text-[clamp(2.25rem,4.6vw,3.5rem)] font-extrabold leading-[1.02] tracking-[-0.03em] text-balance">
            <Words accentClassName="text-signal" parts={[{ text: 'Uma semana que a empresa ' }, { text: 'inteira assiste.', accent: true }]} />
          </h2>
          <Reveal delay={200} className="flex flex-wrap gap-3 xl:shrink-0 xl:flex-nowrap">
            <Link to="/contratar" className={button('signal')}>Contratar agora <ArrowRight aria-hidden="true" className="size-[18px]" /></Link>
            <a href={whatsapp()} target="_blank" rel="noopener noreferrer" className={button('outlineLight')}><MessageCircle aria-hidden="true" className="size-[18px]" />Falar no WhatsApp</a>
          </Reveal>
        </div>
      </div>
    </section>
  );
}

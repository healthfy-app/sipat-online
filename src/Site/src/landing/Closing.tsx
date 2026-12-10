import { ArrowRight, MessageCircle } from 'lucide-react';
import { Link } from 'react-router-dom';
import { Signature } from '../components/Signature';
import { button, container } from '../components/ui';
import { cn } from '../lib/cn';
import { whatsapp } from '../lib/contact';

/** The last word of the page: one sentence and the two ways forward, on the plain forest of the top. */
export function Closing() {
  return (
    <section className="bg-forest-900 py-20 text-white lg:py-28">
      <div className={cn(container, 'flex flex-col justify-between gap-10 lg:flex-row lg:items-end')}>
        <div className="flex max-w-[680px] flex-col gap-5">
          <p className="flex items-center gap-3 text-sm font-semibold text-[#cfe0d7]"><Signature onDark />Mais de 300 vídeos e 200 jogos prontos</p>
          <h2 className="font-display text-[clamp(2rem,4vw,3rem)] font-bold leading-[1.06] tracking-[-0.03em] text-balance">
            Uma semana que a empresa inteira assiste.
          </h2>
        </div>
        <div className="flex flex-wrap gap-3">
          <Link to="/contratar" className={button('signal')}>Contratar agora <ArrowRight aria-hidden="true" className="size-[18px]" /></Link>
          <a href={whatsapp()} target="_blank" rel="noopener noreferrer" className={button('outlineLight')}>
            <MessageCircle aria-hidden="true" className="size-[18px]" />Falar no WhatsApp
          </a>
        </div>
      </div>
    </section>
  );
}

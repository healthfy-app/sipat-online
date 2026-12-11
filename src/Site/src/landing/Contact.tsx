import { Mail, MessageCircle, type LucideIcon } from 'lucide-react';
import { container } from '../components/ui';
import { contactEmail, mailTo, whatsapp, whatsappNumber } from '../lib/contact';
import { Reveal } from '../lib/motion';

/** "Precisa de mais informações?": the WhatsApp and the e-mail of SIPAT Online, right below the banner, as Rafael Palma drew it (10/12/2026). */
export function Contact() {
  return (
    <section id="contato" aria-labelledby="contato-titulo" className="scroll-mt-24 bg-surface pb-24 lg:pb-32">
      <div className={container}>
        <Reveal className="flex flex-col gap-6 rounded-[28px] bg-mint-50 p-6 ring-1 ring-mint-100 sm:p-10 lg:flex-row lg:items-center lg:justify-between">
          <div className="flex flex-col gap-1.5">
            <h2 id="contato-titulo" className="font-display text-[clamp(1.625rem,3vw,2.25rem)] font-extrabold leading-tight tracking-[-0.02em] text-balance">Precisa de mais informações?</h2>
            <p className="text-lg text-muted">Fale com a gente.</p>
          </div>
          <div className="flex flex-col gap-3 sm:flex-row">
            <Channel href={whatsapp()} icon={MessageCircle} label="WhatsApp" value={whatsappNumber} external />
            <Channel href={mailTo()} icon={Mail} label="E-mail" value={contactEmail} />
          </div>
        </Reveal>
      </div>
    </section>
  );
}

function Channel({ href, icon: Icon, label, value, external = false }: { href: string; icon: LucideIcon; label: string; value: string; external?: boolean }) {
  return (
    <a href={href} {...(external ? { target: '_blank', rel: 'noopener noreferrer' } : {})}
      className="flex min-w-0 items-center gap-3 rounded-[20px] bg-surface p-3.5 pr-5 ring-1 ring-hairline transition-[scale,box-shadow] duration-150 hover:ring-brand/40 active:scale-[0.98] focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-brand">
      <span className="grid size-11 shrink-0 place-items-center rounded-2xl bg-mint-100 text-brand"><Icon aria-hidden="true" className="size-5" /></span>
      <span className="flex min-w-0 flex-col">
        <span className="text-[13px] font-bold text-muted">{label}</span>
        <span className="text-[15px] font-extrabold text-ink [overflow-wrap:anywhere] sm:text-base">{value}</span>
      </span>
    </a>
  );
}

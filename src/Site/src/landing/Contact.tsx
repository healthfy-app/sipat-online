import { Clock, Mail, MessageCircle, Phone, type LucideIcon } from 'lucide-react';
import { container } from '../components/ui';
import { cn } from '../lib/cn';
import { contactEmail, mailTo, phone, phoneNumber, serviceHours, whatsapp, whatsappNumber } from '../lib/contact';
import { Reveal } from '../lib/motion';

/**
 * "Precisa de mais informações?": the WhatsApp, the phone and the e-mail of SIPAT Online, right below the banner, as
 * Rafael Palma drew it (10/12/2026), with what the contact block of the old site said: the hours someone answers, and
 * that a SIPAT can be made to measure, with actions in person, gifts and a consultant's visit.
 */
export function Contact() {
  return (
    <section id="contato" aria-labelledby="contato-titulo" className="scroll-mt-24 bg-surface pb-24 lg:pb-32">
      <div className={container}>
        <Reveal className="grid gap-8 rounded-[28px] bg-mint-50 p-5 ring-1 ring-mint-100 sm:p-10 lg:grid-cols-[minmax(0,1fr)_minmax(0,480px)] lg:items-center lg:gap-12">
          <div className="flex flex-col gap-4">
            <h2 id="contato-titulo" className="font-display text-[clamp(1.625rem,3vw,2.25rem)] font-extrabold leading-tight tracking-[-0.02em] text-balance">Precisa de mais informações?</h2>
            <p className="max-w-[540px] text-lg leading-relaxed text-pretty text-muted">Fale com a gente. Também personalizamos a sua SIPAT com ações presenciais, brindes personalizados ou a visita de um dos nossos consultores.</p>
            <p className="flex items-start gap-2.5 text-[15px] font-semibold leading-relaxed text-ink-soft">
              <Clock aria-hidden="true" className="mt-[3px] size-[18px] shrink-0 text-brand" /><span className="text-pretty">{serviceHours}</span>
            </p>
          </div>
          <div className="grid gap-3 sm:grid-cols-2">
            <Channel href={whatsapp()} icon={MessageCircle} label="WhatsApp" value={whatsappNumber} external />
            <Channel href={phone} icon={Phone} label="Ligação" value={phoneNumber} />
            <Channel href={mailTo()} icon={Mail} label="E-mail" value={contactEmail} className="sm:col-span-2" />
          </div>
        </Reveal>
      </div>
    </section>
  );
}

function Channel({ href, icon: Icon, label, value, external = false, className }: { href: string; icon: LucideIcon; label: string; value: string; external?: boolean; className?: string }) {
  return (
    <a href={href} {...(external ? { target: '_blank', rel: 'noopener noreferrer' } : {})}
      className={cn('flex min-w-0 items-center gap-3 rounded-[20px] bg-surface p-3.5 pr-4 ring-1 ring-hairline transition-[scale,box-shadow] duration-150 hover:ring-brand/40 active:scale-[0.98] focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-brand', className)}>
      <span className="grid size-11 shrink-0 place-items-center rounded-2xl bg-mint-100 text-brand"><Icon aria-hidden="true" className="size-5" /></span>
      <span className="flex min-w-0 flex-col">
        <span className="text-[13px] font-bold text-muted">{label}</span>
        <span className="text-sm font-extrabold text-ink [overflow-wrap:anywhere] min-[400px]:text-[15px] sm:text-base">{value}</span>
      </span>
    </a>
  );
}

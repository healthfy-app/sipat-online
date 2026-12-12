import { Check, Copy, Mail, MessageCircle } from 'lucide-react';
import { useEffect, useState } from 'react';
import { SiteFooter } from '../components/SiteFooter';
import { SiteHeader } from '../components/SiteHeader';
import { button, container, display, eyebrow, lead } from '../components/ui';
import { cn } from '../lib/cn';
import { company } from '../lib/company';
import { contactEmail, mailTo, whatsapp, whatsappNumber } from '../lib/contact';

const rows: [string, string][] = [
  ['Razão social', company.legalName],
  ['CNPJ', company.cnpj],
  ['Inscrição municipal', company.cityRegistration],
  ['Inscrição estadual', 'Não se aplica'],
  ['Endereço', company.address],
  ['E-mail', contactEmail],
  ['WhatsApp', whatsappNumber],
  ['Encarregado de dados (LGPD)', company.privacyOfficer],
];

/**
 * "Dados cadastrais", which Rafael Palma asked for (RAFA-0003): large companies register a supplier before they buy. The
 * bank account is not here: it goes by e-mail to whoever is buying, since a published one invites forged invoices.
 */
export default function CompanyPage() {
  useEffect(() => {
    const before = document.title;
    document.title = 'Dados cadastrais · SIPAT Online';
    return () => { document.title = before; };
  }, []);
  return (
    <>
      <a href="#conteudo" className="sr-only z-50 rounded-xl bg-signal px-4 py-3 font-bold text-forest-900 focus:not-sr-only focus:fixed focus:top-3 focus:left-3">Pular para o conteúdo</a>
      <SiteHeader />
      <main id="conteudo" className={cn(container, 'py-16 lg:py-24')}>
        <div className="flex max-w-[760px] flex-col gap-5">
          <p className={eyebrow}>Para o setor de compras</p>
          <h1 className={display}>Dados cadastrais</h1>
          <p className={lead}>O que a sua empresa precisa para cadastrar a SIPAT Online como fornecedora.</p>
          <dl className="mt-4 divide-y divide-hairline rounded-[28px] bg-surface px-6 ring-1 ring-hairline sm:px-8">
            {rows.map(([label, value]) => (
              <div key={label} className="flex flex-col gap-1 py-4 sm:flex-row sm:gap-6">
                <dt className="shrink-0 text-[15px] font-semibold text-muted sm:w-52">{label}</dt>
                <dd className="min-w-0 font-bold text-ink [overflow-wrap:anywhere]">{value}</dd>
              </div>
            ))}
          </dl>
          <CopyAll />
          <div className="mt-8 flex flex-col gap-4 rounded-[28px] bg-mint-50 p-6 ring-1 ring-mint-100 sm:p-8">
            <h2 className="font-display text-2xl font-extrabold leading-tight tracking-[-0.02em]">Precisa de mais algum documento?</h2>
            <p className="leading-relaxed text-ink-soft">Dados bancários, certidões e formulários de fornecedor: peça por e-mail ou WhatsApp. Antes de pagar, confira se o favorecido é {company.legalName}, com o CNPJ acima.</p>
            <div className="flex flex-wrap gap-3">
              <a href={mailTo('Cadastro de fornecedor: SIPAT Online')} className={button('dark')}><Mail aria-hidden="true" className="size-[18px]" />Pedir por e-mail</a>
              <a href={whatsapp('Oi, preciso de documentos para cadastrar a SIPAT Online como fornecedora.')} target="_blank" rel="noopener noreferrer" className={button('outline')}>
                <MessageCircle aria-hidden="true" className="size-[18px]" />Falar no WhatsApp
              </a>
            </div>
          </div>
        </div>
      </main>
      <SiteFooter />
    </>
  );
}

/** Copies every row as text, for the supplier form of the company that buys. */
function CopyAll() {
  const [result, setResult] = useState<'copied' | 'failed' | null>(null);
  const copy = () => navigator.clipboard.writeText(rows.map(([label, value]) => `${label}: ${value}`).join('\n'))
    .then(() => setResult('copied'), () => setResult('failed'));
  return (
    <div className="flex flex-wrap items-center gap-4">
      <button type="button" onClick={() => void copy()} className={button('outline', 'sm')}>
        {result === 'copied' ? <Check aria-hidden="true" className="size-[18px]" /> : <Copy aria-hidden="true" className="size-[18px]" />}Copiar os dados
      </button>
      <p role="status" className="text-sm font-semibold text-muted">
        {result === 'copied' && 'Dados copiados.'}
        {result === 'failed' && 'O navegador não deixou copiar. Selecione o texto acima.'}
      </p>
    </div>
  );
}

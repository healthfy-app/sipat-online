import { Info, ShieldCheck } from 'lucide-react';
import { Link } from 'react-router-dom';
import { Logo } from '../components/Logo';
import { ThemeToggle } from '../components/ThemeToggle';
import { whatsapp } from '../lib/contact';

/** The top of the purchase and of the order: the way home, the help and, in the gateway's test environment, the warning. */
export function CheckoutHeader({ test }: { test: boolean }) {
  return (
    <>
      <header className="border-b border-hairline bg-surface">
        <div className="mx-auto flex max-w-[1180px] flex-wrap items-center gap-x-5 gap-y-2 px-5 py-3.5 sm:px-8">
          <Link to="/" aria-label="SIPAT Online, voltar para o início"
            className="mr-auto rounded-xl focus-visible:outline-2 focus-visible:outline-offset-4 focus-visible:outline-brand"><Logo /></Link>
          <span className="inline-flex items-center gap-2 text-sm font-bold text-brand"><ShieldCheck aria-hidden="true" className="size-[18px]" />Compra segura</span>
          <a href={whatsapp('Oi, preciso de ajuda para contratar a SIPAT Online.')} target="_blank" rel="noopener noreferrer" className="text-sm font-bold text-brand underline-offset-4 hover:underline">Ajuda no WhatsApp</a>
          <ThemeToggle className="size-10" />
        </div>
      </header>
      {test && (
        <div className="bg-signal-soft text-signal-ink">
          <p className="mx-auto flex max-w-[1180px] items-center gap-2 px-5 py-2.5 text-sm font-semibold sm:px-8">
            <Info aria-hidden="true" className="size-4 shrink-0" />Ambiente de teste: nenhum dinheiro de verdade é cobrado.
          </p>
        </div>
      )}
    </>
  );
}

import { Info, ShieldCheck } from 'lucide-react';
import type { ReactNode } from 'react';
import { ThemeToggle } from '../components/ThemeToggle';
import { whatsapp } from '../lib/contact';

/** How the logo, which is the way home, shows that the keyboard is on it. */
export const homeLink = 'mr-auto rounded-xl focus-visible:outline-2 focus-visible:outline-offset-4 focus-visible:outline-brand';

/**
 * The top of the purchase, of the order and of the card: the way home, the help and, in the gateway's test environment,
 * the warning. The way home comes from the page: a link of the app, or a plain one where there is no app.
 */
export function PurchaseBar({ home, test }: { home: ReactNode; test: boolean }) {
  return (
    <>
      <header className="border-b border-hairline bg-surface">
        <div className="mx-auto flex max-w-[1180px] flex-wrap items-center gap-x-5 gap-y-2 px-5 py-3.5 sm:px-8">
          {home}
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

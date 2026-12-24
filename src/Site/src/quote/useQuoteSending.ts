import { useRef, useState } from 'react';
import { save } from './deliver';
import { fileName, type Quote } from './quote';
import { register } from './register';

export type Result = 'saved' | 'mail' | 'held' | 'unsent' | 'failed' | null;

/** The drawing of the PDF and jsPDF load apart from the page, when a dialog opens. */
export const pdf = () => import('./pdf');

/** The two ways a quote leaves the dialog, as a download or by e-mail, and how that went. */
export function useQuoteSending(from: 'planos' | 'compra') {
  const [busy, setBusy] = useState<'pdf' | 'mail' | null>(null);
  const [result, setResult] = useState<Result>(null);
  // the address the e-mail goes to, which the confirmation names so that a typo is seen. It is kept from the click: the
  // field is still open while the request is on its way, and may say something else when the answer comes
  const [sentTo, setSentTo] = useState('');
  // why the server did not take the e-mail, when it says
  const [whyUnsent, setWhyUnsent] = useState<string>();
  // the quote whose e-mail did not leave: its PDF is offered without telling SIPAT Online of it a second time
  const held = useRef<Quote | null>(null);

  const download = async (quote: Quote) => {
    const { quotePdf } = await pdf();
    save(new File([await quotePdf(quote)], fileName(quote), { type: 'application/pdf' }));
    setResult('saved');
  };

  const run = async (how: 'pdf' | 'mail', quote: Quote) => {
    setBusy(how);
    setResult(null);
    setSentTo(quote.client.email.trim());
    const registered = register(quote, how === 'pdf' ? 'pdf' : 'email', from);
    try {
      if (how === 'mail') {
        // the platform draws the PDF and sends it: the buyer is told only once it took the request
        const { ok, held: kept, detail } = await registered;
        setWhyUnsent(detail);
        held.current = quote;
        setResult(!ok ? 'unsent' : kept ? 'held' : 'mail');
        return;
      }
      await download(quote);
    } catch {
      setResult('failed');
    } finally {
      setBusy(null);
    }
  };

  return {
    busy, result, sentTo, whyUnsent, run,
    forget: () => setResult(null),
    downloadHeld: () => { if (held.current) download(held.current).catch(() => setResult('failed')); },
  };
}

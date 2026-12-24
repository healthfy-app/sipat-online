import { cn } from '../lib/cn';
import { whatsapp } from '../lib/contact';
import type { Result } from './useQuoteSending';

/** The line under the buttons: what an e-mail will bring, and then how the download or the sending went. */
export function QuoteOutcome({ result, whyUnsent, sentTo, onDownloadHeld }: {
  result: Result;
  whyUnsent: string | undefined;
  sentTo: string;
  /** The PDF of the quote whose e-mail did not leave. */
  onDownloadHeld: () => void;
}) {
  return (
    <p role="status" className={cn('text-sm leading-relaxed', result === 'failed' || result === 'unsent' || result === 'held' ? 'font-semibold text-danger' : result ? 'font-semibold text-leaf' : 'text-muted')}>
      {result === 'failed'
        ? <>Não deu para gerar o PDF agora. Tente de novo ou <a href={whatsapp('Oi, quero um orçamento da SIPAT Online.')} target="_blank" rel="noopener noreferrer" className="underline underline-offset-4">fale com a gente no WhatsApp</a>.</>
        : result === 'unsent' ? whyUnsent ?? 'Não deu para enviar o e-mail agora. Tente de novo daqui a pouco, ou baixe o PDF.'
        : result === 'held' ? <>Recebemos o seu pedido, mas o e-mail não saiu agora. <button type="button" onClick={onDownloadHeld} className="cursor-pointer underline underline-offset-4">Baixar o PDF</button></>
        : result === 'mail' ? <>Pronto: o orçamento, com o PDF em anexo, vai para <span className="break-words">{sentTo}</span> e chega em instantes.</>
        : result === 'saved' ? 'Pronto: o PDF está nos seus downloads.'
        : 'Por e-mail, o PDF chega em anexo no endereço acima, pronto para encaminhar a quem aprova a compra.'}
    </p>
  );
}

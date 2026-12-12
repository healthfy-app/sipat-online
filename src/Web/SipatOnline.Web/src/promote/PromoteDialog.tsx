import { Check, Copy, Download, Printer, QrCode, Share2 } from 'lucide-react';
import { useEffect, useState } from 'react';
import { Button } from '@/components/ui/button';
import { Dialog, DialogActions } from '@/components/ui/dialog';
import { Field } from '@/components/ui/field';
import { Input } from '@/components/ui/input';
import { saveFile } from '@/lib/saveFile';
import { cn } from '@/lib/utils';
import { floor } from '@/signup/formPieces';
import { cardFileName, drawPromoteCard, printCard, type PromotedCompany } from './promoteCard';

const say = (failed: unknown) => (failed instanceof Error && failed.message ? failed.message : 'Não foi possível concluir. Tente de novo.');

/**
 * The button that hands out the company's address: a QR Code on the poster of the company, to send on the phone, show
 * on a screen or print for the wall. `load` says whose company it is when it is opened.
 */
export function PromoteButton({ load, className }: { load: () => Promise<PromotedCompany>; className?: string }) {
  const [open, setOpen] = useState(false);
  return <>
    <button className={cn('group relative isolate mt-3 flex w-full shrink-0 cursor-pointer items-center gap-3 overflow-hidden rounded-xl border-0 bg-forest px-3 py-2.5 text-left text-white',
      'transition-transform duration-150 active:scale-[0.98] focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-signal', className)}
      onClick={() => setOpen(true)} type="button">
      {floor}
      <span aria-hidden="true" className="grid size-10 shrink-0 place-items-center rounded-lg border-2 border-signal bg-white text-forest-deep transition-transform duration-200 group-hover:scale-105">
        <QrCode className="size-5.5" />
      </span>
      <span className="grid min-w-0 gap-0.5">
        <strong className="text-sm leading-tight font-semibold">Divulgar a plataforma</strong>
        <span className="text-xs leading-tight text-white/75">QR Code e cartaz da empresa</span>
      </span>
    </button>
    {open && <PromoteDialog load={load} onClose={() => setOpen(false)} />}
  </>;
}

/** The poster as it is sent, and the ways to send it. */
function PromoteDialog({ load, onClose }: { load: () => Promise<PromotedCompany>; onClose: () => void }) {
  // the company as it was when the window opened: the menu around it draws again often, with a new `load` each time
  const [loader] = useState(() => load);
  const [company, setCompany] = useState<PromotedCompany | null>(null);
  const [card, setCard] = useState<{ picture: Blob; shown: string; file: File; shares: boolean } | null>(null);
  const [error, setError] = useState('');
  const [copied, setCopied] = useState(false);

  useEffect(() => {
    let current = true;
    let shown = '';
    (async () => {
      const found = await loader();
      if (!current) return;
      setCompany(found);
      const picture = await drawPromoteCard(found);
      if (!current) return;
      shown = URL.createObjectURL(picture);
      const file = new File([picture], cardFileName(found.name), { type: 'image/png' });
      // the phone's own "share" (WhatsApp, e-mail...) takes the picture itself; where there is none, it is downloaded
      const shares = typeof navigator.canShare === 'function' && navigator.canShare({ files: [file] });
      setCard({ picture, shown, file, shares });
    })().catch((failed: unknown) => { if (current) setError(say(failed)); });
    return () => { current = false; if (shown) URL.revokeObjectURL(shown); };
  }, [loader]);

  // the work starts inside the tap itself: the phone shares and copies only on a person's touch
  const attempt = (work: () => Promise<void> | void) => {
    setError('');
    const fail = (failed: unknown) => {
      // closing the phone's share sheet is not a failure
      if (failed instanceof DOMException && failed.name === 'AbortError') return;
      setError(say(failed));
    };
    try { Promise.resolve(work()).catch(fail); } catch (failed) { fail(failed); }
  };
  const copy = () => attempt(async () => {
    if (!company) return;
    await navigator.clipboard.writeText(company.address);
    setCopied(true);
    window.setTimeout(() => setCopied(false), 1800);
  });

  return <Dialog description="O QR Code leva ao endereço da empresa, onde cada pessoa entra com o seu login. Mande no WhatsApp, ponha na TV ou imprima para o mural."
    onClose={onClose} size="lg" title="Divulgar a plataforma">
    <div className="grid gap-5 sm:grid-cols-[minmax(0,16rem)_minmax(0,1fr)]">
      <div className="mx-auto w-full max-w-60 sm:max-w-none">
        {card
          ? <img alt={`Cartaz com o QR Code de ${company?.name ?? 'a empresa'}`} className="block aspect-[1080/1527] w-full rounded-xl bg-forest shadow-card motion-safe:animate-arrive" src={card.shown} />
          : <div aria-live="polite" className="relative isolate grid aspect-[1080/1527] w-full place-items-center overflow-hidden rounded-xl bg-forest px-4 text-center text-sm font-medium text-white/80">
            {floor}{error ? 'O cartaz não foi gerado.' : 'Gerando o cartaz…'}
          </div>}
      </div>
      <div className="grid content-start gap-4">
        <Field htmlFor="promote-address" label="Endereço da empresa">
          <div className="flex gap-2">
            <Input id="promote-address" onFocus={event => event.target.select()} readOnly value={company?.address ?? ''} />
            <Button disabled={!company} onClick={copy} variant="outline">{copied ? <><Check aria-hidden="true" />Copiado</> : <><Copy aria-hidden="true" />Copiar</>}</Button>
          </div>
        </Field>
        <div className="grid gap-2 min-[420px]:grid-cols-2">
          {card?.shares && <Button className="min-[420px]:col-span-2" onClick={() => attempt(() => navigator.share({ files: [card.file], title: `Treinamentos da ${company?.name ?? 'empresa'}` }))}>
            <Share2 aria-hidden="true" />Compartilhar
          </Button>}
          <Button disabled={!card} onClick={() => attempt(() => { if (card) saveFile(card.picture, card.file.name); })} variant={card?.shares ? 'outline' : 'default'}>
            <Download aria-hidden="true" />Baixar imagem
          </Button>
          <Button disabled={!card} onClick={() => attempt(() => (card && company ? printCard(card.picture, company.name) : undefined))} variant="outline">
            <Printer aria-hidden="true" />Imprimir cartaz
          </Button>
        </div>
        <p className="m-0 text-[0.8125rem] leading-snug text-muted-foreground">A imagem tem a medida de uma folha A4: fica nítida no celular e no papel.</p>
        {error && <p className="m-0 rounded-md bg-destructive-soft px-3 py-2 text-sm font-medium text-destructive" role="alert">{error}</p>}
      </div>
    </div>
    <DialogActions className="mt-5"><Button onClick={onClose} variant="outline">Fechar</Button></DialogActions>
  </Dialog>;
}

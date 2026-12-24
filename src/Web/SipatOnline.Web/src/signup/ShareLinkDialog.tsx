import { Check, Copy, Download, KeyRound, Pencil, Printer } from 'lucide-react';
import { useState } from 'react';
import type { SignupLink } from '@/api';
import { Button } from '@/components/ui/button';
import { Dialog, DialogActions } from '@/components/ui/dialog';
import { Field } from '@/components/ui/field';
import { Input } from '@/components/ui/input';
import { floor } from './formPieces';
import Code from './LinkCode';
import { posterPage, printPage, saveQrPicture } from './poster';
import { isWholeKey, KEY_MAX, KEY_MIN, writtenKey } from './signupKey';
import { say } from './signupText';

/** The link to hand out: the address, the QR code to show on a screen or send, and the poster for the wall. */
export default function ShareDialog({ link, address, origin, company, logo, color, atLogin, onClose, onKey }: {
  link: SignupLink; address: string; origin: string; company: string; logo: string | null; color: string | null;
  /** The page of the address takes who has no key, and the key is typed one touch further; null for who does not know whether it does. */
  atLogin: boolean | null; onClose: () => void;
  /** Gives the link the key written, or a drawn one without it; fails with why it cannot be that one. */
  onKey: (key?: string) => Promise<void>;
}) {
  const [copied, setCopied] = useState(false);
  const [error, setError] = useState('');
  // the key being written; null while it is only shown
  const [draft, setDraft] = useState<string | null>(null);
  const [saving, setSaving] = useState(false);
  const [keyError, setKeyError] = useState('');
  const [saved, setSaved] = useState(false);
  const saveKey = async (key?: string) => {
    const written = key?.replace(/-$/, '');
    if (written !== undefined && !isWholeKey(written)) { setKeyError(`Use de ${KEY_MIN} a ${KEY_MAX} letras e números.`); return; }
    setSaving(true); setKeyError('');
    try {
      await onKey(written);
      setDraft(null); setSaved(true); window.setTimeout(() => setSaved(false), 2400);
    } catch (failed) { setKeyError(say(failed)); } finally { setSaving(false); }
  };
  const short = origin.replace(/^https?:\/\//, '');
  const attempt = (work: () => Promise<void>) => { setError(''); work().catch((failed: unknown) => setError(say(failed))); };
  return <Dialog description="Mande o link, mostre o QR Code ou imprima o cartaz. Ter o link não dá entrada: ele só deixa pedir o cadastro." onClose={onClose} size="lg" title={link.name}>
    <div className="grid gap-5 sm:grid-cols-[15rem_minmax(0,1fr)]">
      <div className="relative isolate mx-auto grid w-full max-w-72 place-items-center self-start overflow-hidden rounded-2xl bg-forest p-5 text-white sm:max-w-none">
        {floor}
        <Code address={address} className="w-full rounded-xl border-4 border-signal" label="QR Code do link" />
        <span className="mt-3 text-center text-sm leading-snug font-medium">Aponte a câmera do celular</span>
      </div>
      <div className="grid content-start gap-4">
        <Field htmlFor="signup-address" label="Link">
          <div className="flex gap-2">
            <Input id="signup-address" onFocus={event => event.target.select()} readOnly value={address} />
            <Button data-autofocus onClick={() => attempt(async () => { await navigator.clipboard.writeText(address); setCopied(true); window.setTimeout(() => setCopied(false), 1800); })}>
              {copied ? <><Check aria-hidden="true" />Copiado</> : <><Copy aria-hidden="true" />Copiar</>}
            </Button>
          </div>
        </Field>
        {draft === null ? <div className="grid gap-1.5">
          <div className="flex items-center justify-between gap-2">
            <span className="text-[0.8125rem] font-semibold">Chave de acesso</span>
            {saved ? <span className="inline-flex items-center gap-1 text-[0.8125rem] font-medium text-success" role="status"><Check aria-hidden="true" className="size-3.5" />Chave salva</span>
              : <Button className="-my-1 h-7 px-2" onClick={() => { setDraft(link.key ?? ''); setKeyError(''); }} size="sm" variant="ghost"><Pencil aria-hidden="true" />Editar</Button>}
          </div>
          <span className="rounded-md bg-muted px-3 py-2.5 text-center font-mono text-lg font-medium tracking-[0.06em] break-all select-all">{link.key}</span>
          <span className="text-xs text-muted-foreground">Quem não tem o link abre {short}/cadastro{atLogin ? ', toca em “Tenho uma chave”' : atLogin === null ? ' (e toca em “Tenho uma chave”, se aparecer)' : ''} e digita a chave.</span>
        </div>
          : <form className="grid gap-2 rounded-lg border border-border p-3" noValidate onSubmit={event => { event.preventDefault(); void saveKey(draft); }}>
            <label className="text-[0.8125rem] font-semibold" htmlFor="signup-key">Nova chave de acesso</label>
            <Input aria-describedby="signup-key-hint" aria-invalid={keyError ? true : undefined} autoCapitalize="characters" autoComplete="off" autoCorrect="off" autoFocus
              className="text-center font-mono text-lg tracking-[0.06em] uppercase" disabled={saving} id="signup-key" maxLength={40}
              onChange={event => { setDraft(writtenKey(event.target.value)); setKeyError(''); }} onKeyDown={event => { if (event.key === 'Escape') { event.stopPropagation(); setDraft(null); } }}
              placeholder="Ex.: SEGURANCA2026" spellCheck={false} value={draft} />
            {keyError ? <p className="m-0 text-xs font-medium text-destructive" role="alert">{keyError}</p>
              : <p className="m-0 text-xs text-muted-foreground" id="signup-key-hint">{`De ${KEY_MIN} a ${KEY_MAX} letras e números, fácil de falar e de digitar.`} Ao salvar, o link, o QR Code e o cartaz antigos param de funcionar.</p>}
            <div className="flex flex-wrap gap-2">
              <Button disabled={saving || draft.replace(/-/g, '') === (link.key ?? '').replace(/-/g, '')} size="sm" type="submit"><Check aria-hidden="true" />{saving ? 'Salvando…' : 'Salvar chave'}</Button>
              <Button disabled={saving} onClick={() => void saveKey()} size="sm" type="button" variant="outline"><KeyRound aria-hidden="true" />Gerar uma aleatória</Button>
              <Button disabled={saving} onClick={() => setDraft(null)} size="sm" type="button" variant="ghost">Cancelar</Button>
            </div>
          </form>}
        {error && <p className="m-0 rounded-md bg-destructive-soft px-3 py-2 text-sm font-medium text-destructive" role="alert">{error}</p>}
        <div className="flex flex-wrap gap-2">
          <Button onClick={() => attempt(() => printPage(posterPage({
            company, color, logo: logo ? new URL(logo, window.location.href).href : null, name: link.name, address, shownAddress: `${short}/cadastro`, shownKey: link.key ?? '', picture: link.picture !== 'none',
          })))} variant="outline"><Printer aria-hidden="true" />Imprimir cartaz</Button>
          <Button onClick={() => attempt(() => saveQrPicture(address, `cadastro-${link.name.normalize('NFD').replace(/[^\w]+/g, '-').toLowerCase()}.png`))} variant="outline"><Download aria-hidden="true" />Baixar QR Code</Button>
        </div>
      </div>
    </div>
    <DialogActions className="mt-5"><Button onClick={onClose} variant="outline">Fechar</Button></DialogActions>
  </Dialog>;
}

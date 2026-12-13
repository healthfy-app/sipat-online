import { Mail, MessageCircle } from 'lucide-react';
import { useEffect, useState, type FormEvent } from 'react';
import { previewCompanyLetter, sendCompanyLetter, type CompanyLetterDraft, type LastLetter, type LetterChannel, type MailLook } from '@/api';
import { Button } from '@/components/ui/button';
import { Dialog, DialogActions } from '@/components/ui/dialog';
import { Field } from '@/components/ui/field';
import { Input, Textarea } from '@/components/ui/input';
import { getErrorMessage } from '@/courseEditor/courseFormat';
import { cn } from '@/lib/utils';
import { when } from '../format';
import { bestPhone, contactsOf, whatsappNumber } from './contacts';
import { firstWords } from './firstWords';

/** Who is written to: a client, or a company the operation wants as one. */
export interface LetterTarget { id: string; name: string; isClient: boolean; contact: string | null }

const group = 'flex w-fit rounded-md bg-muted p-0.5';
const choice = 'inline-flex cursor-pointer items-center gap-1.5 rounded-[5px] border-0 bg-transparent px-3 py-1.5 text-[0.8125rem] font-medium text-muted-foreground transition-colors duration-150 hover:text-foreground';
const on = 'bg-card text-foreground shadow-card';
const channels = [{ key: 'email', label: 'E-mail', icon: Mail }, { key: 'whatsapp', label: 'WhatsApp', icon: MessageCircle }] as const;
const looks = [{ key: 'gray', label: 'Cinza', color: 'bg-[#e6eae8]' }, { key: 'forest', label: 'Verde-escuro', color: 'bg-[#0b241f]' }] as const;
const typing = 450;

/**
 * The operation writes to one company, by e-mail or by WhatsApp, with the first words already there to be changed. The
 * e-mail is seen before it leaves, drawn by the server that sends it. WhatsApp opens in its own window with the text
 * ready, and the operator sends it there.
 */
export function LetterDialog({ target, last, chatAddress, onClose, onSent }: { target: LetterTarget; last?: LastLetter; chatAddress: string; onClose: () => void; onSent: (letter: LastLetter) => void }) {
  const { emails, phones } = contactsOf(target.contact);
  const words = firstWords(target);
  const [channel, setChannel] = useState<LetterChannel>(emails.length === 0 && phones.length > 0 ? 'whatsapp' : 'email');
  const [email, setEmail] = useState(emails[0] ?? '');
  const [phone, setPhone] = useState(bestPhone(phones));
  const [subject, setSubject] = useState(words.subject);
  const [mail, setMail] = useState(words.email);
  const [chat, setChat] = useState(words.whatsapp);
  const [look, setLook] = useState<MailLook>('gray');
  const [page, setPage] = useState('');
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState('');
  const byEmail = channel === 'email';
  const number = whatsappNumber(phone);
  const ready = byEmail ? /^\S+@\S+\.\S+$/.test(email.trim()) && subject.trim() !== '' && mail.trim() !== '' : number !== null && chat.trim() !== '';
  const draft: CompanyLetterDraft = {
    companyId: target.id, companyName: target.name, isClient: target.isClient, channel,
    to: byEmail ? email.trim() : number ?? '', subject: byEmail ? subject.trim() : '', text: (byEmail ? mail : chat).trim(), look,
  };

  // the preview is the same whoever it goes to, so it does not wait for the address to be typed
  useEffect(() => {
    if (!byEmail || subject.trim() === '' || mail.trim() === '') return;
    let current = true;
    const timer = window.setTimeout(() => {
      previewCompanyLetter({ companyId: target.id, companyName: target.name, isClient: target.isClient, channel: 'email', to: 'previa@sipatonline.com', subject, text: mail, look })
        .then(({ html }) => { if (current) setPage(html); }, (failure: unknown) => { if (current) setError(getErrorMessage(failure)); });
    }, typing);
    return () => { current = false; window.clearTimeout(timer); };
  }, [byEmail, subject, mail, look, target]);

  async function submit(event: FormEvent) {
    event.preventDefault();
    if (!ready || busy) return;
    // opened in the click itself: a window opened after an answer is taken for a pop-up
    if (!byEmail) window.open(`${chatAddress}/${number}?text=${encodeURIComponent(draft.text)}`, '_blank', 'noopener');
    setBusy(true); setError('');
    try {
      onSent(await sendCompanyLetter(draft));
    } catch (failure) {
      setError(getErrorMessage(failure));
      setBusy(false);
    }
  }

  return <Dialog busy={busy} className={cn(byEmail && 'w-[min(64rem,calc(100vw-2rem))]')} onClose={onClose} title={`Escrever para a ${target.name}`}
    description={last ? `Última mensagem: ${last.channel === 'email' ? 'e-mail' : 'WhatsApp'} em ${when.format(new Date(last.writtenAt))}, para ${last.to}.` : 'Ninguém escreveu para esta empresa por aqui ainda.'}>
    <form className="grid gap-4" noValidate onSubmit={event => void submit(event)}>
      {error && <p className="m-0 rounded-md bg-destructive-soft px-3 py-2 text-sm font-medium text-destructive" role="alert">{error}</p>}
      <div aria-label="Por onde" className={group} role="group">
        {channels.map(({ key, label, icon: Icon }) => <button aria-pressed={channel === key} className={cn(choice, channel === key && on)} key={key} onClick={() => { setChannel(key); setError(''); }} type="button"><Icon aria-hidden="true" className="size-4" />{label}</button>)}
      </div>
      {byEmail
        ? <div className="grid gap-4 lg:grid-cols-[minmax(0,1fr)_minmax(0,1.25fr)]">
          <div className="grid content-start gap-4">
            <Field htmlFor="letter-email" label="Para">
              <Input autoComplete="off" id="letter-email" maxLength={200} onChange={event => setEmail(event.target.value)} placeholder="contato@empresa.com.br" type="email" value={email} />
            </Field>
            <Field htmlFor="letter-subject" label="Assunto">
              <Input autoComplete="off" id="letter-subject" maxLength={150} onChange={event => setSubject(event.target.value)} value={subject} />
            </Field>
            <Field hint={target.isClient ? undefined : 'O botão do site e o “Como funciona” entram sozinhos, embaixo do seu texto.'} htmlFor="letter-mail" label="Mensagem">
              <Textarea id="letter-mail" maxLength={4000} onChange={event => setMail(event.target.value)} rows={10} value={mail} />
            </Field>
          </div>
          <div className="grid min-w-0 content-start gap-1.5">
            <div className="flex flex-wrap items-center justify-between gap-2">
              <span className="text-sm font-medium">Como vai chegar</span>
              <div aria-label="Visual do e-mail" className={group} role="group">
                {looks.map(({ key, label, color }) => <button aria-pressed={look === key} className={cn(choice, 'py-1', look === key && on)} key={key} onClick={() => setLook(key)} type="button"><span aria-hidden="true" className={cn('size-3 rounded-full border border-border', color)} />{label}</button>)}
              </div>
            </div>
            {/* the page has no script to run and gets no right to: it is only looked at */}
            <iframe className="h-[min(34rem,60vh)] w-full rounded-lg border border-border bg-white" sandbox="" srcDoc={page} title="Prévia do e-mail" />
          </div>
        </div>
        : <>
          <Field hint="Com o DDD. Telefone fixo só funciona se a empresa usar WhatsApp nele." htmlFor="letter-phone" label="Número">
            <Input autoComplete="off" id="letter-phone" inputMode="tel" maxLength={20} onChange={event => setPhone(event.target.value)} placeholder="(19) 99999-0000" value={phone} />
          </Field>
          <Field hint="O WhatsApp abre com este texto pronto; é só apertar enviar lá." htmlFor="letter-chat" label="Mensagem">
            <Textarea id="letter-chat" maxLength={1500} onChange={event => setChat(event.target.value)} rows={8} value={chat} />
          </Field>
        </>}
      <DialogActions>
        <Button disabled={busy} onClick={onClose} type="button" variant="outline">Cancelar</Button>
        <Button disabled={busy || !ready} type="submit">{busy ? 'Enviando...' : byEmail ? 'Enviar e-mail' : 'Abrir no WhatsApp'}</Button>
      </DialogActions>
    </form>
  </Dialog>;
}

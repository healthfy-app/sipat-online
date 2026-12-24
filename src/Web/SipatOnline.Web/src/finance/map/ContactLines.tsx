import { Mail, MapPin, Phone, Send } from 'lucide-react';
import type { LastLetter } from '@/api';
import { Button } from '@/components/ui/button';
import { contactsOf, digitsOf } from './contacts';
import { brasiliaMoment } from '@/lib/format';

const link = 'inline-flex w-fit max-w-full items-center gap-1.5 text-sm font-medium text-primary underline-offset-2 hover:underline';

/** How to reach a company of the map, where it is, and the way to write to it; beside it, when the operation last did. */
export function ContactLines({ name, contact, address, last, onWrite }: { name: string; contact?: string | null; address?: string | null; last?: LastLetter; onWrite: () => void }) {
  const { emails, phones } = contactsOf(contact);
  return <div className="grid min-w-0 gap-1">
    {emails.map(email => <a className={link} href={`mailto:${email}`} key={email}><Mail aria-hidden="true" className="size-3.5 shrink-0" /><span className="truncate">{email}</span></a>)}
    {phones.map(phone => <a className={link} href={`tel:${digitsOf(phone)}`} key={phone}><Phone aria-hidden="true" className="size-3.5 shrink-0" />{phone}</a>)}
    {address && <p className="m-0 flex gap-1.5 text-xs leading-relaxed text-muted-foreground"><MapPin aria-hidden="true" className="mt-0.5 size-3.5 shrink-0" />{address}</p>}
    <div className="flex flex-wrap items-center gap-x-3 gap-y-1 pt-0.5">
      <Button aria-label={`Escrever para a ${name}`} onClick={onWrite} size="sm" variant="outline"><Send aria-hidden="true" />Escrever</Button>
      {last && <span className="text-xs text-muted-foreground">{last.channel === 'email' ? 'E-mail' : 'WhatsApp'} em {brasiliaMoment(last.writtenAt)}</span>}
    </div>
  </div>;
}

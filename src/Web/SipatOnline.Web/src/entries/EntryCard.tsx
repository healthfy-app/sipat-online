import { Ban, Building2, Check, Copy, Info, Mail, MessageCircle, MoreHorizontal, Phone, TriangleAlert, Undo2 } from 'lucide-react';
import { Link } from 'react-router-dom';
import type { EntryRow } from '@/api';
import CompanyAddress from '@/companies/CompanyAddress';
import CompanyAvatar from '@/companies/CompanyAvatar';
import { PlanBadge } from '@/companies/plan/PlanSelect';
import { Button } from '@/components/ui/button';
import { DropdownMenu, DropdownMenuContent, DropdownMenuItem, DropdownMenuTrigger } from '@/components/ui/dropdown-menu';
import { digitsOf, whatsappNumber } from '@/finance/map/contacts';
import { money, phoneText } from '@/finance/format';
import { cn } from '@/lib/utils';
import { entryChoices, entryHint, entryLook, noteOf, paymentChoices, paymentHint, paymentLook, placeOf, since } from './entryStatus';
import type { EntryChange } from './entryWords';
import { JoinToCompany, OrderMarks } from './JoinToCompany';
import { StatusMenu } from './StatusMenu';
import { plural } from '@/lib/format';

/** On the phone each one is as tall as a finger needs. */
const link = 'inline-flex min-w-0 max-w-full items-center gap-1.5 font-medium text-primary underline-offset-2 hover:underline max-sm:min-h-9 [&_svg]:size-3.5 [&_svg]:shrink-0';

/** Where a status of this company is changed, for whoever has to find it again after the card moved. */
export const statusId = (row: EntryRow, what: EntryChange['what']) => `${what}-${row.id}`;

/** Who speaks and about what, ready for the operator to go on from there. */
const greeting = (row: EntryRow) => `Olá, ${row.name.trim().split(/\s+/)[0]}! Aqui é da SIPAT Online. É sobre o pedido ${row.number}, da ${row.company}.`;

/**
 * A company that did not wait for the payment: what it bought, how to reach who bought, and its two statuses side by side,
 * each changed on its own. One that waits for the operation has the decision at the foot, a click away.
 */
export function EntryCard({ row, chatAddress, busy, onChange, onCopy, onJoined }: {
  row: EntryRow; chatAddress: string; busy: boolean; onChange: (change: EntryChange) => void; onCopy: (row: EntryRow) => void; onJoined: (line: EntryRow, company: string) => void;
}) {
  const number = whatsappNumber(row.phone);
  const note = noteOf(row);
  const payable = row.payment === 'Pending' && row.boleto !== null && !row.boleto.over;
  const NoteSign = note?.warns ? TriangleAlert : Info;
  return <li aria-busy={busy} className="flex flex-col gap-3.5 rounded-lg bg-card p-4 shadow-card">
    <div className="flex items-start gap-3">
      <CompanyAvatar className="size-11 text-base" name={row.company} />
      <div className="grid min-w-0 flex-1 gap-0.5">
        <strong className="text-[0.9375rem] leading-snug font-semibold wrap-anywhere" data-no-translate>{row.company}</strong>
        <CompanyAddress className="min-h-6" companyKey={row.key} inactive={row.entry === 'Blocked'} pending={row.entry !== 'Allowed' || row.companyId === null} />
      </div>
      {(row.companyId || payable) && <DropdownMenu modal={false}>
        <DropdownMenuTrigger asChild><Button aria-label={`Opções da ${row.company}`} className="-mt-1 -mr-1 rounded-full" size="icon-sm" variant="ghost"><MoreHorizontal aria-hidden="true" /></Button></DropdownMenuTrigger>
        <DropdownMenuContent>
          {row.companyId && <DropdownMenuItem asChild><Link to={`/platform/companies/${row.companyId}`}><Building2 aria-hidden="true" />Abrir a empresa</Link></DropdownMenuItem>}
          {payable && <DropdownMenuItem onSelect={() => onCopy(row)}><Copy aria-hidden="true" />Copiar a linha do boleto</DropdownMenuItem>}
        </DropdownMenuContent>
      </DropdownMenu>}
    </div>

    {(row.renewal || row.knownCompany) && <div className="flex flex-wrap items-center gap-2">
      <OrderMarks order={row} />
      <JoinToCompany onJoined={onJoined} order={row} />
    </div>}

    <div className="flex flex-wrap items-center gap-x-2 gap-y-1.5">
      <PlanBadge plan={row.plan} />
      <span className="text-[0.8125rem] whitespace-nowrap text-muted-foreground">até {plural(row.people, 'pessoa', 'pessoas')}</span>
      <strong className="ml-auto text-base leading-none font-semibold tabular-nums">{money(row.value)}</strong>
    </div>

    <div className="grid gap-1 text-[0.8125rem] leading-snug max-sm:gap-0">
      <span className="wrap-anywhere"><span className="font-medium" data-no-translate>{row.name}</span> <span className="text-muted-foreground">comprou {since(row.createdAt)}</span></span>
      <a className={link} href={`mailto:${row.email}?subject=${encodeURIComponent(`Seu pedido ${row.number}`)}`} title={row.email}><Mail aria-hidden="true" /><span className="truncate">{row.email}</span></a>
      <span className="flex flex-wrap items-center gap-x-4 gap-y-1 max-sm:gap-y-0">
        <a className={link} href={`tel:${digitsOf(row.phone)}`}><Phone aria-hidden="true" />{phoneText(row.phone)}</a>
        {number && <a className={link} href={`${chatAddress}/${number}?text=${encodeURIComponent(greeting(row))}`} rel="noreferrer" target="_blank"><MessageCircle aria-hidden="true" />WhatsApp</a>}
      </span>
      <span className="text-xs text-muted-foreground tabular-nums">Pedido {row.number}</span>
    </div>

    {note && <p className={cn('m-0 flex items-start gap-2 rounded-md px-2.5 py-2 text-xs leading-snug font-medium', note.warns ? 'bg-warning-soft text-warning' : 'bg-muted text-muted-foreground')}>
      <NoteSign aria-hidden="true" className="mt-px size-3.5 shrink-0" />{note.text}
    </p>}

    <div className="mt-auto grid grid-cols-2 gap-3 border-t border-border pt-3.5 max-[350px]:gap-1.5">
      <StatusMenu busy={busy} choices={entryChoices} company={row.company} hint={entryHint(row)} id={statusId(row, 'entry')} label="Entrada" look={entryLook(row)} onChoose={to => onChange({ row, what: 'entry', to })} value={row.entry} />
      <StatusMenu busy={busy} choices={paymentChoices(row)} company={row.company} hint={paymentHint(row)} id={statusId(row, 'payment')} label="Pagamento" look={paymentLook(row)} onChoose={to => onChange({ row, what: 'payment', to })} value={row.payment} />
    </div>

    {placeOf(row) === 'deciding' && <div className="grid grid-cols-2 gap-2">
      <Button aria-label={`Liberar a ${row.company}`} disabled={busy} onClick={() => onChange({ row, what: 'entry', to: 'Allowed' })}><Check aria-hidden="true" />Liberar</Button>
      {row.entry === 'Blocked'
        ? <Button aria-label={`Marcar o pagamento da ${row.company} como devolvido`} disabled={busy} onClick={() => onChange({ row, what: 'payment', to: 'Refunded' })} variant="outline"><Undo2 aria-hidden="true" />Devolvido</Button>
        : <Button aria-label={`Bloquear a ${row.company}`} disabled={busy} onClick={() => onChange({ row, what: 'entry', to: 'Blocked' })} variant="destructive"><Ban aria-hidden="true" />Bloquear</Button>}
    </div>}
  </li>;
}

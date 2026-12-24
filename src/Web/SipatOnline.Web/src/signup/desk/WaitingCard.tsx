import { Check, ImageOff, MapPinOff, MoreHorizontal, Pencil, TriangleAlert, X } from 'lucide-react';
import type { SignupWaiting } from '@/api';
import { Badge } from '@/components/ui/badge';
import { Button } from '@/components/ui/button';
import { DropdownMenu, DropdownMenuContent, DropdownMenuItem, DropdownMenuTrigger } from '@/components/ui/dropdown-menu';
import SelectCheck from '@/components/ui/select-check';
import { brasiliaExact } from '@/lib/format';
import { cn } from '@/lib/utils';
import { Avatar } from '@/profile/Avatar';
import { ago, alertText } from '@/signup/signupText';

/** Who signed up, as they wrote it. */
function Filled({ item }: { item: SignupWaiting }) {
  return <div className="grid min-w-0 flex-1 gap-0.5">
    <strong className="text-[0.9375rem] leading-snug font-semibold wrap-anywhere" data-no-translate>{item.name}</strong>
    <span className="text-[0.8125rem] leading-snug text-foreground wrap-anywhere">{item.registration ? `Matrícula ${item.registration}` : `Sem matrícula · login ${item.login}`}</span>
    {(item.sector || item.unit) && <span className="text-[0.8125rem] leading-snug text-muted-foreground wrap-anywhere" data-no-translate>{[item.sector, item.unit].filter(Boolean).join(' · ')}</span>}
    {(item.email || item.phone) && <span className="text-[0.8125rem] leading-snug text-muted-foreground wrap-anywhere">{[item.email, item.phone].filter(Boolean).join(' · ')}</span>}
    <span className="text-xs leading-snug text-muted-foreground wrap-anywhere"><time dateTime={item.createdAt} title={brasiliaExact(item.createdAt)}>{ago(item.createdAt)}</time> · <span data-no-translate={item.atLogin ? undefined : true}>{item.link}</span></span>
  </div>;
}

/** One person waiting: what they wrote, what is against it, and the decision. */
export function WaitingCard({ item, selected, mine, busy, onSelect, onLook, onCorrect, approve, refuse, notMine }: {
  item: SignupWaiting; selected: boolean; mine: boolean; busy: boolean;
  onSelect: (on: boolean) => void; onLook: () => void; onCorrect: () => void;
  approve: (items: SignupWaiting[], withoutPicture?: boolean) => void; refuse: (items: SignupWaiting[]) => void; notMine: (items: SignupWaiting[]) => void;
}) {
  return <li className={cn('flex flex-col gap-3 rounded-lg border bg-card p-4 shadow-card transition-colors', selected ? 'border-primary' : 'border-transparent')}>
    <div className="flex items-start gap-3">
      <SelectCheck checked={selected} className="mt-0.5" label={`Selecionar ${item.name}`} onChange={onSelect} />
      <button aria-label={`Ver o crachá de ${item.name}`} className="m-0 cursor-pointer rounded-full border-0 bg-transparent p-0 focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-ring" onClick={onLook} type="button">
        <Avatar className="size-16 text-lg" name={item.name} picture={item.picture} />
      </button>
      <Filled item={item} />
      <DropdownMenu modal={false}>
        <DropdownMenuTrigger asChild><Button aria-label={`Opções de ${item.name}`} className="-mt-1 -mr-1 rounded-full" disabled={busy} size="icon-sm" variant="ghost"><MoreHorizontal aria-hidden="true" /></Button></DropdownMenuTrigger>
        <DropdownMenuContent>
          <DropdownMenuItem data-write onSelect={onCorrect}><Pencil aria-hidden="true" />Corrigir os dados</DropdownMenuItem>
          {item.picture && <DropdownMenuItem data-write onSelect={() => approve([item], true)}><ImageOff aria-hidden="true" />Liberar sem a foto</DropdownMenuItem>}
          {mine && <DropdownMenuItem data-write onSelect={() => notMine([item])}><MapPinOff aria-hidden="true" />Não é da minha unidade</DropdownMenuItem>}
        </DropdownMenuContent>
      </DropdownMenu>
    </div>
    {item.alerts.length > 0 && <ul aria-label="Alertas" className="m-0 grid list-none gap-1.5 p-0">
      {item.alerts.map(alert => <li key={alert}><Badge className="w-full items-start justify-start rounded-md px-2 py-1.5 leading-snug whitespace-normal" variant="warning"><TriangleAlert aria-hidden="true" className="mt-0.5 size-3.5!" />{alertText(alert, item)}</Badge></li>)}
    </ul>}
    <div className="mt-auto grid grid-cols-2 gap-2">
      <Button data-write aria-label={`Liberar ${item.name}`} disabled={busy} onClick={() => approve([item])} variant={item.alerts.length > 0 ? 'outline' : 'default'}><Check aria-hidden="true" />Liberar</Button>
      <Button data-write aria-label={`Recusar ${item.name}`} disabled={busy} onClick={() => refuse([item])} variant="destructive"><X aria-hidden="true" />Recusar</Button>
    </div>
  </li>;
}

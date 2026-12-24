import { Pencil, Power, PowerOff, UserX } from 'lucide-react';
import { changeSignupDoor, type SignupDoor } from '@/api';
import { Button } from '@/components/ui/button';
import { cn } from '@/lib/utils';
import { changeOf } from './useDoorActions';

/** White on the green of the card. */
const onGreen = 'border-white/30 bg-transparent text-white hover:border-white/50 hover:bg-white/10 hover:text-white';

type Run = (doing: string, work: () => Promise<unknown>) => Promise<void>;

/** Whether who comes by the login page gets in at once or waits. */
function DoorMode({ door, host, busy, run }: { door: SignupDoor; host: string; busy: boolean; run: Run }) {
  return <div aria-label="Como entra quem se cadastra pela tela de login" className="grid grid-cols-2 gap-1 rounded-lg bg-white/10 p-1" role="group">
    {([[true, 'Entra direto'], [false, 'Pedido de espera']] as const).map(([direct, label]) =>
      <button data-write aria-pressed={door.direct === direct} className={cn('m-0 min-h-9 cursor-pointer rounded-md border-0 px-2 text-[0.8125rem] font-semibold transition-colors disabled:cursor-default',
        door.direct === direct ? 'bg-white text-forest-deep' : 'bg-transparent text-white/80 hover:text-white')}
        disabled={busy} key={label} type="button"
        onClick={() => {
          if (direct === door.direct) return;
          if (direct && !window.confirm(`Deixar a tela de login como cadastro direto? Qualquer pessoa que abrir ${host} pode se cadastrar e já entrar, sem chave e sem você liberar.`)) return;
          void run('Salvando…', () => changeSignupDoor({ ...changeOf(door), direct, rosterOnly: direct ? false : door.rosterOnly }));
        }}>{label}</button>)}
  </div>;
}

/** What the operation changes on the door. */
export function DoorControls({ door, host, busy, run, onEdit }: { door: SignupDoor; host: string; busy: boolean; run: Run; onEdit: () => void }) {
  return <div className="grid content-center gap-2">
    {door.isOpen && <DoorMode busy={busy} door={door} host={host} run={run} />}
    <div className="grid grid-cols-2 gap-2">
      <Button data-write className={onGreen} disabled={busy} onClick={onEdit} variant="outline"><Pencil aria-hidden="true" />O que pedir</Button>
      <Button data-write className={door.isOpen ? onGreen : 'bg-signal text-forest-deep hover:bg-gold-94'} disabled={busy} variant={door.isOpen ? 'outline' : 'default'}
        onClick={() => void run('Salvando…', () => changeSignupDoor({ ...changeOf(door), isOpen: !door.isOpen }))}>
        {door.isOpen ? <><PowerOff aria-hidden="true" />Desligar</> : <><Power aria-hidden="true" />Ligar</>}
      </Button>
    </div>
  </div>;
}

/** A line full, or long enough to be of people nobody knows: all of them can be refused at once. */
export function DoorLine({ full, busy, onRefuseAll }: { full: boolean; busy: boolean; onRefuseAll: () => void }) {
  return <div className="flex flex-wrap items-center gap-x-4 gap-y-2 rounded-md bg-white/10 px-3 py-2 lg:col-span-2">
    <p className="m-0 min-w-0 flex-1 basis-72 text-sm leading-snug">
      {full ? 'A fila da tela de login está cheia: ninguém mais consegue pedir por ali até você decidir quem já está nela.' : 'São pessoas que você não conhece? Dá para recusar de uma vez todos os que pediram pela tela de login.'}
    </p>
    <Button data-write className={onGreen} disabled={busy} onClick={onRefuseAll} size="sm" variant="outline"><UserX aria-hidden="true" />Recusar todos da tela de login</Button>
  </div>;
}

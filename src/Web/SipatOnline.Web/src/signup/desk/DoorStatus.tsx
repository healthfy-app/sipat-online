import { DoorClosed, DoorOpen } from 'lucide-react';
import type { SignupDoor } from '@/api';
import { Badge } from '@/components/ui/badge';
import { DrillText } from '@/drill/DrillNumber';
import { whole } from '@/lib/format';
import { cn } from '@/lib/utils';

/** How the door is, in badges and in words. `onWaiting` shows who is waiting by it. */
export function DoorStatus({ door, host, canChange, onWaiting }: { door: SignupDoor; host: string; canChange: boolean; onWaiting: () => void }) {
  return <div className="grid content-center gap-2">
    <div className="flex items-center gap-3">
    <span aria-hidden="true" className={cn('grid size-10 shrink-0 place-items-center rounded-lg border-2 bg-white/5', door.isOpen ? 'border-signal text-signal' : 'border-white/40 text-white/70')}>
      {door.isOpen ? <DoorOpen className="size-5" /> : <DoorClosed className="size-5" />}
    </span>
      <div className="flex min-w-0 flex-wrap items-center gap-x-2 gap-y-1">
        <h2 className="m-0 text-base leading-snug font-semibold text-white">Cadastro pela tela de login</h2>
        <Badge variant={door.isOpen ? 'success' : 'neutral'}>{door.isOpen ? 'Ligado' : 'Desligado'}</Badge>
        {door.direct && <Badge variant="warning">Entra direto</Badge>}
        {door.waiting > 0 && <Badge variant="warning"><DrillText className="text-inherit" onOpen={onWaiting}>{`${whole(door.waiting)} esperando`}</DrillText></Badge>}
      </div>
    </div>
      <p className="m-0 text-sm leading-normal text-moss-79">
        {door.isOpen
          ? <>Quem abre <strong className="font-semibold wrap-anywhere text-white">{host}</strong> e ainda não tem login pede o cadastro por ali, sem chave. {door.direct ? 'Escreve nome, login e senha e já entra, sem você liberar.' : <>{door.rosterOnly ? 'Só quem está na lista do RH consegue pedir, e todos' : 'Todos'} entram em Esperando, até você liberar.</>}</>
          : <>A tela de login de <strong className="font-semibold wrap-anywhere text-white">{host}</strong> não recebe cadastros. Só se cadastra quem tiver um link.</>}
        {!canChange && <> Quem muda isso é a SIPAT Online.</>}
      </p>
  </div>;
}

import { DoorClosed, DoorOpen, Pencil, Power, PowerOff, UserX } from 'lucide-react';
import { useState, type FormEvent } from 'react';
import { changeSignupDoor, listSignupRequests, refuseSignups, type SignupDoor, type SignupDoorChange } from '@/api';
import { Badge } from '@/components/ui/badge';
import { Button } from '@/components/ui/button';
import { Dialog, DialogActions } from '@/components/ui/dialog';
import { Switch } from '@/components/ui/field';
import { pluralize } from '@/courseEditor/courseFormat';
import { cn } from '@/lib/utils';
import { AskedFieldset, Choice, floor } from './formPieces';
import { say } from './signupText';
import { whole } from '@/lib/format';

const changeOf = ({ isOpen, rosterOnly, askPlace, registration, email, phone, picture, direct }: SignupDoor): SignupDoorChange =>
  ({ isOpen, rosterOnly, askPlace, registration, email, phone, picture, direct });

/** White on the green of the card. */
const onGreen = 'border-white/30 bg-transparent text-white hover:border-white/50 hover:bg-white/10 hover:text-white';

/**
 * The door of the login page, over the links: who opens the company's address and has no login asks to come in from
 * there, without a key. Everyone waits for a person, so all there is to it is open or closed, and what it asks.
 * The operation changes it; the company's administration sees how it is, and decides who is waiting by it.
 */
export function SignupDoorCard({ door, origin, canChange, onChanged }: {
  door: SignupDoor; /** The company's own address. */ origin: string; /** Whoever looks is of the operation. */ canChange: boolean; onChanged: () => Promise<void>;
}) {
  const [editing, setEditing] = useState(false);
  const [working, setWorking] = useState('');
  const [error, setError] = useState('');
  const busy = working !== '';
  const host = origin.replace(/^https?:\/\//, '');

  const run = async (doing: string, work: () => Promise<unknown>) => {
    setWorking(doing); setError('');
    try { await work(); await onChanged(); } catch (failed) { setError(say(failed)); await onChanged().catch(() => undefined); } finally { setWorking(''); }
  };
  /** Someone filled the line with people who do not exist: all of them out at once, and nobody else's line is touched. */
  const refuseAll = () => {
    if (!window.confirm(`Recusar ${pluralize(door.waiting, 'pessoa que espera', 'pessoas que esperam')} pela tela de login? Os dados e as fotos são apagados na hora.`)) return;
    void run('Recusando…', async () => {
      for (let refused = 0; ;) {
        const { items } = await listSignupRequests({ linkId: door.id });
        if (items.length === 0) return;
        const { done } = await refuseSignups(items.map(item => item.id));
        if (done === 0) return;
        refused += done;
        setWorking(`Recusando ${whole(refused)} de ${whole(Math.max(door.waiting, refused))}…`);
      }
    });
  };

  return <section aria-label="Cadastro pela tela de login" className={cn('relative isolate grid gap-x-8 gap-y-3 overflow-hidden rounded-xl p-4 text-white shadow-card transition-colors lg:items-center lg:px-5', canChange && 'lg:grid-cols-[minmax(0,1fr)_minmax(20rem,28rem)]', door.isOpen ? 'bg-forest' : 'bg-[#4b5a54]')}>
    {floor}
    <div className="grid content-center gap-2">
      <div className="flex items-center gap-3">
      <span aria-hidden="true" className={cn('grid size-10 shrink-0 place-items-center rounded-lg border-2 bg-white/5', door.isOpen ? 'border-signal text-signal' : 'border-white/40 text-white/70')}>
        {door.isOpen ? <DoorOpen className="size-5" /> : <DoorClosed className="size-5" />}
      </span>
        <div className="flex min-w-0 flex-wrap items-center gap-x-2 gap-y-1">
          <h2 className="m-0 text-base leading-snug font-semibold text-white">Cadastro pela tela de login</h2>
          <Badge variant={door.isOpen ? 'success' : 'neutral'}>{door.isOpen ? 'Ligado' : 'Desligado'}</Badge>
          {door.direct && <Badge variant="warning">Entra direto</Badge>}
          {door.waiting > 0 && <Badge variant="warning">{whole(door.waiting)} esperando</Badge>}
        </div>
      </div>
        <p className="m-0 text-sm leading-normal text-[#dbe9e1]">
          {door.isOpen
            ? <>Quem abre <strong className="font-semibold wrap-anywhere text-white">{host}</strong> e ainda não tem login pede o cadastro por ali, sem chave. {door.direct ? 'Escreve nome, login e senha e já entra, sem você liberar.' : <>{door.rosterOnly ? 'Só quem está na lista do RH consegue pedir, e todos' : 'Todos'} entram em Esperando, até você liberar.</>}</>
            : <>A tela de login de <strong className="font-semibold wrap-anywhere text-white">{host}</strong> não recebe cadastros. Só se cadastra quem tiver um link.</>}
          {!canChange && <> Quem muda isso é a SIPAT Online.</>}
        </p>
    </div>
    {canChange && <div className="grid content-center gap-2">
      {door.isOpen && <div aria-label="Como entra quem se cadastra pela tela de login" className="grid grid-cols-2 gap-1 rounded-lg bg-white/10 p-1" role="group">
        {([[true, 'Entra direto'], [false, 'Pedido de espera']] as const).map(([direct, label]) =>
          <button data-write aria-pressed={door.direct === direct} className={cn('m-0 min-h-9 cursor-pointer rounded-md border-0 px-2 text-[0.8125rem] font-semibold transition-colors disabled:cursor-default',
            door.direct === direct ? 'bg-white text-[#0b241f]' : 'bg-transparent text-white/80 hover:text-white')}
            disabled={busy} key={label} type="button"
            onClick={() => {
              if (direct === door.direct) return;
              if (direct && !window.confirm(`Deixar a tela de login como cadastro direto? Qualquer pessoa que abrir ${host} pode se cadastrar e já entrar, sem chave e sem você liberar.`)) return;
              void run('Salvando…', () => changeSignupDoor({ ...changeOf(door), direct, rosterOnly: direct ? false : door.rosterOnly }));
            }}>{label}</button>)}
      </div>}
      <div className="grid grid-cols-2 gap-2">
        <Button data-write className={onGreen} disabled={busy} onClick={() => setEditing(true)} variant="outline"><Pencil aria-hidden="true" />O que pedir</Button>
        <Button data-write className={door.isOpen ? onGreen : 'bg-signal text-[#0b241f] hover:bg-[#ffdc85]'} disabled={busy} variant={door.isOpen ? 'outline' : 'default'}
          onClick={() => void run('Salvando…', () => changeSignupDoor({ ...changeOf(door), isOpen: !door.isOpen }))}>
          {door.isOpen ? <><PowerOff aria-hidden="true" />Desligar</> : <><Power aria-hidden="true" />Ligar</>}
        </Button>
      </div>
    </div>}
    {(error || working) && <p aria-live="polite" className={cn('m-0 rounded-md px-3 py-2 text-sm font-medium lg:col-span-2', error ? 'bg-destructive-soft text-destructive' : 'bg-white/10')} role={error ? 'alert' : 'status'}>{error || working}</p>}
    {door.id && door.waiting > 0 && (door.full || door.waiting >= 20) && <div className="flex flex-wrap items-center gap-x-4 gap-y-2 rounded-md bg-white/10 px-3 py-2 lg:col-span-2">
      <p className="m-0 min-w-0 flex-1 basis-72 text-sm leading-snug">
        {door.full ? 'A fila da tela de login está cheia: ninguém mais consegue pedir por ali até você decidir quem já está nela.' : 'São pessoas que você não conhece? Dá para recusar de uma vez todos os que pediram pela tela de login.'}
      </p>
      <Button data-write className={onGreen} disabled={busy} onClick={refuseAll} size="sm" variant="outline"><UserX aria-hidden="true" />Recusar todos da tela de login</Button>
    </div>}
    {editing && <DoorDialog door={door} onClose={() => setEditing(false)} onSaved={async () => { setEditing(false); await onChanged(); }} />}
  </section>;
}

function DoorDialog({ door, onClose, onSaved }: { door: SignupDoor; onClose: () => void; onSaved: () => Promise<void> }) {
  const [form, setForm] = useState<SignupDoorChange>(() => changeOf(door));
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState('');
  const change = (part: Partial<SignupDoorChange>) => setForm(current => ({ ...current, ...part }));

  async function save(event: FormEvent) {
    event.preventDefault();
    setBusy(true); setError('');
    try { await changeSignupDoor(form); await onSaved(); } catch (failed) { setError(say(failed)); setBusy(false); }
  }

  return <Dialog busy={busy} description="Vale para quem pede o cadastro pela tela de login, sem chave. Todos esperam você liberar." onClose={onClose} title="Cadastro pela tela de login">
    <form className="grid gap-5" onSubmit={event => void save(event)}>
      {error && <p className="m-0 rounded-md bg-destructive-soft px-3 py-2 text-sm font-medium text-destructive" role="alert">{error}</p>}
      <fieldset className="m-0 grid min-w-0 gap-2 border-0 p-0">
        <legend className="mb-2 p-0 text-[0.8125rem] font-semibold">Quem pode pedir</legend>
        <Choice checked={!form.rosterOnly} name="door-gate" onChange={() => change({ rosterOnly: false })} text="Quem não está na lista do RH também pede, e você vê o aviso." title="Quem abrir a tela de login" />
        <Choice checked={form.rosterOnly} name="door-gate" onChange={() => change({ rosterOnly: true, registration: 'required' })} text="Nome e login precisam bater com a lista. Mesmo assim, a pessoa espera você liberar." title="Só quem está na lista do RH" />
      </fieldset>
      <AskedFieldset onChange={change} prefix="door" registrationFixed={form.rosterOnly} values={form} />
      <Switch checked={form.askPlace} description="Quem abre o cadastro vê o nome das unidades e dos setores para escolher. Desligado, você preenche ao liberar." id="door-place" label="Perguntar a unidade e o setor" onChange={event => change({ askPlace: event.target.checked })} />
      <DialogActions>
        <Button disabled={busy} onClick={onClose} variant="outline">Cancelar</Button>
        <Button disabled={busy} type="submit">{busy ? 'Salvando...' : 'Salvar'}</Button>
      </DialogActions>
    </form>
  </Dialog>;
}

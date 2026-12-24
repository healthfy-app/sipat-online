import { useState, type FormEvent } from 'react';
import { changeSignupDoor, type SignupDoor, type SignupDoorChange } from '@/api';
import { Dialog } from '@/components/ui/dialog';
import { Switch } from '@/components/ui/field';
import { ErrorNote } from '@/components/ui/note';
import { useSending } from '@/lib/useSending';
import { AskedFieldset, Choice } from '@/signup/formPieces';
import { SaveActions } from '@/signup/SaveActions';
import { say } from '@/signup/signupText';
import { changeOf } from './useDoorActions';

/** What the door of the login page asks, and of whom. */
export function DoorDialog({ door, onClose, onSaved }: { door: SignupDoor; onClose: () => void; onSaved: () => Promise<void> }) {
  const [form, setForm] = useState<SignupDoorChange>(() => changeOf(door));
  const { busy, error, send } = useSending(say);
  const change = (part: Partial<SignupDoorChange>) => setForm(current => ({ ...current, ...part }));

  function save(event: FormEvent) {
    event.preventDefault();
    void send(async () => { await changeSignupDoor(form); await onSaved(); });
  }

  return <Dialog busy={busy} description={form.direct ? 'Vale para quem se cadastra pela tela de login, sem chave. Neste modo a pessoa entra na hora, sem ninguém liberar.' : 'Vale para quem pede o cadastro pela tela de login, sem chave. Todos esperam você liberar.'} onClose={onClose} title="Cadastro pela tela de login">
    <form className="grid gap-5" onSubmit={save}>
      <ErrorNote>{error}</ErrorNote>
      <fieldset className="m-0 grid min-w-0 gap-2 border-0 p-0">
        <legend className="mb-2 p-0 text-[0.8125rem] font-semibold">Quem pode pedir</legend>
        <Choice checked={!form.rosterOnly} name="door-gate" onChange={() => change({ rosterOnly: false })} text={form.direct ? 'Quem abrir se cadastra e entra na hora.' : 'Quem não está na lista do RH também pede, e você vê o aviso.'} title="Quem abrir a tela de login" />
        <Choice checked={form.rosterOnly} name="door-gate" onChange={() => change({ rosterOnly: true, direct: false, registration: 'required' })} text="Nome e login precisam bater com a lista. Mesmo assim, a pessoa espera você liberar." title="Só quem está na lista do RH" />
      </fieldset>
      <AskedFieldset onChange={change} prefix="door" registrationFixed={form.rosterOnly} values={form} />
      <Switch checked={form.askPlace} description="Quem abre o cadastro vê o nome das unidades e dos setores para escolher. Desligado, você preenche ao liberar." id="door-place" label="Perguntar a unidade e o setor" onChange={event => change({ askPlace: event.target.checked })} />
      <SaveActions busy={busy} onClose={onClose} />
    </form>
  </Dialog>;
}

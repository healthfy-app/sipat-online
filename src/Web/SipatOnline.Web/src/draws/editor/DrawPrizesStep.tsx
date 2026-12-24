import type { Dispatch, SetStateAction } from 'react';
import { Field } from '@/components/ui/field';
import { Input } from '@/components/ui/input';
import { limits } from '@/lib/limits';
import { PrizesEditor, type Prize } from './drawForm';
import { alert } from './drawStepStyles';

/** The first step of a draw: its name and its prizes. */
export function DrawPrizesStep({ name, onName, list, onList, unit, nameMissing, prizesMissing }: {
  name: string;
  onName: (name: string) => void;
  list: Prize[];
  onList: Dispatch<SetStateAction<Prize[]>>;
  unit: boolean;
  nameMissing: boolean;
  prizesMissing: boolean;
}) {
  return <>
    <Field error={nameMissing ? 'Dê um nome ao sorteio.' : undefined} hint="É como ele aparece para todos, na tela do sorteio e nos dias do treinamento." htmlFor="draw-name" label="Nome do sorteio">
      <Input aria-invalid={nameMissing || undefined} data-autofocus id="draw-name" maxLength={limits.drawName} onChange={event => onName(event.target.value)} placeholder="Ex.: Sorteio do Kit EPI" value={name} />
    </Field>
    <PrizesEditor compact list={list} onChange={onList} unit={unit} />
    {prizesMissing && <p className={alert} role="alert">Dê um nome a cada prêmio, ou tire os que sobram.</p>}
  </>;
}

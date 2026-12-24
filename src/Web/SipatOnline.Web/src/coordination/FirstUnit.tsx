import { useState } from 'react';
import { Button } from '@/components/ui/button';
import { Field } from '@/components/ui/field';
import { Input } from '@/components/ui/input';
import { limits } from '@/lib/limits';

/** The first unit of a company that has none yet: nobody coordinates what does not exist. */
export function FirstUnit({ onCreated }: { onCreated: (name: string) => Promise<void> }) {
  const [name, setName] = useState('');
  const [busy, setBusy] = useState(false);
  return <div className="grid gap-2 rounded-lg border border-dashed border-border p-3">
    <Field hint="Um coordenador cuida de uma unidade, e a empresa ainda não tem nenhuma." htmlFor="first-unit" label="Crie a primeira unidade">
      <div className="flex gap-2">
        <Input className="flex-1" id="first-unit" maxLength={limits.placeName} onChange={event => setName(event.target.value)} placeholder="Ex.: Vila Velha" value={name} />
        <Button disabled={busy || !name.trim()} onClick={() => { setBusy(true); void onCreated(name.trim()).finally(() => setBusy(false)); }} type="button" variant="outline">{busy ? 'Criando...' : 'Criar'}</Button>
      </div>
    </Field>
  </div>;
}

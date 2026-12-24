import { KeyRound } from 'lucide-react';
import { useState } from 'react';
import { Button } from '@/components/ui/button';
import { Field } from '@/components/ui/field';
import { Input } from '@/components/ui/input';
import { passwordMinLength, passwordRulesHint } from '@/lib/passwordRules';
import { generateInitialPassword } from '@/collaborators/participantCsv';

/** A new password for a collaborator, typed or made up (and then in view, to be handed over). */
export function PasswordReplacement({ value, onChange }: { value: string; onChange: (password: string) => void }) {
  const [shown, setShown] = useState(false);
  return <Field hint={`${passwordRulesHint} Entregue a nova senha por um canal seguro: ela não aparece de novo.`} htmlFor="edit-password" label="Nova senha (opcional)">
    <div className="flex gap-2">
      <Input autoComplete="new-password" className="flex-1" id="edit-password" minLength={passwordMinLength} onChange={event => onChange(event.target.value)}
        placeholder="Deixe em branco para manter" type={shown ? 'text' : 'password'} value={value} />
      <Button onClick={() => { onChange(generateInitialPassword()); setShown(true); }} type="button" variant="outline"><KeyRound /> Gerar</Button>
    </div>
  </Field>;
}

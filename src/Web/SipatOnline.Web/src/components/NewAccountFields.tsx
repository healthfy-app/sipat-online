import { Field } from '@/components/ui/field';
import { Input } from '@/components/ui/input';
import { limits } from '@/lib/limits';
import { passwordMinLength, passwordRulesHint } from '@/lib/passwordRules';

export interface NewAccount { name: string; login: string; password: string }

export const blankAccount: NewAccount = { name: '', login: '', password: '' };

/**
 * The name, the login and the first password of an account made for somebody else. The browser suggests nothing: what it knows
 * is of whoever is typing.
 */
export function NewAccountFields({ id, account, onChange, loginHint, passwordLabel = 'Senha inicial' }: {
  id: string; account: NewAccount; onChange: (account: NewAccount) => void; loginHint?: string; passwordLabel?: string;
}) {
  return <>
    <Field htmlFor={`${id}-name`} label="Nome">
      <Input autoComplete="off" data-autofocus id={`${id}-name`} maxLength={limits.personName} onChange={event => onChange({ ...account, name: event.target.value })}
        required value={account.name} />
    </Field>
    <Field hint={loginHint} htmlFor={`${id}-login`} label="Login">
      <Input autoCapitalize="none" autoComplete="off" id={`${id}-login`} maxLength={limits.login} onChange={event => onChange({ ...account, login: event.target.value })}
        required spellCheck={false} value={account.login} />
    </Field>
    <Field hint={`${passwordRulesHint} Entregue por um canal seguro.`} htmlFor={`${id}-password`} label={passwordLabel}>
      <Input autoComplete="new-password" id={`${id}-password`} minLength={passwordMinLength} onChange={event => onChange({ ...account, password: event.target.value })}
        required type="password" value={account.password} />
    </Field>
  </>;
}

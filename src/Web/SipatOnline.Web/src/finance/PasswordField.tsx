import { Field } from '@/components/ui/field';
import { Input } from '@/components/ui/input';

/** The operator's own password, asked again before the account is touched. */
export function PasswordField({ value, onChange, autoFocused }: { value: string; onChange: (value: string) => void; autoFocused?: boolean }) {
  return (
    <Field hint="A senha com que você entra na operação, para confirmar." htmlFor="payment-password" label="Sua senha">
      <Input autoComplete="current-password" data-autofocus={autoFocused} id="payment-password" onChange={event => onChange(event.target.value)} type="password" value={value} />
    </Field>
  );
}

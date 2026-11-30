import type { SignupFieldRule } from '@/api';
import { Field } from '@/components/ui/field';
import { NativeSelect } from '@/components/ui/input';
import { cn } from '@/lib/utils';
import { fieldText } from './signupText';
import { plate } from './textures';

/** What a link, or the door of the login page, asks besides the name and the password. */
export type AskedFields = Record<'registration' | 'picture' | 'email' | 'phone', SignupFieldRule>;

const asked: [keyof AskedFields, string][] = [['registration', 'Login (matrícula)'], ['picture', 'Foto'], ['email', 'E-mail'], ['phone', 'Celular']];

/** The floor of the signup's page, under whatever of it shows here. */
export const floor = <span aria-hidden="true" className="pointer-events-none absolute inset-0 -z-10 bg-[radial-gradient(80%_120%_at_12%_-10%,rgb(127_224_166/20%),transparent_70%)]">
  <span className="absolute inset-0 opacity-[0.08]" style={plate} />
</span>;

export function Choice({ title, text, name, checked, onChange }: { title: string; text: string; name: string; checked: boolean; onChange: () => void }) {
  return <label className={cn('flex cursor-pointer items-start gap-3 rounded-lg border px-3 py-2.5 transition-colors has-focus-visible:outline-2 has-focus-visible:outline-offset-2 has-focus-visible:outline-ring', checked ? 'border-primary bg-accent' : 'border-border hover:border-primary/40')}>
    <input checked={checked} className="mt-0.5 size-4 shrink-0 accent-[var(--brand-primary)]" name={name} onChange={onChange} type="radio" />
    <span className="grid gap-0.5"><strong className="text-sm font-semibold">{title}</strong><small className="text-[0.8125rem] leading-snug text-muted-foreground">{text}</small></span>
  </label>;
}

/** What to ask, each with its rule. Checking against the HR list takes the registration, so it stays asked. */
export function AskedFieldset({ prefix, values, registrationFixed, onChange }: {
  prefix: string; values: AskedFields; registrationFixed: boolean; onChange: (part: Partial<AskedFields>) => void;
}) {
  return <fieldset className="m-0 grid min-w-0 gap-3 border-0 p-0">
    <legend className="mb-2 p-0 text-[0.8125rem] font-semibold">O que pedir, além do nome e da senha</legend>
    <div className="grid grid-cols-2 gap-3">
      {asked.map(([name, title]) => <Field htmlFor={`${prefix}-${name}`} key={name} label={title}>
        <NativeSelect disabled={name === 'registration' && registrationFixed} id={`${prefix}-${name}`} onChange={event => onChange({ [name]: event.target.value as SignupFieldRule })} value={values[name]}>
          {(Object.keys(fieldText) as SignupFieldRule[]).map(rule => <option key={rule} value={rule}>{fieldText[rule]}</option>)}
        </NativeSelect>
      </Field>)}
    </div>
    {values.registration !== 'required' && <p className="m-0 text-xs leading-relaxed text-muted-foreground">Sem matrícula, o login é feito do nome (maria.souza) e a lista do RH não reconhece a pessoa: ela espera você liberar.</p>}
  </fieldset>;
}

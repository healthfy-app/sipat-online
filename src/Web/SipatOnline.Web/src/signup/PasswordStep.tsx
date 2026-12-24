import { Check, Circle, Eye, EyeOff } from 'lucide-react';
import { useState } from 'react';
import { Link } from 'react-router-dom';
import { limits } from '@/lib/limits';
import { passwordMinLength } from '@/lib/passwordRules';
import { cn } from '@/lib/utils';
import type { Draft } from './draft';
import { field, hint } from './look';
import { isLongEnough, isTheLogin } from './ownPassword';
import Field from './SignupField';
import { loginOf } from './signupSteps';

export default function PasswordStep({ draft, value, onChange, error }: { draft: Draft; value: string; onChange: (value: string) => void; error?: string }) {
  const [visible, setVisible] = useState(false);
  const login = loginOf(draft.registration);
  const rules: [string, boolean][] = [
    [`${passwordMinLength} caracteres ou mais`, isLongEnough(value)],
    ...(login ? [['Diferente do login', isLongEnough(value) && !isTheLogin(value, login)] as [string, boolean]] : []),
  ];
  return <>
    <p className="m-0 text-[1.0625rem] leading-relaxed text-moss-630">
      {login ? <>Para entrar, você vai usar o login <strong className="wrap-anywhere text-ink">{login}</strong> e esta senha.</> : 'O seu login aparece no crachá, no final. A senha é você quem escolhe.'}
    </p>
    <Field error={error} title="Crie uma senha">
      {props => <div className="relative">
        {/* the browser keeps the password with the login it belongs to */}
        <input autoComplete="username" className="sr-only" readOnly tabIndex={-1} value={login} aria-hidden="true" name="username" />
        <input {...props} autoCapitalize="none" autoComplete="new-password" autoCorrect="off" className={cn(field, 'pr-14')} enterKeyHint="done" maxLength={limits.longestPassword} name="new-password"
          onChange={event => onChange(event.target.value)} spellCheck={false} type={visible ? 'text' : 'password'} value={value} />
        <button aria-label={visible ? 'Ocultar a senha' : 'Mostrar a senha'} aria-pressed={visible} className="absolute top-1/2 right-1.5 m-0 grid size-11 -translate-y-1/2 cursor-pointer place-items-center rounded-xl border-0 bg-transparent p-0 text-ink-muted hover:bg-(--company-soft) focus-visible:outline-3 focus-visible:outline-(--company)"
          onClick={() => setVisible(current => !current)} type="button">{visible ? <EyeOff aria-hidden="true" className="size-5.5" /> : <Eye aria-hidden="true" className="size-5.5" />}</button>
      </div>}
    </Field>
    <ul aria-label="A senha precisa ter" className="m-0 grid list-none gap-2 p-0">
      {rules.map(([text, done]) => <li className={cn('flex items-center gap-2.5 text-base leading-snug transition-colors', done ? 'font-semibold text-action-deep' : 'text-ink-muted')} key={text}>
        {done ? <Check aria-hidden="true" className="size-5 shrink-0" strokeWidth={3} /> : <Circle aria-hidden="true" className="size-5 shrink-0" strokeWidth={1.75} />}{text}<span className="sr-only">{done ? ': pronto' : ': falta'}</span>
      </li>)}
    </ul>
    <p className={hint}>Ao criar o cadastro, os seus dados são usados como explica o <Link className="font-semibold text-(--company) underline underline-offset-2" target="_blank" to="/privacidade">aviso de privacidade</Link>.</p>
  </>;
}

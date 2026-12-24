import { KeyRound } from 'lucide-react';
import { useEffect, useState, type FormEvent } from 'react';
import { Link } from 'react-router-dom';
import { getSignupWays, type TenantBranding } from '@/api';
import { cn } from '@/lib/utils';
import { field, hint, mainButton, outlineButton, quietOnWhite } from './look';
import Field from './SignupField';
import { isWholeKey, KEY_MAX, KEY_MIN, writtenKey } from './signupKey';
import { Actions, Company, Stage } from './SignupStage';

/**
 * Who has a key on a poster or in a message types it. Who has none is not stopped by that: they go on without it, to the
 * waiting list, and where the link they came by is worth nothing any more that is the way in front of them.
 */
export default function TypeKey({ tenant, onKey, problem, title = 'Este link não vale mais' }: { tenant: TenantBranding; onKey: (key: string) => void; problem?: string; title?: string }) {
  const [typed, setTyped] = useState('');
  const [error, setError] = useState('');
  const [door, setDoor] = useState(false);
  useEffect(() => {
    let current = true;
    getSignupWays().then(ways => { if (current) setDoor(ways.door); }, () => undefined);
    return () => { current = false; };
  }, []);
  const submit = (event: FormEvent) => {
    event.preventDefault();
    const key = typed.replace(/-$/, '');
    if (isWholeKey(key)) onKey(key);
    else setError(`A chave tem de ${KEY_MIN} a ${KEY_MAX} letras e números. Confira com o cartaz.`);
  };
  const without = door && <Link className={problem ? mainButton : outlineButton} to="/cadastro">Continuar sem chave</Link>;
  const typedKey = <button className={problem && door ? outlineButton : mainButton} type="submit"><KeyRound aria-hidden="true" />{problem && door ? 'Usar esta chave' : 'Continuar'}</button>;
  return <Stage title={problem ? title : 'Qual é a sua chave de acesso?'} top={<Company tenant={tenant} />}>
    <form className="flex flex-1 flex-col gap-5" noValidate onSubmit={submit}>
      {problem && <p className="m-0 rounded-2xl bg-signal-soft px-4 py-3 text-base leading-relaxed font-medium text-gold-588" role="alert">{problem}</p>}
      <Field error={error} hint="Está no cartaz ou na mensagem que a sua empresa enviou." title={problem ? 'Tem outra chave? Escreva aqui' : 'Chave de acesso'}>
        {props => <input {...props} autoCapitalize="characters" autoComplete="off" autoCorrect="off" className={cn(field, 'text-center font-mono text-xl! tracking-[0.06em] uppercase')} enterKeyHint="go" inputMode="text"
          onChange={event => { setTyped(writtenKey(event.target.value)); setError(''); }} placeholder="Como está no cartaz" spellCheck={false} value={typed} />}
      </Field>
      {door && <p className={cn(hint, 'motion-safe:animate-arrive')}>Sem chave, você faz o cadastro do mesmo jeito.</p>}
      <Actions>
        {problem ? <>{without}{typedKey}</> : <>{typedKey}{without}</>}
        <Link className={quietOnWhite} to="/login">Já tenho acesso</Link>
      </Actions>
    </form>
  </Stage>;
}

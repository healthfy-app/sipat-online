import { CircleCheck, Eye, EyeOff, Link2Off, LockKeyhole } from 'lucide-react';
import { useState, type FormEvent } from 'react';
import { Link, useLocation } from 'react-router-dom';
import { ApiError, chooseNewPassword } from '@/api';
import { recoveryLinkSpentCode } from '@/api/passwords';
import { Button } from '@/components/ui/button';
import { Input } from '@/components/ui/input';
import { passwordMinLength, passwordRulesHint } from '@/lib/passwordRules';
import { RecoveryCard } from './RecoveryCard';

/** The account and the key of the link, which come after the "#" of the address: a browser sends that part to no server. */
export function linkOf(hash: string): { user: string; key: string } | null {
  const parts = new URLSearchParams(hash.replace(/^#/, ''));
  const user = parts.get('u'); const key = parts.get('k');
  return user && key ? { user, key } : null;
}

/**
 * Where the link of the e-mail lands: the person chooses the new password and goes to the login. A link used already,
 * too old or cut in the way says so, with the way to ask for another.
 */
export function NewPasswordForm({ company }: { company: string }) {
  const link = linkOf(useLocation().hash);
  const [password, setPassword] = useState('');
  const [shown, setShown] = useState(false);
  const [saving, setSaving] = useState(false);
  const [error, setError] = useState('');
  const [state, setState] = useState<'choosing' | 'done' | 'spent'>(link ? 'choosing' : 'spent');

  async function save(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    if (!link) return;
    setError(''); setSaving(true);
    try {
      await chooseNewPassword(link.user, link.key, password);
      setState('done');
    } catch (failure) {
      if (failure instanceof ApiError && failure.code === recoveryLinkSpentCode) setState('spent');
      else setError(failure instanceof TypeError ? 'Sem conexão com o servidor. Confira a internet e tente de novo.'
        : failure instanceof Error ? failure.message : 'Não foi possível salvar. Tente de novo.');
    } finally { setSaving(false); }
  }

  if (state === 'done') return <RecoveryCard icon={CircleCheck} title="Senha trocada" titleId="new-password" tone="done">
    <p className="m-0 text-center text-sm leading-relaxed text-muted-foreground" role="status">Agora é só entrar com o seu login e a senha nova.</p>
    <Button asChild className="h-11"><Link to="/login">Entrar</Link></Button>
  </RecoveryCard>;

  if (state === 'spent') return <RecoveryCard icon={Link2Off} title="Este link não vale mais" titleId="new-password">
    <p className="m-0 text-center text-sm leading-relaxed text-muted-foreground" role="alert">Ele já foi usado ou passou do tempo. Peça outro: leva um minuto.</p>
    <Button asChild className="h-11"><Link to="/esqueci-senha">Pedir outro link</Link></Button>
  </RecoveryCard>;

  return <RecoveryCard icon={LockKeyhole} title="Crie a sua senha nova" titleId="new-password">
    <form className="grid gap-4" onSubmit={event => void save(event)}>
      <p className="m-0 text-center text-sm leading-relaxed text-muted-foreground">Ela passa a valer no portal da {company} assim que você salvar.</p>
      <label className="grid gap-1.5 text-sm font-medium" htmlFor="new-password-field">Senha nova
        <span className="relative">
          <Input aria-describedby="new-password-hint" autoComplete="new-password" autoFocus className="h-11 pr-11" id="new-password-field" minLength={passwordMinLength}
            onChange={event => setPassword(event.target.value)} required type={shown ? 'text' : 'password'} value={password} />
          <button aria-label={shown ? 'Ocultar senha' : 'Mostrar senha'} aria-pressed={shown} className="absolute inset-y-0 right-0 grid w-11 place-items-center rounded-md text-muted-foreground hover:text-foreground focus-visible:outline-2 focus-visible:outline-ring"
            onClick={() => setShown(value => !value)} type="button">{shown ? <EyeOff aria-hidden="true" className="size-[18px]" /> : <Eye aria-hidden="true" className="size-[18px]" />}</button>
        </span>
      </label>
      <p className="m-0 -mt-2 text-xs text-muted-foreground" id="new-password-hint">{passwordRulesHint}</p>
      {error && <p className="m-0 rounded-md bg-destructive-soft px-3 py-2 text-sm font-medium text-destructive" role="alert">{error}</p>}
      <Button aria-busy={saving} className="h-11" disabled={saving || password.length < passwordMinLength} type="submit">{saving ? 'Salvando...' : 'Salvar senha'}</Button>
    </form>
  </RecoveryCard>;
}

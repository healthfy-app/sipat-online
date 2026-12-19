import { KeyRound, MailCheck } from 'lucide-react';
import { useState, type FormEvent } from 'react';
import { Link, useLocation } from 'react-router-dom';
import { forgotPassword } from '@/api';
import { recoveryLinkMinutes } from '@/api/passwords';
import { Button } from '@/components/ui/button';
import { Input } from '@/components/ui/input';
import { RecoveryCard } from './RecoveryCard';

const quiet = 'rounded-sm text-sm font-medium text-muted-foreground underline-offset-4 hover:text-primary hover:underline';

/**
 * "Esqueci minha senha": the person writes their login and reads what happens next. The words are the same whether the
 * login exists or not (the server does not say), so they cover both ways: the link by e-mail, or the administrator.
 */
export function ForgotPasswordForm({ company }: { company: string }) {
  const arrived = useLocation().state as { login?: string } | null;
  const [login, setLogin] = useState(arrived?.login ?? '');
  const [sending, setSending] = useState(false);
  const [error, setError] = useState('');
  const [asked, setAsked] = useState(false);

  async function ask(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    setError(''); setSending(true);
    try {
      await forgotPassword(login.trim());
      setAsked(true);
    } catch (failure) {
      setError(failure instanceof TypeError ? 'Sem conexão com o servidor. Confira a internet e tente de novo.'
        : failure instanceof Error ? failure.message : 'Não foi possível pedir agora. Tente de novo.');
    } finally { setSending(false); }
  }

  if (asked) return <RecoveryCard icon={MailCheck} title="Pedido recebido" titleId="forgot-password" tone="done">
    <ul className="m-0 grid list-none gap-3 p-0 text-sm leading-relaxed" role="status">
      <li className="rounded-lg bg-muted/60 px-4 py-3"><strong className="font-semibold">Seu cadastro tem e-mail?</strong> O link para criar a senha nova chega em alguns minutos. Ele vale por {recoveryLinkMinutes} minutos; olhe também a caixa de spam.</li>
      <li className="rounded-lg bg-muted/60 px-4 py-3"><strong className="font-semibold">Não tem e-mail?</strong> O administrador da {company} foi avisado. Peça a senha nova a ele.</li>
    </ul>
    <Button asChild><Link to="/login">Voltar para o login</Link></Button>
  </RecoveryCard>;

  return <RecoveryCard icon={KeyRound} title="Esqueceu a senha?" titleId="forgot-password">
    <form className="grid gap-4" onSubmit={event => void ask(event)}>
      <p className="m-0 text-center text-sm leading-relaxed text-muted-foreground">Escreva o seu login da {company}. A gente mostra como criar uma senha nova.</p>
      <label className="grid gap-1.5 text-sm font-medium">Login
        <Input autoComplete="username" autoFocus className="h-11" onChange={event => setLogin(event.target.value)} placeholder="Digite seu login" required value={login} />
      </label>
      {error && <p className="m-0 rounded-md bg-destructive-soft px-3 py-2 text-sm font-medium text-destructive" role="alert">{error}</p>}
      <Button aria-busy={sending} className="h-11" disabled={sending || !login.trim()} type="submit">{sending ? 'Enviando...' : 'Continuar'}</Button>
      <p className="m-0 text-center"><Link className={quiet} to="/login">Voltar para o login</Link></p>
    </form>
  </RecoveryCard>;
}

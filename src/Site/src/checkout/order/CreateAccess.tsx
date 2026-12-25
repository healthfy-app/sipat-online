import { ArrowRight, Eye, EyeOff } from 'lucide-react';
import { useState, type FormEvent, type ReactNode, type RefObject } from 'react';
import { button, errorText, field } from '../../components/ui';
import { isKey, portalDomain } from '../../lib/address';
import { cn } from '../../lib/cn';
import { limits } from '../../lib/limits';
import { Field } from '../Field';
import { activateOrder, OrderError, type Order } from '../payment';
import { Title } from '../Title';

/** The id of the field, for whoever leads to it. */
export const passwordField = 'acesso-senha';

/** What the password brings: the portal at once, when the order is paid or was let in already, or a place in line while the entry waits. */
function texts(order: Order): { title: string; lead: ReactNode; go: string; going: string } {
  const company = <strong className="text-ink">{order.company}</strong>;
  const paid = order.status === 'Paid';
  if (order.entry === 'Waiting') {
    return {
      title: paid ? 'Pagamento confirmado. Crie a sua senha.' : 'Enquanto isso, crie a sua senha',
      lead: <>{paid ? 'Com' : 'Não precisa esperar o banco: com'} a senha criada, a nossa equipe confere o pedido e libera o portal da {company}.</>,
      go: 'Criar a senha', going: 'Criando a senha…',
    };
  }
  return {
    title: paid ? 'Pagamento confirmado. Crie a sua senha.' : 'A sua entrada já foi liberada. Crie a senha.',
    lead: paid ? <>É o último passo: com ela, o portal da {company} entra no ar.</> : <>Com ela, o portal da {company} entra no ar, sem esperar o banco.</>,
    go: 'Criar o portal', going: 'Criando o portal…',
  };
}

/**
 * The buyer chooses the password, and the company's portal is created with it: once the order is paid or, with a boleto,
 * as soon as it is issued. No password travels by e-mail.
 */
export function CreateAccess({ order, onCreated, heading }: { order: Order; onCreated: (order: Order) => void; heading?: RefObject<HTMLHeadingElement | null> }) {
  const { title, lead, go, going } = texts(order);
  const [password, setPassword] = useState('');
  const [shown, setShown] = useState(false);
  const [key, setKey] = useState(order.key);
  /** Another company took the address between the order and the payment. */
  const [keyTaken, setKeyTaken] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [busy, setBusy] = useState(false);

  const create = async (event: FormEvent) => {
    event.preventDefault();
    if (password.length < limits.shortestPassword) { setError(`A senha precisa de pelo menos ${limits.shortestPassword} caracteres.`); return; }
    if (!isKey(key)) { setError('No endereço, use letras, números e hífen, sem hífen no começo ou no fim.'); return; }
    setBusy(true);
    setError(null);
    try {
      onCreated(await activateOrder(order.ticket, password, key));
    } catch (refusal) {
      if (refusal instanceof OrderError && refusal.code === 'order.key.taken') setKeyTaken(true);
      setError(refusal instanceof Error ? refusal.message : 'Não foi possível criar o portal. Tente de novo.');
      setBusy(false);
    }
  };

  return (
    <form onSubmit={event => void create(event)} noValidate className="flex flex-col gap-5 motion-safe:animate-step-next">
      <div>
        <Title heading={heading}>{title}</Title>
        <p className="mt-1.5 text-base leading-relaxed text-muted">{lead}</p>
      </div>
      <dl className="flex flex-col gap-1 rounded-[20px] bg-canvas px-5 py-4 text-[15px]">
        <div className="flex flex-wrap gap-x-2"><dt className="text-muted">Endereço:</dt><dd className="font-bold [overflow-wrap:anywhere]">{key}.{portalDomain()}</dd></div>
        <div className="flex flex-wrap gap-x-2"><dt className="text-muted">Usuário:</dt><dd className="font-bold [overflow-wrap:anywhere]">{order.email}</dd></div>
      </dl>
      {/* for the browser's password manager, which keeps the two together */}
      <input type="text" name="username" autoComplete="username" value={order.email} readOnly hidden />
      {keyTaken && (
        <Field id="acesso-endereco" label="Outro endereço para o portal">
          <input id="acesso-endereco" value={key} onChange={event => setKey(event.target.value.toLowerCase().replace(/\s/g, '-'))} autoComplete="off" autoCapitalize="none" spellCheck={false} className={field} />
        </Field>
      )}
      <Field id={passwordField} label="Senha" hint={`Pelo menos ${limits.shortestPassword} caracteres.`}>
        <div className="relative">
          <input id={passwordField} type={shown ? 'text' : 'password'} value={password} onChange={event => { setPassword(event.target.value); setError(null); }}
            autoComplete="new-password" maxLength={limits.longestPassword} aria-describedby={error ? 'acesso-erro' : `${passwordField}-dica`} className={cn(field, 'pr-13')} />
          <button type="button" onClick={() => setShown(!shown)} aria-label={shown ? 'Esconder a senha' : 'Mostrar a senha'}
            className="absolute inset-y-0 right-0 grid w-13 place-items-center rounded-[14px] text-muted hover:text-ink focus-visible:outline-2 focus-visible:outline-brand">
            {shown ? <EyeOff aria-hidden="true" className="size-5" /> : <Eye aria-hidden="true" className="size-5" />}
          </button>
        </div>
      </Field>
      {error && <p id="acesso-erro" role="alert" className={errorText}>{error}</p>}
      <button type="submit" disabled={busy} className={button('signal', 'md', 'self-start')}>{busy ? going : go} <ArrowRight aria-hidden="true" className="size-[18px]" /></button>
    </form>
  );
}

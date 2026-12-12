import { ArrowRight, Eye, EyeOff } from 'lucide-react';
import { useState, type FormEvent, type RefObject } from 'react';
import { button, errorText, field, stepTitle } from '../components/ui';
import { isKey, portalDomain } from '../lib/address';
import { cn } from '../lib/cn';
import { Field } from './Field';
import { activateOrder, OrderError, type Order } from './payment';

const shortest = 8;

/** The order is paid: the buyer chooses the password, and the company's portal is created with it. No password travels by e-mail. */
export function CreateAccess({ order, onCreated, heading }: { order: Order; onCreated: (order: Order) => void; heading: RefObject<HTMLHeadingElement | null> }) {
  const [password, setPassword] = useState('');
  const [shown, setShown] = useState(false);
  const [key, setKey] = useState(order.key);
  /** Another company took the address between the order and the payment. */
  const [keyTaken, setKeyTaken] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [busy, setBusy] = useState(false);

  const create = async (event: FormEvent) => {
    event.preventDefault();
    if (password.length < shortest) { setError(`A senha precisa de pelo menos ${shortest} caracteres.`); return; }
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
        <h1 ref={heading} tabIndex={-1} className={stepTitle}>Pagamento confirmado. Crie a sua senha.</h1>
        <p className="mt-1.5 text-base text-muted">É o último passo: com ela, o portal da <strong className="ph-no-capture text-ink">{order.company}</strong> entra no ar.</p>
      </div>
      <dl className="ph-no-capture flex flex-col gap-1 rounded-[20px] bg-canvas px-5 py-4 text-[15px]">
        <div className="flex flex-wrap gap-x-2"><dt className="text-muted">Endereço:</dt><dd className="font-bold break-all">{key}.{portalDomain()}</dd></div>
        <div className="flex flex-wrap gap-x-2"><dt className="text-muted">Usuário:</dt><dd className="font-bold break-all">{order.email}</dd></div>
      </dl>
      {/* for the browser's password manager, which keeps the two together */}
      <input type="text" name="username" autoComplete="username" value={order.email} readOnly hidden />
      {keyTaken && (
        <Field id="acesso-endereco" label="Outro endereço para o portal">
          <input id="acesso-endereco" value={key} onChange={event => setKey(event.target.value.toLowerCase().replace(/\s/g, '-'))} autoComplete="off" autoCapitalize="none" spellCheck={false} className={cn(field, 'ph-no-capture')} />
        </Field>
      )}
      <Field id="acesso-senha" label="Senha" hint={`Pelo menos ${shortest} caracteres.`}>
        <div className="relative">
          <input id="acesso-senha" type={shown ? 'text' : 'password'} value={password} onChange={event => { setPassword(event.target.value); setError(null); }}
            autoComplete="new-password" aria-describedby={error ? 'acesso-erro' : 'acesso-senha-dica'} className={cn(field, 'ph-no-capture pr-13')} />
          <button type="button" onClick={() => setShown(!shown)} aria-label={shown ? 'Esconder a senha' : 'Mostrar a senha'}
            className="absolute inset-y-0 right-0 grid w-13 place-items-center rounded-[14px] text-muted hover:text-ink focus-visible:outline-2 focus-visible:outline-brand">
            {shown ? <EyeOff aria-hidden="true" className="size-5" /> : <Eye aria-hidden="true" className="size-5" />}
          </button>
        </div>
      </Field>
      {error && <p id="acesso-erro" role="alert" className={errorText}>{error}</p>}
      <button type="submit" disabled={busy} className={button('signal', 'md', 'self-start')}>{busy ? 'Criando o portal…' : 'Criar o portal'} <ArrowRight aria-hidden="true" className="size-[18px]" /></button>
    </form>
  );
}

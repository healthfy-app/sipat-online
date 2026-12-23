import { button } from '../components/ui';

/** What a page of the purchase says when it could not ask for the ways to pay, with the button that asks again. */
export function PaymentsUnreachable({ onRetry }: { onRetry: () => void }) {
  return (
    <div role="alert" className="flex flex-col items-start gap-2.5 rounded-2xl bg-signal-soft p-4 text-sm font-semibold text-signal-ink">
      <p>Não foi possível consultar as formas de pagamento agora. Confira a internet e tente de novo.</p>
      <button type="button" onClick={onRetry} className={button('outline', 'sm')}>Tentar de novo</button>
    </div>
  );
}

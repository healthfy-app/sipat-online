import { ChevronDown, LockKeyhole } from 'lucide-react';
import { useEffect, useRef, useState, type FormEvent, type RefObject } from 'react';
import { Field } from '../checkout/Field';
import { money } from '../checkout/money';
import type { CardTerms, Order } from '../checkout/payment';
import { button, errorText, field, stepTitle } from '../components/ui';
import { cn } from '../lib/cn';
import { digitsOf } from '../lib/forms';
import type { Instead } from './instead';
import { MaskedInput } from './MaskedInput';
import { brandOf, isTestCard, type TypedCard } from './picpay';
import { binOf, codeLength, documentOf, expiryOf, isCode, isHolder, isNumber, maskCode, maskDocument, maskExpiry, maskHolder, maskNumber, printedName } from './rules';

type Errors = Partial<Record<'number' | 'holder' | 'expiry' | 'code' | 'owner', string>>;
const fields: (keyof Errors)[] = ['number', 'holder', 'expiry', 'code', 'owner'];

const input = cn(field, 'disabled:bg-canvas disabled:text-muted');
const whatWentWrong = (problem: unknown, otherwise: string) => (problem instanceof Error && problem.message ? problem.message : otherwise);

/**
 * The card, as the buyer types it. It lives in this form's memory, goes to the gateway when "Pagar" is pressed and is
 * written nowhere: not in the address, not in the browser's storage, not on the site's server. The fields have no name,
 * so even a form that the browser sent by itself would carry nothing. After a try that does not pay, the security code is
 * asked again.
 */
export function CardForm({ purchase, terms, test, notice, heading, onPay, instead }: {
  purchase: Order; terms: CardTerms; test: boolean; notice: string | null; heading: RefObject<HTMLHeadingElement | null>;
  /** Leaves this form when it works, and throws what the buyer should read when it does not. */
  onPay: (card: TypedCard, installments: number) => Promise<void>; instead: Instead;
}) {
  const [number, setNumber] = useState('');
  const [holder, setHolder] = useState('');
  const [expiry, setExpiry] = useState('');
  const [code, setCode] = useState('');
  /** The CPF or CNPJ of whoever the card belongs to. */
  const [owner, setOwner] = useState('');
  const [installments, setInstallments] = useState(1);
  const [brand, setBrand] = useState<string | null>(null);
  const [errors, setErrors] = useState<Errors>({});
  const [refusal, setRefusal] = useState<string | null>(null);
  const [doing, setDoing] = useState<'card' | 'instead' | null>(null);
  const refused = useRef<HTMLParagraphElement>(null);

  // the brand, as the gateway knows it by the first six digits; in test nothing typed leaves the page
  const bin = test ? null : binOf(number);
  useEffect(() => {
    setBrand(null);
    if (!bin) return;
    let current = true;
    brandOf(bin).then(found => { if (current) setBrand(found); }, () => { /* asked again when the card is sent */ });
    return () => { current = false; };
  }, [bin]);

  // what went wrong is read out, and the keyboard goes on from there: the buttons are right below it
  useEffect(() => { if (refusal) refused.current?.focus(); }, [refusal]);

  const pay = async (event: FormEvent) => {
    event.preventDefault();
    if (doing) return;
    const digits = digitsOf(number);
    const ends = expiryOf(expiry);
    const ownerId = documentOf(owner);
    const found: Errors = {};
    if (!isNumber(number) && !(test && isTestCard(digits))) found.number = 'Confira o número do cartão.';
    if (!isHolder(holder)) found.holder = 'Digite o nome como está impresso no cartão.';
    if (!ends) found.expiry = 'Confira a validade: mês e ano, como no cartão.';
    if (!isCode(code, number)) found.code = `São os ${codeLength(number)} números do código de segurança.`;
    if (!ownerId) found.owner = 'Confira o CPF ou CNPJ do titular do cartão.';
    const first = fields.find(item => found[item]);
    if (first || !ends || !ownerId) {
      setErrors(found);
      if (first) document.getElementById(`cartao-${first}`)?.focus();
      return;
    }

    setDoing('card');
    setRefusal(null);
    try {
      await onPay({ number: digits, holder: printedName(holder), document: ownerId, month: ends.month, year: ends.year, code }, installments);
    } catch (problem) {
      // the code is good for one try: whoever tries again types it again
      setCode('');
      setRefusal(whatWentWrong(problem, 'Não foi possível pagar com este cartão. Tente de novo ou pague com Pix.'));
      setDoing(null);
    }
  };

  const leave = async () => {
    if (doing) return;
    setDoing('instead');
    setRefusal(null);
    try {
      await instead.act();
    } catch (problem) {
      setRefusal(whatWentWrong(problem, 'Não foi possível gerar o Pix agora. Tente de novo em instantes.'));
      setDoing(null);
    }
  };

  const clear = (item: keyof Errors) => setErrors(current => (current[item] ? { ...current, [item]: undefined } : current));
  const described = (item: keyof Errors, hint?: boolean) => (errors[item] ? `cartao-${item}-erro` : hint ? `cartao-${item}-dica` : undefined);
  const digitsOfCode = codeLength(number);

  return (
    <form onSubmit={event => void pay(event)} method="post" noValidate className="flex flex-col gap-5 motion-safe:animate-step-next">
      <div>
        <h1 ref={heading} tabIndex={-1} className={stepTitle}>Pague com cartão de crédito</h1>
        <p className="mt-1.5 text-base text-muted">O cartão vai direto para o PicPay, que processa o pagamento. A SIPAT Online não recebe nem guarda o número.</p>
      </div>
      {test && (
        <p className="rounded-2xl bg-canvas p-4 text-sm leading-relaxed text-ink-soft">
          Em teste, o cartão digitado não sai desta página: o site manda ao PicPay um cartão de exemplo da documentação dele. Para simular uma recusa do banco, use o número 4389 3554 3218 5991; para uma falha do PicPay, 4389 3554 3218 5992.
        </p>
      )}
      {notice && <p role="status" className="rounded-2xl bg-signal-soft p-4 text-sm font-semibold text-signal-ink">{notice}</p>}

      {/* while the card is being paid nothing in the form answers: what was sent is what is on the screen */}
      <fieldset disabled={doing !== null} className="flex min-w-0 flex-col gap-5">
        <legend className="sr-only">Dados do cartão</legend>
        {/* the brand goes on the label's line: inside the field it would hide the end of the number on a phone */}
        <Field id="cartao-number" label="Número do cartão" error={errors.number}
          aside={brand && <span aria-hidden="true" className="text-sm font-extrabold text-brand motion-safe:animate-fade">{brand}</span>}>
          <MaskedInput id="cartao-number" value={number} mask={maskNumber}
            onValue={value => { setNumber(value); setCode(current => maskCode(current, value)); clear('number'); }}
            inputMode="numeric" autoComplete="cc-number" autoCorrect="off" spellCheck={false} placeholder="0000 0000 0000 0000"
            aria-invalid={!!errors.number} aria-describedby={described('number')} className={cn(input, 'tabular-nums tracking-[0.04em]')} />
        </Field>
        <Field id="cartao-holder" label="Nome impresso no cartão" error={errors.holder}>
          <input id="cartao-holder" value={holder} onChange={event => { setHolder(maskHolder(event.target.value)); clear('holder'); }}
            autoComplete="cc-name" autoCapitalize="characters" autoCorrect="off" spellCheck={false}
            aria-invalid={!!errors.holder} aria-describedby={described('holder')} className={cn(input, 'uppercase')} />
        </Field>
        <div className="grid gap-5 sm:grid-cols-2">
          <Field id="cartao-expiry" label="Validade" error={errors.expiry}>
            <MaskedInput id="cartao-expiry" value={expiry} mask={maskExpiry} onValue={value => { setExpiry(value); clear('expiry'); }}
              inputMode="numeric" autoComplete="cc-exp" autoCorrect="off" spellCheck={false} placeholder="MM/AA"
              aria-invalid={!!errors.expiry} aria-describedby={described('expiry')} className={cn(input, 'tabular-nums')} />
          </Field>
          <Field id="cartao-code" label="Código de segurança" error={errors.code} hint={`Os ${digitsOfCode} números ${digitsOfCode === 4 ? 'na frente' : 'no verso'} do cartão.`}>
            {/* hidden as it is typed, without being a password: no browser offers to keep it */}
            <MaskedInput id="cartao-code" value={code} mask={value => maskCode(value, number)} onValue={value => { setCode(value); clear('code'); }}
              inputMode="numeric" autoComplete="cc-csc" autoCorrect="off" spellCheck={false}
              aria-invalid={!!errors.code} aria-describedby={described('code', true)} className={cn(input, 'tabular-nums [-webkit-text-security:disc]')} />
          </Field>
        </div>
        <div className="grid gap-5 sm:grid-cols-2">
          <Field id="cartao-owner" label="CPF ou CNPJ do titular" error={errors.owner}>
            <MaskedInput id="cartao-owner" value={owner} mask={maskDocument} onValue={value => { setOwner(value); clear('owner'); }}
              autoComplete="off" autoCapitalize="characters" autoCorrect="off" spellCheck={false}
              aria-invalid={!!errors.owner} aria-describedby={described('owner')} className={cn(input, 'tabular-nums')} />
          </Field>
          {terms.installments > 1 && (
            <Field id="cartao-parcelas" label="Parcelas">
              <div className="relative">
                <select id="cartao-parcelas" value={installments} onChange={event => setInstallments(Number(event.target.value))} className={cn(input, 'cursor-pointer appearance-none pr-11')}>
                  {Array.from({ length: terms.installments }, (_, index) => index + 1).map(count => (
                    <option key={count} value={count}>{count === 1 ? `À vista, ${money(purchase.value)}` : `${count}x de ${money(purchase.value / count)} sem juros`}</option>
                  ))}
                </select>
                <ChevronDown aria-hidden="true" className="pointer-events-none absolute inset-y-0 right-3.5 my-auto size-5 text-muted" />
              </div>
            </Field>
          )}
        </div>

        {refusal && <p ref={refused} tabIndex={-1} role="alert" className={cn(errorText, 'outline-none')}>{refusal}</p>}
        <button type="submit" className={button('signal', 'md', 'self-start')}>
          <LockKeyhole aria-hidden="true" className="size-[18px]" />{doing === 'card' ? 'Pagando…' : `Pagar ${money(purchase.value)}`}
        </button>
        <div className="flex flex-wrap items-center gap-x-4 gap-y-2 text-[15px]">
          <span className="text-muted">Prefere não usar o cartão?</span>
          <button type="button" onClick={() => void leave()}
            className="min-h-11 rounded-lg font-bold text-brand underline underline-offset-4 hover:text-ink focus-visible:outline-2 focus-visible:outline-offset-4 focus-visible:outline-brand disabled:opacity-60">
            {doing === 'instead' ? instead.going : instead.go}
          </button>
        </div>
      </fieldset>
    </form>
  );
}

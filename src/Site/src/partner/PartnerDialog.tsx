import { BadgeCheck, LoaderCircle, ShieldCheck, X } from 'lucide-react';
import { useEffect, useId, useRef, useState, type FormEvent } from 'react';
import { CompanyRecord, useCompanyRecord } from '../checkout/CompanyRecord';
import { Field } from '../checkout/Field';
import { button, field } from '../components/ui';
import { cn } from '../lib/cn';
import { isKey, keyFrom, portalDomain, reservedKeys } from '../lib/address';
import { cnpjKey, isCnpj, isEmail, isPhone, maskCnpj, maskPhone } from '../lib/forms';
import { applyAsPartner, PartnerRefusal } from './apply';
import { limits } from '../lib/limits';

type Key = 'cnpj' | 'name' | 'key' | 'managerName' | 'email' | 'phone' | 'password';
type Errors = Partial<Record<Key, string>>;
const order: Key[] = ['cnpj', 'name', 'key', 'managerName', 'email', 'phone', 'password'];
const empty = { cnpj: '', name: '', key: '', managerName: '', email: '', phone: '', password: '' };

/**
 * "Quero ser parceiro": the reseller's company, the address of its portal and who will manage it, with the password
 * that person will use. Nothing is paid. The platform makes the portal at once and keeps it closed: SIPAT Online approves
 * each partner, and the dialog says so before the form and again once the request is sent.
 */
export function PartnerDialog({ open, onClose }: { open: boolean; onClose: () => void }) {
  const ref = useRef<HTMLDialogElement>(null);
  const id = useId();
  const [data, setData] = useState(empty);
  const typed = useRef({ name: false, key: false });
  const [errors, setErrors] = useState<Errors>({});
  const [busy, setBusy] = useState(false);
  const [failure, setFailure] = useState('');
  const [sent, setSent] = useState<{ email: string; key: string } | null>(null);
  const lookup = useCompanyRecord(data.cnpj, legal => { if (!typed.current.name) setData(current => ({ ...current, name: legal })); });
  const address = typed.current.key ? data.key : keyFrom(data.name);
  const title = useRef<HTMLHeadingElement>(null);
  // the form that had the focus is gone: the confirmation's title takes it, and is read aloud
  useEffect(() => { if (sent) title.current?.focus(); }, [sent]);

  useEffect(() => {
    const dialog = ref.current;
    if (!dialog) return;
    if (open && !dialog.open) {
      // what was typed stays when the dialog is closed by mistake; only a request already sent starts over
      if (sent) {
        setData(empty);
        typed.current = { name: false, key: false };
        setErrors({});
        setSent(null);
      }
      setFailure('');
      dialog.showModal();
    }
    if (!open && dialog.open) dialog.close();
  }, [open]);

  const change = (key: Key, value: string) => {
    if (key === 'name') typed.current.name = value.trim() !== '';
    if (key === 'key') typed.current.key = true;
    setData(current => ({ ...current, [key]: value }));
    setErrors(current => ({ ...current, [key]: undefined }));
    setFailure('');
  };

  const send = async (event: FormEvent) => {
    event.preventDefault();
    if (busy) return;
    const found: Errors = {
      cnpj: !isCnpj(data.cnpj) ? 'Confira o CNPJ da sua empresa.' : undefined,
      name: data.name.trim().length < 2 ? 'Escreva o nome da sua empresa.' : undefined,
      key: !isKey(address) ? (reservedKeys.includes(address) ? 'Esse endereço é da própria plataforma. Escolha outro.' : 'Use letras, números e hífen.') : undefined,
      managerName: data.managerName.trim() ? undefined : 'Escreva o seu nome.',
      email: !isEmail(data.email) ? 'Confira o e-mail.' : undefined,
      phone: !isPhone(data.phone) ? 'Confira o celular, com DDD.' : undefined,
      password: data.password.length < limits.shortestPassword ? `Use pelo menos ${limits.shortestPassword} caracteres.` : undefined,
    };
    setErrors(found);
    const first = order.find(key => found[key]);
    if (first) {
      document.getElementById(`${id}-${first}`)?.focus();
      return;
    }
    setBusy(true);
    setFailure('');
    try {
      await applyAsPartner({ name: data.name.trim(), cnpj: cnpjKey(data.cnpj), key: address, managerName: data.managerName.trim(), email: data.email.trim(), phone: data.phone, password: data.password });
      setSent({ email: data.email.trim(), key: address });
    } catch (problem) {
      if (problem instanceof PartnerRefusal && problem.field) {
        setErrors({ [problem.field]: problem.message });
        document.getElementById(`${id}-${problem.field}`)?.focus();
      } else {
        setFailure(problem instanceof Error ? problem.message : 'Não foi possível enviar o pedido agora.');
      }
    } finally {
      setBusy(false);
    }
  };

  const described = (key: Key) => (errors[key] ? `${id}-${key}-erro` : undefined);
  const input = (key: Key) => ({
    id: `${id}-${key}`, 'aria-invalid': !!errors[key], 'aria-describedby': described(key), className: field,
  });

  return (
    <dialog ref={ref} aria-labelledby={`${id}-title`} onClose={onClose} onClick={event => { if (event.target === event.currentTarget) onClose(); }}
      className="m-auto max-h-[calc(100dvh-2rem)] w-[calc(100%-2rem)] max-w-[600px] overflow-y-auto rounded-[28px] bg-surface p-0 text-ink shadow-[0_40px_100px_-30px_--alpha(var(--color-forest-950)/60%)] backdrop:bg-forest-950/60 backdrop:backdrop-blur-[2px] open:motion-safe:animate-dialog motion-safe:backdrop:animate-backdrop">
      <div className="relative">
        <div className="relative isolate overflow-clip bg-forest-900 px-6 pt-8 pb-7 text-white sm:px-8">
          <div aria-hidden="true" className="pointer-events-none absolute -top-24 -right-16 -z-10 size-72 rounded-full bg-[radial-gradient(closest-side,--alpha(var(--color-signal)/22%),transparent)]" />
          <p className="text-[13px] font-extrabold uppercase tracking-[0.08em] text-signal">Parceiro revendedor</p>
          <h2 ref={title} id={`${id}-title`} tabIndex={-1} className="mt-2 pr-10 outline-none font-display text-[28px] font-extrabold leading-tight tracking-[-0.02em]">
            {sent ? 'Pedido enviado' : 'Revenda a SIPAT Online'}
          </h2>
          <p className="mt-2 max-w-[440px] text-[15px] leading-relaxed text-moss-125">
            {sent ? 'Agora é com a gente.' : 'Sem custo para se cadastrar. Você ganha um portal com a sua marca, a tabela de revenda e uma empresa de demonstração.'}
          </p>
        </div>

        {sent ? (
          <div className="flex flex-col gap-5 p-6 sm:p-8">
            <div className="flex items-start gap-3.5 rounded-[18px] bg-mint-50 p-4.5 motion-safe:animate-caption">
              <BadgeCheck aria-hidden="true" className="mt-0.5 size-6 shrink-0 text-brand" />
              <div className="flex flex-col gap-1.5 text-[15px] leading-relaxed">
                <p className="font-extrabold">A SIPAT Online aprova cada parceiro.</p>
                <p className="text-muted">Recebemos o seu pedido e vamos analisar. Assim que for aprovado, você recebe um e-mail em <strong className="break-words text-ink">{sent.email}</strong> e o seu portal abre.</p>
              </div>
            </div>
            <dl className="flex flex-col gap-2 text-[15px]">
              <div className="flex flex-wrap gap-x-2"><dt className="text-muted">Seu portal:</dt><dd className="font-bold [overflow-wrap:anywhere]">{sent.key}.{portalDomain()}</dd></div>
              <div className="flex flex-wrap gap-x-2"><dt className="text-muted">Você entra com:</dt><dd className="font-bold [overflow-wrap:anywhere]">{sent.email} e a senha que acabou de criar</dd></div>
            </dl>
            <button type="button" onClick={onClose} className={button('dark', 'md')}>Entendi</button>
          </div>
        ) : (
          <form onSubmit={event => void send(event)} noValidate className="flex flex-col gap-5 p-6 sm:p-8">
            <p className="flex items-start gap-3 rounded-[18px] bg-signal-soft p-4 text-sm leading-relaxed text-signal-ink">
              <ShieldCheck aria-hidden="true" className="mt-0.5 size-5 shrink-0" />
              <span><strong>Todo parceiro passa pela aprovação da SIPAT Online.</strong> O portal é criado agora e abre quando o pedido for aprovado; você é avisado por e-mail.</span>
            </p>
            <fieldset className="flex flex-col gap-4">
              <legend className="mb-4 text-[15px] font-extrabold">Sua empresa</legend>
              <Field id={`${id}-cnpj`} label="CNPJ" error={errors.cnpj}>
                <input {...input('cnpj')} value={data.cnpj} onChange={event => change('cnpj', maskCnpj(event.target.value))} placeholder="00.000.000/0000-00"
                  autoComplete="off" autoCapitalize="characters" spellCheck={false} required />
                <CompanyRecord lookup={lookup} />
              </Field>
              <Field id={`${id}-name`} label="Nome da empresa" error={errors.name} hint="É o nome que aparece no seu portal de parceiro.">
                <input {...input('name')} value={data.name} onChange={event => change('name', event.target.value)} autoComplete="organization" maxLength={limits.companyName} required />
              </Field>
              <Field id={`${id}-key`} label="Endereço do seu portal" error={errors.key}>
                <div className={cn('flex h-13 items-center rounded-[14px] border-[1.5px] bg-surface pr-3.5 transition-[border-color,box-shadow] duration-150 focus-within:ring-4',
                  errors.key ? 'border-danger focus-within:ring-danger/15' : 'border-line-strong focus-within:border-brand focus-within:ring-brand/15')}>
                  <input id={`${id}-key`} value={address} onChange={event => change('key', event.target.value.toLowerCase().replace(/\s/g, '-'))}
                    autoComplete="off" autoCapitalize="none" spellCheck={false} placeholder="suaempresa" aria-invalid={!!errors.key} aria-describedby={described('key')}
                    className="h-full min-w-0 flex-1 rounded-[14px] bg-transparent pl-3.5 text-base font-semibold text-ink outline-none placeholder:font-medium placeholder:text-muted/70" />
                  <span className="shrink-0 text-[15px] font-semibold text-muted">.{portalDomain()}</span>
                </div>
              </Field>
            </fieldset>
            <fieldset className="flex flex-col gap-4">
              <legend className="mb-4 text-[15px] font-extrabold">Quem vai cuidar do portal</legend>
              <div className="grid gap-4 sm:grid-cols-2">
                <Field id={`${id}-managerName`} label="Seu nome" error={errors.managerName}>
                  <input {...input('managerName')} value={data.managerName} onChange={event => change('managerName', event.target.value)} autoComplete="name" maxLength={limits.name} required />
                </Field>
                <Field id={`${id}-phone`} label="Celular" error={errors.phone}>
                  <input {...input('phone')} type="tel" inputMode="tel" value={data.phone} onChange={event => change('phone', maskPhone(event.target.value))} autoComplete="tel-national" placeholder="(00) 00000-0000" required />
                </Field>
              </div>
              <Field id={`${id}-email`} label="E-mail" error={errors.email} hint="É com ele que você entra no portal.">
                <input {...input('email')} type="email" value={data.email} onChange={event => change('email', event.target.value)} autoComplete="email" spellCheck={false} maxLength={limits.email} required />
              </Field>
              <Field id={`${id}-password`} label="Crie uma senha" error={errors.password} hint={`Pelo menos ${limits.shortestPassword} caracteres.`}>
                <input {...input('password')} type="password" value={data.password} onChange={event => change('password', event.target.value)} autoComplete="new-password" maxLength={limits.longestPassword} required />
              </Field>
            </fieldset>
            {failure && <p role="alert" className="text-sm font-semibold text-danger">{failure}</p>}
            <button type="submit" disabled={busy} className={button('signal', 'md')}>
              {busy && <LoaderCircle aria-hidden="true" className="size-[18px] motion-safe:animate-spin" />}Enviar pedido de parceria
            </button>
            <p className="-mt-2 text-[13px] leading-relaxed text-muted">Seus dados chegam só à SIPAT Online, para analisar o pedido e falar com você.</p>
          </form>
        )}
        <button type="button" onClick={onClose} aria-label="Fechar"
          className="absolute top-5 right-5 grid size-10 place-items-center rounded-full text-white/80 transition-[background-color,color,scale] duration-150 hover:bg-white/10 hover:text-white active:scale-[0.94] focus-visible:outline-2 focus-visible:outline-signal">
          <X aria-hidden="true" className="size-5" />
        </button>
      </div>
    </dialog>
  );
}

import { useRef, useState, type FormEvent } from 'react';
import { useCompanyRecord } from '../checkout/CompanyRecord';
import { isKey, keyFrom, reservedKeys } from '../lib/address';
import { cnpjKey, isCnpj, isEmail, isPhone } from '../lib/forms';
import { limits } from '../lib/limits';
import { applyAsPartner, PartnerRefusal } from './apply';

export type Key = 'cnpj' | 'name' | 'key' | 'managerName' | 'email' | 'phone' | 'password';
type Errors = Partial<Record<Key, string>>;
const order: Key[] = ['cnpj', 'name', 'key', 'managerName', 'email', 'phone', 'password'];
const empty = { cnpj: '', name: '', key: '', managerName: '', email: '', phone: '', password: '' };

/** What is wrong in the application; `address` is the one shown, which follows the name until it is typed. */
function check(data: typeof empty, address: string): Errors {
  return {
    cnpj: !isCnpj(data.cnpj) ? 'Confira o CNPJ da sua empresa.' : undefined,
    name: data.name.trim().length < 2 ? 'Escreva o nome da sua empresa.' : undefined,
    key: !isKey(address) ? (reservedKeys.includes(address) ? 'Esse endereço é da própria plataforma. Escolha outro.' : 'Use letras, números e hífen.') : undefined,
    managerName: data.managerName.trim() ? undefined : 'Escreva o seu nome.',
    email: !isEmail(data.email) ? 'Confira o e-mail.' : undefined,
    phone: !isPhone(data.phone) ? 'Confira o celular, com DDD.' : undefined,
    password: data.password.length < limits.shortestPassword ? `Use pelo menos ${limits.shortestPassword} caracteres.` : undefined,
  };
}

/** The application of a partner: what was written, what is wrong with it and its sending. `id` starts the ids of its fields. */
export function usePartnerApplication(id: string) {
  const [data, setData] = useState(empty);
  const typed = useRef({ name: false, key: false });
  const [errors, setErrors] = useState<Errors>({});
  const [busy, setBusy] = useState(false);
  const [failure, setFailure] = useState('');
  const [sent, setSent] = useState<{ email: string; key: string } | null>(null);
  const lookup = useCompanyRecord(data.cnpj, legal => { if (!typed.current.name) setData(current => ({ ...current, name: legal })); });
  const address = typed.current.key ? data.key : keyFrom(data.name);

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
    const found = check(data, address);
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

  /** As the dialog opens again. What was typed stays when it is closed by mistake; only a request already sent starts over. */
  const reopen = () => {
    if (sent) {
      setData(empty);
      typed.current = { name: false, key: false };
      setErrors({});
      setSent(null);
    }
    setFailure('');
  };

  return { data, address, lookup, errors, busy, failure, sent, change, send, reopen };
}

import { isKey, reservedKeys } from '../lib/address';
import { isCnpj, isEmail, isPhone } from '../lib/forms';

export type Errors = Partial<Record<'cnpj' | 'company' | 'key' | 'name' | 'email' | 'phone' | 'terms', string>>;

/** The fields in the order the screen shows them: the first one that is wrong takes the focus. */
export const fieldOrder = ['cnpj', 'company', 'key', 'name', 'email', 'phone', 'terms'] as const;

export interface CompanyFields { cnpj: string; company: string; address: string }
export interface AdminFields { name: string; email: string; phone: string; terms: boolean }

/** What is wrong in the first step. In a renewal the company and the address are fixed, and only the CNPJ is asked. */
export function checkCompany({ cnpj, company, address }: CompanyFields, renewal: boolean): Errors {
  const found: Errors = {};
  if (!isCnpj(cnpj)) found.cnpj = 'Confira o CNPJ: são 14 caracteres, e os dois últimos são os dígitos que conferem o número.';
  if (!renewal && !company.trim()) found.company = 'Digite o nome da empresa.';
  if (!renewal && !isKey(address)) found.key = reservedKeys.includes(address) ? 'Esse endereço é da própria plataforma. Escolha outro.' : 'Use letras, números e hífen, sem hífen no começo ou no fim.';
  return found;
}

/** What is wrong in the second step, about who will manage the company. */
export function checkAdmin({ name, email, phone, terms }: AdminFields): Errors {
  const found: Errors = {};
  if (name.trim().length < 2) found.name = 'Digite o nome de quem vai administrar.';
  if (!isEmail(email)) found.email = 'Confira o e-mail: é com ele que você vai entrar.';
  if (!isPhone(phone)) found.phone = 'Digite o celular com DDD.';
  if (!terms) found.terms = 'Para continuar, aceite a política de privacidade.';
  return found;
}

/**
 * What is missing before a step that was reached, as by the browser's "forward" after a field was cleared or the policy
 * unticked: the step to go back to, and what is wrong there.
 */
export function missing(step: 1 | 2 | 3, company: CompanyFields, renewal: boolean, admin: AdminFields): { step: 1 | 2; errors: Errors } | null {
  const first = step > 1 ? checkCompany(company, renewal) : {};
  if (Object.keys(first).length) return { step: 1, errors: first };
  const second = step > 2 ? checkAdmin(admin) : {};
  return Object.keys(second).length ? { step: 2, errors: second } : null;
}

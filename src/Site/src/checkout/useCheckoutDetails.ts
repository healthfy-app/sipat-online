import { useEffect, useRef, useState } from 'react';
import { keyFrom } from '../lib/address';
import { cnpjKey, displayName, isCnpj, maskCnpj } from '../lib/forms';
import { useCompanyRecord } from './CompanyRecord';
import type { Errors } from './checks';
import { isKnownCompany } from './payment';
import { useRenewal } from './RenewalCheckout';

/**
 * What the buyer writes in the checkout, and what is wrong with it: the company (in a renewal, what the server says of it)
 * and who will manage it. It lives here, apart from the steps that show it, so going from one to another loses nothing.
 */
export function useCheckoutDetails(renewalTicket: string | null) {
  const [errors, setErrors] = useState<Errors>({});
  const [cnpj, setCnpj] = useState('');
  const [company, setCompany] = useState('');
  const companyTyped = useRef(false);
  const [key, setKey] = useState('');
  const [keyTyped, setKeyTyped] = useState(false);
  // the Receita's record gives the company a name to start from, unless the visitor already typed one
  const lookup = useCompanyRecord(cnpj, (legal, trade) => { if (!companyTyped.current) setCompany(displayName(legal, trade)); });

  const [name, setName] = useState('');
  const [email, setEmail] = useState('');
  const [phone, setPhone] = useState('');
  const [terms, setTerms] = useState(false);

  const { renewal, fixed, retry } = useRenewal(renewalTicket, data => {
    // the name and the address are the company's; the buyer's own data start from who bought last, and may be changed
    companyTyped.current = true;
    setCompany(data.company);
    setCnpj(data.cnpj ? maskCnpj(data.cnpj) : '');
    setName(data.name ?? '');
    setEmail(data.email ?? '');
  });

  // a returning customer is warned once for each CNPJ that adds up, never for a key pressed, and the purchase goes on either way
  const [knownCnpj, setKnownCnpj] = useState<string | null>(null);
  const askedCnpj = useRef('');
  useEffect(() => {
    if (renewalTicket || !isCnpj(cnpj)) return;
    const asked = cnpjKey(cnpj);
    if (askedCnpj.current === asked) return;
    askedCnpj.current = asked;
    void isKnownCompany(asked).then(known => { if (known && askedCnpj.current === asked) setKnownCnpj(asked); });
  }, [cnpj, renewalTicket]);

  const address = fixed ? fixed.key : keyTyped ? key : keyFrom(company);
  const clear = (field: keyof Errors) => setErrors(current => (current[field] ? { ...current, [field]: undefined } : current));

  return {
    errors, setErrors, clear,
    cnpj, company, address, lookup, name, email, phone, terms,
    known: knownCnpj !== null && isCnpj(cnpj) && cnpjKey(cnpj) === knownCnpj,
    renewal, fixed, retry,
    changeCnpj: (value: string) => { setCnpj(maskCnpj(value)); clear('cnpj'); },
    changeCompany: (value: string) => { setCompany(value); companyTyped.current = true; clear('company'); },
    changeKey: (value: string) => { setKey(value.toLowerCase().replace(/\s/g, '-')); setKeyTyped(true); clear('key'); },
    changeName: (value: string) => { setName(value); clear('name'); },
    changeEmail: (value: string) => { setEmail(value); clear('email'); },
    changePhone: (value: string) => { setPhone(value); clear('phone'); },
    changeTerms: (value: boolean) => { setTerms(value); clear('terms'); },
  };
}

export type CheckoutDetails = ReturnType<typeof useCheckoutDetails>;

/** The id of what a field says under itself, for whoever reads the screen aloud. */
export const describedBy = (errors: Errors, field: keyof Errors, hint?: boolean) =>
  (errors[field] ? `campo-${field}-erro` : hint ? `campo-${field}-dica` : undefined);

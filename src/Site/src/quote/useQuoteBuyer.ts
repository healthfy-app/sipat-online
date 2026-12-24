import { useRef, useState } from 'react';
import { useCompanyRecord } from '../checkout/CompanyRecord';
import { isCnpj, isEmail } from '../lib/forms';
import { noClient, type Client } from './quote';
import { reopened } from './reopened';

export type Errors = { name?: string; email?: string; cnpj?: string };

/** What keeps the quote from being made: the name and the e-mail are required, the CNPJ only has to be right. */
function check(data: Client): Errors {
  return {
    name: data.name.trim() ? undefined : 'Escreva o seu nome.',
    email: !data.email.trim() ? 'Escreva o seu e-mail.' : !isEmail(data.email) ? 'Confira o e-mail.' : undefined,
    cnpj: data.cnpj.trim() && !isCnpj(data.cnpj) ? 'Confira o CNPJ, ou deixe em branco.' : undefined,
  };
}

/** Who asks for the quote, as written in the dialog: it starts from what was typed where the dialog is opened from. */
export function useQuoteBuyer(client: Client) {
  const [data, setData] = useState<Client>(client);
  const companyTyped = useRef(false);
  const written = useRef(new Set<keyof Client>());
  // what the one who opens the dialog knew the time before
  const known = useRef(noClient);
  // the last whole CNPJ the company name in the field stood beside
  const namedFor = useRef('');
  const [errors, setErrors] = useState<Errors>({});
  // the Receita's legal name goes on the quote, unless the buyer wrote one
  const lookup = useCompanyRecord(data.cnpj, legal => { if (!companyTyped.current) setData(current => ({ ...current, company: legal })); });

  /** As the dialog opens. */
  const reopen = () => {
    const shown = reopened(data, client, known.current, written.current);
    known.current = client;
    // a name taken from where it was opened is no longer one typed here
    if (shown.company !== data.company) written.current.delete('company');
    if (isCnpj(shown.cnpj)) namedFor.current = shown.cnpj;
    setData(shown);
    // a name given or written by hand stays; one the Receita filled gives way to another CNPJ
    companyTyped.current = shown.company.trim() !== '' && (shown.company === client.company || written.current.has('company'));
    setErrors({});
  };

  const change = (key: keyof Client, value: string) => {
    if (key === 'company') companyTyped.current = value.trim() !== '';
    // a name not typed here goes with the CNPJ that was there: the Receita's takes its place, and none stays meanwhile
    const another = key === 'cnpj' && !written.current.has('company') && isCnpj(value) && namedFor.current !== '' && value !== namedFor.current;
    if (key === 'cnpj' && !written.current.has('company')) companyTyped.current = false;
    if (key === 'cnpj' && isCnpj(value)) namedFor.current = value;
    written.current.add(key);
    setData(current => ({ ...current, [key]: value, ...(another ? { company: '' } : {}) }));
    if (key !== 'company') setErrors(current => ({ ...current, [key]: undefined }));
  };

  /** Marks what is wrong and gives the first field to go to, or nothing when the quote may be made. */
  const wrong = () => {
    const found = check(data);
    setErrors(found);
    return (['name', 'email', 'cnpj'] as const).find(key => found[key]);
  };

  return { data, errors, lookup, reopen, change, wrong };
}

/** The platform's door for whoever asks to be a partner; the nginx in front of the site passes it to the API. */
const path = '/api/site/partner-requests';

export interface PartnerRequest {
  name: string;
  cnpj: string;
  key: string;
  managerName: string;
  email: string;
  phone: string;
  password: string;
}

/** What the platform refused, in words for the field it is about; `field` is null when it is about no field. */
export class PartnerRefusal extends Error {
  constructor(readonly field: 'key' | 'cnpj' | 'email' | null, message: string) { super(message); }
}

/**
 * Asks SIPAT Online to make the visitor a partner. The platform makes the partner's portal and its manager at once, and
 * leaves both closed until SIPAT Online approves: nothing is paid and nobody gets in before that.
 */
export async function applyAsPartner(request: PartnerRequest): Promise<void> {
  let response: Response;
  try {
    response = await fetch(path, { method: 'POST', headers: { 'Content-Type': 'application/json' }, body: JSON.stringify(request) });
  } catch {
    throw new PartnerRefusal(null, 'Sem conexão com o servidor. Confira a internet e tente de novo.');
  }
  if (response.ok) return;
  const refusal = await response.json().catch(() => null) as { code?: string; detail?: string } | null;
  const code = refusal?.code ?? '';
  // the site's own ceiling says how long to wait; the limit of the route answers with no words
  if (response.status === 429) throw new PartnerRefusal(null, refusal?.detail ?? 'Muitas tentativas seguidas. Espere um minuto e tente de novo.');
  if (code.includes('key')) throw new PartnerRefusal('key', 'Esse endereço já está em uso. Escolha outro.');
  if (code.includes('cnpj')) throw new PartnerRefusal('cnpj', 'Confira o CNPJ.');
  if (code.includes('login') || code.includes('email')) throw new PartnerRefusal('email', 'Confira o e-mail.');
  throw new PartnerRefusal(null, refusal?.detail ?? 'Não foi possível enviar o pedido agora. Tente de novo daqui a pouco.');
}

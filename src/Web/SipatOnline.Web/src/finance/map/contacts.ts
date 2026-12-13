/** The e-mails and the telephones written in a contact, which may have one, the other or both. */
export function contactsOf(text: string | null | undefined): { emails: string[]; phones: string[] } {
  const emails: string[] = (text ?? '').match(/[^\s@·,;]+@[^\s@·,;]+\.[^\s@·,;]+/g) ?? [];
  const rest = emails.reduce((left, email) => left.replace(email, ' , '), text ?? '');
  const phones = (rest.match(/\+?[\d(][\d\s().-]{6,}\d/g) ?? []).map(phone => phone.trim());
  return { emails, phones };
}

export const digitsOf = (phone: string) => phone.replace(/\D/g, '');

/** A Brazilian number as WhatsApp takes it, with the country's code; null when it is not a number with its area code. */
export function whatsappNumber(phone: string): string | null {
  const digits = digitsOf(phone);
  const local = digits.startsWith('55') && digits.length >= 12 ? digits.slice(2) : digits.replace(/^0/, '');
  return /^[1-9][1-9]\d{8,9}$/.test(local) ? `55${local}` : null;
}

/** The telephone to open WhatsApp with: a mobile when there is one, since it is the one that usually has it. */
export const bestPhone = (phones: string[]) => phones.find(phone => whatsappNumber(phone)?.length === 13) ?? phones.find(phone => whatsappNumber(phone)) ?? '';

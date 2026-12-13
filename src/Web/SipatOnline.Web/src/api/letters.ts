import { requestJson } from './http';

export type LetterChannel = 'email' | 'whatsapp';
/** The look of an e-mail: light grey, or opened on dark green. */
export type MailLook = 'gray' | 'forest';

/** What the operation writes to a company of its map: a client, or one it wants as a client. A WhatsApp has no subject. */
export interface CompanyLetterDraft { companyId: string; companyName: string; isClient: boolean; channel: LetterChannel; to: string; subject: string; text: string; look: MailLook }

/** The last time the operation wrote to a company. */
export interface LastLetter { companyId: string; writtenAt: string; channel: LetterChannel; to: string }

/** The last letter to each company that had one, and where a WhatsApp conversation opens. */
export function listLastLetters(): Promise<{ chatAddress: string; last: LastLetter[] }> {
  return requestJson<{ chatAddress: string; last: LastLetter[] }>('/api/platform/company-letters');
}

/** The e-mail as whoever receives it will see it. Nothing leaves. */
export function previewCompanyLetter(draft: CompanyLetterDraft): Promise<{ html: string }> {
  return requestJson<{ html: string }>('/api/platform/company-letters/preview', { method: 'POST', body: JSON.stringify(draft) });
}

/** Sends the e-mail, or writes down a WhatsApp the operator opened. */
export function sendCompanyLetter(draft: CompanyLetterDraft): Promise<LastLetter> {
  return requestJson<LastLetter>('/api/platform/company-letters', { method: 'POST', body: JSON.stringify(draft) });
}

import { request } from './http';

/** How long the link of the e-mail lasts, in minutes: what the server's token provider is set to. */
export const recoveryLinkMinutes = 30;
/** The server's refusal of a link that was used already, is too old or is not of an account of this company. */
export const recoveryLinkSpentCode = 'identity.password.link_spent';

/** "Esqueci minha senha": the answer is the same whether the login exists or not. */
export async function forgotPassword(loginIdentifier: string): Promise<void> {
  await request('/api/identity/password/forgot', { method: 'POST', body: JSON.stringify({ loginIdentifier }) });
}

/** The new password of who came by the link of the e-mail, with the account and the key the link carries. */
export async function chooseNewPassword(userId: string, key: string, newPassword: string): Promise<void> {
  await request('/api/identity/password/new', { method: 'POST', body: JSON.stringify({ userId, key, newPassword }) });
}

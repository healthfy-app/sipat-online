import { json, request, requestJson } from '../http';
import { queryString } from '../query';

// ---------- No chat: ajuda (a pessoa pede à administração), suporte (a administração pede à operação) e perguntas frequentes ----------

/** Whose turn it is: of who answers, of who asked, or nobody's any more. */
export type HelpStatus = 'waiting' | 'answered' | 'closed';
/** `by`: who of the operation wrote it; only the operation knows. */
export interface HelpMessage {
  id: number; side: 'requester' | 'company' | 'operation'; author: string; picture: string | null; mine: boolean; body: string; sentAt: string; by: string | null;
}
export interface HelpReference { id: number; requester: string; subject: string; excerpt: string; status: HelpStatus }
/**
 * A request with its conversation. `asking`: who reads is on the side that asked. `canAnswer`: they are one of those who
 * answer it. `origin`: the person's request the support is about; `support`: what was asked the operation about this one.
 */
export interface HelpThread {
  id: number; subject: string; status: HelpStatus; toOperation: boolean; asking: boolean; canAnswer: boolean; openedAt: string; waitingSince: string | null;
  requester: string; picture: string | null; unit: string | null; sector: string | null; company: string | null; companyId: string;
  page: string | null; device: string | null; origin: HelpReference | null; support: HelpReference | null; articleId: string | null; messages: HelpMessage[];
}
/** A request in a list. `unread`: there is an answer the side that asked has not read. */
export interface HelpRow {
  id: number; subject: string; status: HelpStatus; excerpt: string; requester: string; picture: string | null; unit: string | null; company: string | null;
  companyId: string; toOperation: boolean; openedAt: string; lastMessageAt: string; waitingSince: string | null; unread: boolean;
}
export interface HelpArticle { id: string; question: string; answer: string; subject: string }
/** `page`: the address the person was at; the server keeps it by its name. */
export interface HelpAsk { subject: string; text: string; page?: string | null; device?: string | null; originId?: number | null }
export interface HelpHome { faq: HelpArticle[]; requests: HelpRow[] }

const personHelp = '/api/help';
export const getHelp = (): Promise<HelpHome> => requestJson<HelpHome>(personHelp);
export const askForHelp = (ask: HelpAsk): Promise<HelpThread> => requestJson<HelpThread>(`${personHelp}/requests`, json('POST', ask));
export const getHelpRequest = (id: number): Promise<HelpThread> => requestJson<HelpThread>(`${personHelp}/requests/${id}`);
export const writeHelpRequest = (id: number, text: string): Promise<HelpThread> =>
  requestJson<HelpThread>(`${personHelp}/requests/${id}/messages`, json('POST', { text }));
export const readHelpRequest = (id: number, lastId: number): Promise<unknown> => request(`${personHelp}/requests/${id}/read`, json('POST', { lastId }));
export const closeHelpRequest = (id: number): Promise<HelpThread> => requestJson<HelpThread>(`${personHelp}/requests/${id}/close`, json('POST'));

/** What the people of the company asked; `operation`: who reads is the operation, inside the company. */
export interface HelpDesk { operation: boolean; counts: Record<HelpStatus, number>; items: HelpRow[]; more: boolean }
const helpDesk = '/api/admin/help';
export const listHelpDesk = (query: { view: HelpStatus | 'all'; subject?: string; q?: string; offset?: number }): Promise<HelpDesk> =>
  requestJson<HelpDesk>(`${helpDesk}/requests${queryString({ ...query })}`);
export const getHelpDeskRequest = (id: number): Promise<HelpThread> => requestJson<HelpThread>(`${helpDesk}/requests/${id}`);
export const answerHelpDesk = (id: number, text: string): Promise<HelpThread> =>
  requestJson<HelpThread>(`${helpDesk}/requests/${id}/messages`, json('POST', { text }));
export const closeHelpDesk = (id: number): Promise<HelpThread> => requestJson<HelpThread>(`${helpDesk}/requests/${id}/close`, json('POST'));

/** What the company asked the operation, with the frequent questions of who administers a company. */
export interface CompanySupport { operation: boolean; faq: HelpArticle[]; items: HelpRow[]; more: boolean }
export const listCompanySupport = (query: { view?: 'open' | 'closed' | 'all'; offset?: number } = {}): Promise<CompanySupport> =>
  requestJson<CompanySupport>(`${helpDesk}/support${queryString({ ...query })}`);
export const askForSupport = (ask: HelpAsk): Promise<HelpThread> => requestJson<HelpThread>(`${helpDesk}/support`, json('POST', ask));
export const getCompanySupport = (id: number): Promise<HelpThread> => requestJson<HelpThread>(`${helpDesk}/support/${id}`);
export const writeCompanySupport = (id: number, text: string): Promise<HelpThread> =>
  requestJson<HelpThread>(`${helpDesk}/support/${id}/messages`, json('POST', { text }));
export const readCompanySupport = (id: number, lastId: number): Promise<unknown> => request(`${helpDesk}/support/${id}/read`, json('POST', { lastId }));
export const closeCompanySupport = (id: number): Promise<HelpThread> => requestJson<HelpThread>(`${helpDesk}/support/${id}/close`, json('POST'));

/** The support every company asked for, and what their people asked them (`participants`, with how many of those wait). */
export interface SupportDesk {
  counts: Record<HelpStatus | 'participants', number>; companies: { id: string; name: string }[]; items: HelpRow[]; more: boolean;
}
/** `lately`: what the companies and their people asked in the days the demand of the frequent questions counts. */
export interface SupportQuery { view: HelpStatus | 'participants' | 'lately'; status?: HelpStatus | ''; companyId?: string; subject?: string; q?: string; offset?: number }
const platformHelp = '/api/platform/help';
export const listSupportDesk = (query: SupportQuery): Promise<SupportDesk> => requestJson<SupportDesk>(`${platformHelp}/requests${queryString({ ...query })}`);
export const getSupportAttention = (): Promise<{ waiting: number }> => requestJson(`${platformHelp}/attention`);
export const getSupportRequest = (id: number): Promise<HelpThread> => requestJson<HelpThread>(`${platformHelp}/requests/${id}`);
export const answerSupport = (id: number, text: string): Promise<HelpThread> =>
  requestJson<HelpThread>(`${platformHelp}/requests/${id}/messages`, json('POST', { text }));
export const closeSupport = (id: number): Promise<HelpThread> => requestJson<HelpThread>(`${platformHelp}/requests/${id}/close`, json('POST'));

export type HelpAudience = 'everyone' | 'participants' | 'administration';
export interface HelpArticleRow extends HelpArticle { audience: HelpAudience; published: boolean; updatedAt: string }
export interface HelpArticleDraft { question: string; answer: string; subject: string; audience: HelpAudience; published: boolean; sourceRequestId?: number | null }
/** How much a subject is asked about, by people and by companies, and how many questions are published about it. */
export interface HelpDemand { subject: string; requests: number; fromPeople: number; fromCompanies: number; articles: number }
export interface HelpFaqDesk { items: HelpArticleRow[]; demand: HelpDemand[]; days: number }
export const getFaqDesk = (): Promise<HelpFaqDesk> => requestJson<HelpFaqDesk>(`${platformHelp}/faq`);
export const saveFaq = (id: string | null, draft: HelpArticleDraft): Promise<HelpArticleRow> =>
  requestJson<HelpArticleRow>(`${platformHelp}/faq${id ? `/${id}` : ''}`, json(id ? 'PUT' : 'POST', draft));
export const removeFaq = (id: string): Promise<unknown> => request(`${platformHelp}/faq/${id}`, { method: 'DELETE' });
export const orderFaq = (ids: string[]): Promise<unknown> => request(`${platformHelp}/faq/order`, json('PUT', { ids }));

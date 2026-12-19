import { adminCompany, chatCompanyId, json, manyCompanies, request, requestJson } from './http';

// ---------- Chat da empresa ----------

export interface ChatGroup { id: string; name: string; unread: number; lastId: number }
export interface ChatState {
  available: boolean; accepted: boolean; muted: boolean; moderates: boolean; operation: boolean;
  me: string; myName: string; myPicture: string | null; noticeVersion: number; reports: number; groups: ChatGroup[]; help: ChatHelp;
  /** Reads what was done in the chat of the whole company; a coordinator does not. */
  audits?: boolean;
}
/**
 * The help inside the chat, which every company has, with its groups on or off. `asks`: the person asks the administration
 * of the company; `answers`: they answer people (a coordinator does both, and has no support to ask: `support` is the
 * administration's). `waiting`: people who wait for an answer; `unread`: answers not read (the person's, or the company's
 * support); `open`: what was asked and is not over.
 */
export interface ChatHelp { asks: boolean; answers: boolean; waiting: number; unread: number; open: number; support?: boolean }
export interface ChatMessage {
  id: number; authorId: string; author: string; picture: string | null; mine: boolean; fromOperation: boolean;
  body: string | null; sentAt: string; removed: boolean;
  /** What whoever reads may do about it, and about who wrote it. */
  mayModerate?: boolean; mayMute?: boolean;
}
export interface ChatPage { messages: ChatMessage[]; removed: number[]; more: boolean }
export interface ChatReport {
  id: string; messageId: number; group: string; author: string; authorId: string; body: string; category: string;
  reason: string | null; createdAt: string; removed: boolean; hidden: boolean; mine: boolean; mayMute?: boolean;
}
export interface ChatMuted { userId: string; name: string; reason: string | null; mutedAt: string }
export interface ChatAuditLine { at: string; action: string; actor: string; subject: string }
/** `help`: the people of the company may ask its administration for help, whatever the plan. */
export interface ChatCompanySwitch {
  id: string; name: string; plan: string; inPlan: boolean; enabled: boolean; help: boolean;
  units: { id: string; name: string; enabled: boolean }[];
}
export interface ChatBlockedWord { id: string; word: string }

/** The operation reaches a company's chat through the company's admin routes; everyone else through the company's own address. */
const chatBase = (): string => (chatCompanyId || adminCompany() ? '/api/admin/chat' : '/api/chat');

export const getChatState = (): Promise<ChatState> => requestJson<ChatState>(`${chatBase()}/state`);
export const acceptChatNotice = (): Promise<unknown> => request(`${chatBase()}/accept`, json('POST'));
export function getChatMessages(group: string, range: { after?: number; before?: number } = {}): Promise<ChatPage> {
  const query = new URLSearchParams({ group });
  if (range.after !== undefined) query.set('after', String(range.after));
  if (range.before !== undefined) query.set('before', String(range.before));
  return requestJson<ChatPage>(`${chatBase()}/messages?${query}`);
}
export const sendChatMessage = (group: string, text: string): Promise<ChatMessage> =>
  requestJson<ChatMessage>(`${chatBase()}/messages`, json('POST', { group, text }));
export const markChatRead = (group: string, lastId: number): Promise<unknown> => request(`${chatBase()}/read`, json('POST', { group, lastId }));
export const removeChatMessage = (id: number, reason?: string): Promise<unknown> => request(`${chatBase()}/messages/${id}/remove`, json('POST', { reason }));
export const reportChatMessage = (id: number, category: string): Promise<unknown> => request(`${chatBase()}/messages/${id}/report`, json('POST', { category }));
export const listChatReports = (): Promise<ChatReport[]> => requestJson<ChatReport[]>(`${chatBase()}/reports`);
export const dismissChatReport = (id: string): Promise<unknown> => request(`${chatBase()}/reports/${id}/dismiss`, json('POST'));
export const listChatMuted = (): Promise<ChatMuted[]> => requestJson<ChatMuted[]>(`${chatBase()}/muted`);
export const setChatMuted = (userId: string, muted: boolean, reason?: string): Promise<unknown> =>
  request(`${chatBase()}/muted/${userId}`, json('PUT', { muted, reason }));
export const listChatAudit = (): Promise<ChatAuditLine[]> => requestJson<ChatAuditLine[]>(`${chatBase()}/audit`);

export const listChatCompanies = (): Promise<ChatCompanySwitch[]> => requestJson<ChatCompanySwitch[]>(manyCompanies('/chat/companies'));
export const setChatCompany = (companyId: string, enabled: boolean): Promise<unknown> =>
  request(`/api/platform/chat/companies/${companyId}`, json('PUT', { enabled }));
export const setChatHelp = (companyId: string, enabled: boolean): Promise<unknown> =>
  request(`/api/platform/chat/companies/${companyId}/help`, json('PUT', { enabled }));
export const setChatUnit = (companyId: string, unitId: string, enabled: boolean): Promise<unknown> =>
  request(`/api/platform/chat/companies/${companyId}/units/${unitId}`, json('PUT', { enabled }));
export const listChatWords = (): Promise<ChatBlockedWord[]> => requestJson<ChatBlockedWord[]>('/api/platform/chat/words');
export const addChatWords = (words: string[]): Promise<ChatBlockedWord[]> => requestJson<ChatBlockedWord[]>('/api/platform/chat/words', json('POST', { words }));
export const removeChatWord = (id: string): Promise<unknown> => request(`/api/platform/chat/words/${id}`, { method: 'DELETE' });

export interface ChatExportLine { from: string; to: string; requestedBy: string; reason: string; messages: number; sha256: string; exportedBy: string; exportedAt: string }
export interface ChatExportRequest { from: string; to: string; group: string; requestedBy: string; reason: string; preserve: boolean }
export const listChatExports = (companyId: string): Promise<ChatExportLine[]> => requestJson<ChatExportLine[]>(`/api/platform/chat/companies/${companyId}/exports`);
export async function exportChat(companyId: string, body: ChatExportRequest): Promise<{ blob: Blob; name: string; sha256: string }> {
  const response = await request(`/api/platform/chat/companies/${companyId}/exports`, json('POST', body));
  return { blob: await response.blob(), name: `chat-${body.from}-a-${body.to}.xlsx`, sha256: response.headers.get('X-Content-SHA256') ?? '' };
}
export const releaseChatPreservation = (companyId: string, from: string, to: string): Promise<unknown> =>
  request(`/api/platform/chat/companies/${companyId}/release`, json('POST', { from, to }));

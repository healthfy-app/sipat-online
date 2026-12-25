import {
  askForHelp, askForSupport, answerHelpDesk, answerSupport, closeCompanySupport, closeHelpDesk, closeHelpRequest, closeSupport, getCompanySupport, getHelp, getHelpDeskRequest,
  getHelpRequest, getSupportRequest, listCompanySupport, readCompanySupport, readHelpRequest, writeCompanySupport, writeHelpRequest,
  type HelpArticle, type HelpAsk, type HelpRow, type HelpThread,
} from '@/api';
import { companySubjects, personSubjects, type HelpSubject } from './subjects';

/** How the conversation of a request is reached, from whichever side of it. */
export interface HelpTalk {
  get: (id: number) => Promise<HelpThread>;
  send: (id: number, text: string) => Promise<HelpThread>;
  close: (id: number) => Promise<HelpThread>;
  /** The side that asked says how far it has read. */
  read?: (id: number, lastId: number) => Promise<unknown>;
}

/** Who asks and whom: a person asks the administration of their company, the administration asks the operation. */
export interface AskKind {
  id: 'ask' | 'support';
  subjects: HelpSubject[];
  title: string;
  subtitle: string;
  question: string;
  yours: string;
  /** Who reads what is written, said where one writes. */
  reads: string;
  load: () => Promise<{ faq: HelpArticle[]; requests: HelpRow[] }>;
  open: (ask: HelpAsk) => Promise<HelpThread>;
  talk: HelpTalk;
}

export const askKind: AskKind = {
  id: 'ask',
  subjects: personSubjects,
  title: 'Pedir ajuda',
  subtitle: 'À administração da sua empresa',
  question: 'Com o que você precisa de ajuda?',
  yours: 'Seus pedidos',
  reads: 'Só a administração da sua empresa, quem coordena a sua unidade e a equipe da SIPAT Online leem. Se a sua empresa contratou por um parceiro da SIPAT Online, a equipe desse parceiro também lê.',
  load: () => getHelp(),
  open: ask => askForHelp(ask),
  talk: {
    get: id => getHelpRequest(id), send: (id, text) => writeHelpRequest(id, text), close: id => closeHelpRequest(id), read: (id, lastId) => readHelpRequest(id, lastId),
  },
};

/** A coordinator asks who is above them: what they ask is not read by who coordinates with them. */
export const coordinatorAskKind: AskKind = {
  ...askKind,
  subtitle: 'Ao administrador da sua empresa',
  reads: 'Só os administradores da sua empresa e a equipe da SIPAT Online leem. Se a sua empresa contratou por um parceiro da SIPAT Online, a equipe desse parceiro também lê.',
};

export const supportKind: AskKind = {
  id: 'support',
  subjects: companySubjects,
  title: 'Suporte SIPAT Online',
  subtitle: 'Fale com a nossa equipe',
  question: 'Com o que a sua empresa precisa de ajuda?',
  yours: 'Pedidos da empresa',
  reads: 'Quem responde é a equipe da SIPAT Online. Todos os administradores da empresa acompanham.',
  load: async () => { const { faq, items } = await listCompanySupport(); return { faq, requests: items }; },
  open: ask => askForSupport(ask),
  talk: {
    get: id => getCompanySupport(id), send: (id, text) => writeCompanySupport(id, text), close: id => closeCompanySupport(id), read: (id, lastId) => readCompanySupport(id, lastId),
  },
};

/** The administration answering a person of the company. */
export const deskTalk: HelpTalk = { get: id => getHelpDeskRequest(id), send: (id, text) => answerHelpDesk(id, text), close: id => closeHelpDesk(id) };

/** The operation answering a company. */
export const operationTalk: HelpTalk = { get: id => getSupportRequest(id), send: (id, text) => answerSupport(id, text), close: id => closeSupport(id) };

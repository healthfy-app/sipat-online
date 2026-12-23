import type { ChatState } from '@/api';

/** The help of a server that does not know it yet: the page of a new version may ask one that is still the old one. */
export const noHelp: ChatState['help'] = { asks: false, answers: false, waiting: 0, unread: 0, open: 0 };

/** Has the operation to ask: the administration does. A server that does not say it yet knows no coordinator, who answers and asks. */
export const hasSupport = ({ support, answers, asks }: ChatState['help']): boolean => support ?? (answers && !asks);

/** What is new in the help: answers to read and, for the administration, people to answer. */
export const helpNews = (state: ChatState): number => state.help.unread + state.help.waiting;


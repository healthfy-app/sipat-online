import type { HelpArticle, HelpRow, HelpStatus } from '@/api';

/** The longest message the server keeps (HelpRules.MaximumLength). */
export const MAXIMUM = 2000;

/** Whose turn it is, as who asked reads it and as who answers does. */
export const askedStatus: Record<HelpStatus, string> = { waiting: 'Esperando resposta', answered: 'Respondido', closed: 'Encerrado' };
export const answeringStatus: Record<HelpStatus, string> = { waiting: 'Esperando você', answered: 'Respondido', closed: 'Encerrado' };

export const plural = (count: number, one: string, many: string): string => `${count.toLocaleString('pt-BR')} ${count === 1 ? one : many}`;

/** How many requests come at a time (HelpRules.PageSize). */
const PAGE = 30;

/** The first page again, as it is now, keeping what was brought after it: a list one is reading further down does not jump back. */
export const refreshed = (current: HelpRow[], first: HelpRow[]): HelpRow[] =>
  [...first, ...current.slice(PAGE).filter(item => !first.some(known => known.id === item.id))];

/** The next page after what there is. */
export const followed = (current: HelpRow[], next: HelpRow[]): HelpRow[] => [...current, ...next.filter(item => !current.some(known => known.id === item.id))];

/** The last one that is so. */
export function lastOf<T>(items: T[], is: (item: T) => boolean): T | undefined {
  for (let index = items.length - 1; index >= 0; index -= 1) if (is(items[index])) return items[index];
  return undefined;
}

/** How long ago, short enough for the corner of a row: "agora", "há 5 min", "há 3 h", "há 2 dias". */
export function ago(iso: string, now: Date = new Date()): string {
  const minutes = Math.max(0, Math.floor((now.getTime() - new Date(iso).getTime()) / 60_000));
  if (minutes < 1) return 'agora';
  if (minutes < 60) return `há ${minutes} min`;
  const hours = Math.floor(minutes / 60);
  if (hours < 24) return `há ${hours} h`;
  return `há ${plural(Math.floor(hours / 24), 'dia', 'dias')}`;
}

/** Waiting for more than a day: it shows, so it does not get forgotten. */
export const late = (iso: string | null, now: Date = new Date()): boolean => iso !== null && now.getTime() - new Date(iso).getTime() > 24 * 60 * 60_000;

const browsers: [RegExp, string][] = [
  [/SamsungBrowser\/(\d+)/, 'Samsung Internet'], [/Edg(?:A|iOS)?\/(\d+)/, 'Edge'], [/OPR\/(\d+)/, 'Opera'], [/(?:Firefox|FxiOS)\/(\d+)/, 'Firefox'],
  [/(?:Chrome|CriOS)\/(\d+)/, 'Chrome'], [/Version\/(\d+)[\d.]* (?:Mobile\/\S+ )?Safari/, 'Safari'],
];
const systems: [RegExp, string][] = [
  [/Android (\d+)/, 'Android'], [/(?:iPhone|iPad|iPod).*? OS (\d+)/, 'iOS'], [/Windows NT/, 'Windows'], [/Mac OS X/, 'macOS'], [/CrOS/, 'ChromeOS'], [/Linux/, 'Linux'],
];
const named = (agent: string, list: [RegExp, string][]): string | null => {
  for (const [pattern, name] of list) {
    const found = pattern.exec(agent);
    if (found) return found[1] ? `${name} ${found[1]}` : name;
  }
  return null;
};

/** What the person is using, in words: it goes with the request, and the screen says that it does. */
export function deviceOf(agent: string, screen: { width: number; height: number }, version: string): string {
  return [named(agent, browsers), named(agent, systems), `tela ${Math.round(screen.width)}×${Math.round(screen.height)}`, version && `versão ${version}`].filter(Boolean).join(', ');
}

export const thisDevice = (): string => deviceOf(navigator.userAgent, { width: window.innerWidth, height: window.innerHeight },
  ((import.meta.env.VITE_APP_VERSION as string | undefined) ?? '').trim());

const plain = (text: string): string => text.normalize('NFD').replace(/\p{M}/gu, '').toLocaleLowerCase('pt-BR');

/** The questions whose words are all there, whatever the accents. Nothing searched: all of them. */
export function searchFaq<T extends Pick<HelpArticle, 'question' | 'answer'>>(items: T[], search: string): T[] {
  const words = plain(search).split(/\s+/).filter(Boolean);
  return words.length === 0 ? items : items.filter(item => { const text = plain(`${item.question} ${item.answer}`); return words.every(word => text.includes(word)); });
}

import { X } from 'lucide-react';
import { useCallback, useEffect, useRef, useState, type FormEvent } from 'react';
import {
  addChatWords, listChatCompanies, listChatWords, removeChatWord, setChatCompany, setChatHelp, setChatUnit,
  type ChatBlockedWord, type ChatCompanySwitch,
} from '@/api';
import { Button } from '@/components/ui/button';
import { Page, PageHeader } from '@/components/ui/page';
import { finder } from '@/lib/search';
import { cn } from '@/lib/utils';
import { ChatExports, ChatLaw } from './ChatLawPage';
import ChatReader from './ChatReader';
import { FaqPanel } from './help/FaqPanel';
import { SupportReader } from './help/SupportReader';

const message = (error: unknown): string => (error instanceof TypeError ? 'Sem conexão com o servidor. Confira a internet e tente de novo.'
  : error instanceof Error ? error.message : 'Não foi possível concluir. Tente de novo.');

function Switch({ checked, disabled, label, onChange }: { checked: boolean; disabled?: boolean; label: string; onChange: (next: boolean) => void }) {
  return (
    <button aria-checked={checked} aria-label={label} className="flex min-h-0 shrink-0 cursor-pointer items-center gap-2 rounded-full border-0 bg-transparent p-1 disabled:cursor-not-allowed disabled:opacity-40 focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-ring"
      disabled={disabled} onClick={() => onChange(!checked)} role="switch" type="button">
      <span className={cn('w-16 text-right text-xs font-semibold', checked ? 'text-[#14694b]' : 'text-muted-foreground')}>{checked ? 'Ligado' : 'Desligado'}</span>
      {/* the track is a plain block with its own measures: the old screens' rules for buttons do not reach it */}
      <span className={cn('relative block h-5 w-9 rounded-full transition-colors duration-200', checked ? 'bg-[#14694b]' : 'bg-input')}>
        <span className={cn('absolute top-0.5 left-0.5 block size-4 rounded-full bg-white shadow-panel transition-transform duration-200 ease-out-soft', checked && 'translate-x-4')} />
      </span>
    </button>
  );
}

/**
 * The chat for the operation: the support the companies ask for and the frequent questions, the groups of every company,
 * which companies and units have it, and the words nobody gets through.
 */
export default function ChatOperationPage() {
  const [companies, setCompanies] = useState<ChatCompanySwitch[] | null>(null);
  const [words, setWords] = useState<ChatBlockedWord[] | null>(null);
  const [text, setText] = useState('');
  const [error, setError] = useState('');
  const [search, setSearch] = useState('');
  const [tab, setTab] = useState<'support' | 'faq' | 'read' | 'switches' | 'words' | 'export' | 'law'>('support');

  // two clicks in a row ask twice: only the answers of the last reading reach the screen
  const lastLoad = useRef(0);
  const load = useCallback(() => {
    const asked = ++lastLoad.current;
    const latest = <T,>(show: (value: T) => void) => (value: T) => { if (asked === lastLoad.current) show(value); };
    const failed = latest((failure: unknown) => setError(message(failure)));
    listChatCompanies().then(latest(setCompanies), failed);
    listChatWords().then(latest(setWords), failed);
  }, []);
  useEffect(load, [load]);

  // what is being sent, by the switch or button that sent it: a second click on it waits for the first to finish
  const [sending, setSending] = useState<ReadonlySet<string>>(new Set());
  const inFlight = useRef(new Set<string>());
  const act = async (key: string, action: () => Promise<unknown>) => {
    if (inFlight.current.has(key)) return;
    inFlight.current.add(key); setSending(new Set(inFlight.current));
    setError('');
    try { await action(); } catch (failure) { setError(message(failure)); } finally { inFlight.current.delete(key); setSending(new Set(inFlight.current)); }
    load();
  };
  const add = (event: FormEvent) => {
    event.preventDefault();
    const list = text.split(/[\n,;]+/).map(word => word.trim()).filter(Boolean);
    if (list.length === 0) return;
    void act('words', async () => { await addChatWords(list); setText(''); });
  };
  // "donima" finds Dônima: the search ignores accents and capitals
  const found = finder(search);
  const shown = (companies ?? []).filter(company => found([company.name]));

  return (
    <Page>
      <PageHeader description="Atenda ao suporte das empresas, escreva as perguntas frequentes, acompanhe os grupos e decida onde o chat fica ligado." eyebrow="Operação" title="Chat" />
      {error && <p className="m-0 rounded-lg bg-destructive-soft px-4 py-3 text-sm text-destructive" role="alert">{error}</p>}

      <div className="flex flex-wrap gap-1 rounded-xl bg-card p-1.5 shadow-card" role="tablist">
        {([['support', 'Suporte'], ['faq', 'Perguntas frequentes'], ['read', 'Conversas'], ['switches', 'Empresas e unidades'], ['words', 'Palavras bloqueadas'], ['export', 'Exportar'], ['law', 'LGPD e conduta']] as const).map(([id, label]) => (
          <button aria-selected={tab === id} className={cn('min-h-9 cursor-pointer rounded-lg border-0 bg-transparent px-4 text-sm font-semibold text-muted-foreground transition-colors hover:bg-accent',
            tab === id && 'bg-accent text-accent-foreground')} key={id} onClick={() => setTab(id)} role="tab" type="button">{label}</button>
        ))}
      </div>

      {tab === 'support' && <SupportReader />}
      {tab === 'faq' && <FaqPanel />}

      {tab === 'read' && (companies === null ? <p className="m-0 text-sm text-muted-foreground">Carregando…</p> : <ChatReader companies={companies} />)}

      {tab === 'export' && companies && <ChatExports companies={companies} />}
      {tab === 'law' && <ChatLaw />}

      {tab === 'switches' && <section aria-labelledby="chat-companies" className="grid gap-3 rounded-xl bg-card p-5 shadow-card">
        <div className="flex flex-wrap items-end justify-between gap-3">
          <div className="grid gap-1">
            <h2 className="m-0 text-lg font-semibold tracking-tight" id="chat-companies">Empresas</h2>
            <p className="m-0 max-w-3xl text-sm text-muted-foreground">Os grupos do chat fazem parte do plano Diamante e começam desligados. Ligada a empresa, cada unidade ativa ganha o seu; desligue as que ficam de fora. Os pedidos de ajuda, do participante ao administrador da empresa, começam ligados em todos os planos. O suporte do administrador fica sempre ligado.</p>
          </div>
          <input aria-label="Buscar empresa" className="h-9 w-56 rounded-lg border border-border bg-card px-3 text-sm outline-none focus:border-primary max-sm:w-full"
            onChange={event => setSearch(event.target.value)} placeholder="Buscar empresa" type="search" value={search} />
        </div>
        {companies === null ? <p className="m-0 text-sm text-muted-foreground">Carregando…</p> : shown.length === 0 ? <p className="m-0 text-sm text-muted-foreground">Nenhuma empresa encontrada.</p> : (
          <ul className="m-0 grid list-none gap-2 p-0">
            {shown.map(company => (
              <li className="grid gap-2 rounded-lg border border-border p-3.5" key={company.id}>
                <div className="flex flex-wrap items-center gap-x-6 gap-y-2">
                  <span className="grid min-w-0 flex-1 basis-56">
                    <strong className="truncate text-[0.9375rem]">{company.name}</strong>
                    <span className="text-xs text-muted-foreground">Plano {company.plan}{company.inPlan ? '' : ' · os grupos do chat não fazem parte deste plano'}</span>
                  </span>
                  <span className="flex items-center gap-1 text-[0.8125rem] font-medium text-muted-foreground">Pedidos de ajuda
                    <Switch checked={company.help} disabled={sending.has(`help:${company.id}`)} label={`Pedidos de ajuda da empresa ${company.name}`} onChange={next => void act(`help:${company.id}`, () => setChatHelp(company.id, next))} />
                  </span>
                  <span className="flex items-center gap-1 text-[0.8125rem] font-medium text-muted-foreground">Grupos do chat
                    <Switch checked={company.enabled} disabled={(!company.inPlan && !company.enabled) || sending.has(`company:${company.id}`)} label={`Grupos do chat da empresa ${company.name}`}
                      onChange={next => void act(`company:${company.id}`, () => setChatCompany(company.id, next))} />
                  </span>
                </div>
                {company.enabled && company.units.length > 0 && (
                  <ul className="m-0 grid list-none gap-1.5 border-t border-border p-0 pt-2.5 sm:grid-cols-2">
                    {company.units.map(unit => (
                      <li className="flex items-center gap-3 rounded-md bg-secondary px-3 py-2" key={unit.id}>
                        <span className="min-w-0 flex-1 truncate text-sm">{unit.name}</span>
                        <Switch checked={unit.enabled} disabled={sending.has(`unit:${unit.id}`)} label={`Grupo da unidade ${unit.name}`} onChange={next => void act(`unit:${unit.id}`, () => setChatUnit(company.id, unit.id, next))} />
                      </li>
                    ))}
                  </ul>
                )}
              </li>
            ))}
          </ul>
        )}
      </section>}

      {tab === 'words' && <section aria-labelledby="chat-words" className="grid gap-3 rounded-xl bg-card p-5 shadow-card">
        <div className="grid gap-1">
          <h2 className="m-0 text-lg font-semibold tracking-tight" id="chat-words">Palavras bloqueadas</h2>
          <p className="m-0 text-sm text-muted-foreground">
            Vale para o chat e para os comentários dos vídeos, em todas as empresas. Um texto com uma destas palavras não é enviado, mesmo escrito com acento, letra repetida,
            número no lugar de letra ou letras separadas. Palavras de até quatro letras bloqueiam só quando aparecem inteiras.
          </p>
        </div>
        <form className="flex items-start gap-2 max-sm:flex-col" onSubmit={add}>
          <textarea aria-label="Palavras para bloquear" className="min-h-18 flex-1 rounded-lg border border-border bg-card px-3 py-2 font-sans text-sm outline-none focus:border-primary max-sm:w-full"
            onChange={event => setText(event.target.value)} placeholder="Uma palavra por linha, ou separadas por vírgula" value={text} />
          <Button disabled={text.trim().length === 0 || sending.has('words')} type="submit">{sending.has('words') ? 'Bloqueando…' : 'Bloquear'}</Button>
        </form>
        {words === null ? <p className="m-0 text-sm text-muted-foreground">Carregando…</p> : words.length === 0
          ? <p className="m-0 text-sm text-muted-foreground">Nenhuma palavra bloqueada ainda.</p>
          : (
            <ul className="m-0 flex list-none flex-wrap gap-1.5 p-0">
              {words.map(word => (
                <li className="flex items-center gap-1 rounded-full bg-secondary py-1 pr-1 pl-3 text-sm" key={word.id}>
                  {word.word}
                  <button aria-label={`Liberar a palavra ${word.word}`} className="grid size-6 cursor-pointer place-items-center rounded-full border-0 bg-transparent p-0 text-muted-foreground hover:bg-border hover:text-foreground focus-visible:outline-2 focus-visible:outline-ring"
                    disabled={sending.has(`word:${word.id}`)} onClick={() => void act(`word:${word.id}`, () => removeChatWord(word.id))} type="button"><X aria-hidden="true" className="size-3.5" /></button>
                </li>
              ))}
            </ul>
          )}
      </section>}
    </Page>
  );
}

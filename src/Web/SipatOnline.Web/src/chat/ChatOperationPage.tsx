import { Bell, BellOff, MessageCircle, X } from 'lucide-react';
import { useCallback, useEffect, useState, type FormEvent } from 'react';
import {
  addChatWords, getChatState, listChatCompanies, listChatWords, readChatOfCompany, removeChatWord, setChatCompany, setChatHelp, setChatUnit,
  type ChatBlockedWord, type ChatCompanySwitch, type ChatGroup, type ChatState,
} from '@/api';
import { Button } from '@/components/ui/button';
import { Page, PageHeader } from '@/components/ui/page';
import { cn } from '@/lib/utils';
import { ChatExports, ChatLaw } from './ChatLawPage';
import { useChatSound } from './chatSound';
import { Conversation, Moderation } from './ChatWidget';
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
 * The operation reads and answers the group chats of every company, on a wide screen: the companies with the chat
 * on, the groups of the one chosen (the general one and one per unit), and the conversation.
 */
function Reader({ companies }: { companies: ChatCompanySwitch[] }) {
  const on = companies.filter(company => company.enabled && company.inPlan);
  const [companyId, setCompanyId] = useState<string | null>(on[0]?.id ?? null);
  const [state, setState] = useState<ChatState | null>(null);
  const [group, setGroup] = useState<ChatGroup | null>(null);
  const [moderating, setModerating] = useState(false);
  const sound = useChatSound(state, moderating || !group ? null : group.id);

  useEffect(() => {
    readChatOfCompany(companyId);
    setState(null);
    setGroup(null);
    if (!companyId) return undefined;
    let alive = true;
    const load = () => getChatState().then(next => {
      if (!alive) return;
      setState(next);
      setGroup(current => current ?? next.groups[0] ?? null);
    }, () => undefined);
    void load();
    const timer = window.setInterval(() => { if (!document.hidden || sound.on) void load(); }, 20_000);
    return () => { alive = false; window.clearInterval(timer); readChatOfCompany(null); };
  }, [companyId, sound.on]);

  if (on.length === 0) {
    return <p className="m-0 rounded-xl bg-card p-8 text-center text-sm text-muted-foreground shadow-card">Nenhuma empresa está com o chat ligado. Ligue em “Empresas e unidades”.</p>;
  }
  const item = 'flex min-h-11 w-full cursor-pointer items-center gap-2 rounded-lg border-0 bg-transparent px-3 py-2 text-left text-sm text-foreground transition-colors hover:bg-accent focus-visible:outline-2 focus-visible:outline-ring';
  const picked = 'bg-accent font-semibold text-accent-foreground';
  return (
    <section aria-label="Conversas das empresas" className="grid h-[calc(100dvh-15rem)] min-h-112 grid-cols-[14rem_14rem_minmax(0,1fr)] overflow-hidden rounded-xl bg-card shadow-card max-[980px]:h-auto max-[980px]:grid-cols-1">
      <nav aria-label="Empresas com o chat ligado" className="grid content-start gap-0.5 overflow-y-auto border-r border-border p-2 max-[980px]:max-h-44 max-[980px]:border-r-0 max-[980px]:border-b">
        <p className="m-0 px-3 py-1.5 text-[0.6875rem] font-bold uppercase tracking-[0.08em] text-muted-foreground">Empresas</p>
        {on.map(company => (
          <button aria-current={company.id === companyId} className={cn(item, company.id === companyId && picked)} key={company.id} onClick={() => setCompanyId(company.id)} type="button">
            <span className="truncate">{company.name}</span>
          </button>
        ))}
      </nav>
      <nav aria-label="Grupos da empresa" className="grid content-start gap-0.5 overflow-y-auto border-r border-border p-2 max-[980px]:max-h-44 max-[980px]:border-r-0 max-[980px]:border-b">
        <div className="flex items-center justify-between">
          <p className="m-0 px-3 py-1.5 text-[0.6875rem] font-bold uppercase tracking-[0.08em] text-muted-foreground">Grupos</p>
          <button aria-label={sound.on ? 'Desligar o som do chat' : 'Ligar o som do chat'} className="grid size-8 cursor-pointer place-items-center rounded-full border-0 bg-transparent p-0 text-muted-foreground transition-colors hover:bg-accent hover:text-foreground focus-visible:outline-2 focus-visible:outline-ring"
            onClick={() => { sound.toggle(); }} title={sound.on ? 'Som ligado' : 'Som desligado'} type="button">
            {sound.on ? <Bell aria-hidden="true" className="size-4" /> : <BellOff aria-hidden="true" className="size-4" />}
          </button>
        </div>
        <button aria-pressed={moderating} className={cn(item, moderating && picked)} disabled={state === null} onClick={() => setModerating(true)} type="button">Moderação{state && state.reports > 0 ? ` (${state.reports})` : ''}</button>
        {state === null && <p className="m-0 px-3 py-2 text-sm text-muted-foreground">Carregando…</p>}
        {state?.groups.map(entry => (
          <button aria-current={entry.id === group?.id} className={cn(item, entry.id === group?.id && picked)} key={entry.id} onClick={() => { setGroup(entry); setModerating(false); }} type="button">
            <MessageCircle aria-hidden="true" className="size-4 shrink-0" />
            <span className="min-w-0 flex-1 truncate">{entry.name}</span>
            {entry.unread > 0 && entry.id !== group?.id && <span className="rounded-full bg-[#14694b] px-1.5 py-0.5 text-[0.6875rem] font-bold leading-none text-white">{entry.unread > 99 ? '99+' : entry.unread}</span>}
          </button>
        ))}
      </nav>
      <div className="flex min-h-0 min-w-0 flex-col max-[980px]:h-128">
        {state && moderating ? <Moderation key={companyId} onChanged={() => getChatState().then(setState)} /> : state && group
          ? (
            <>
              <header className="grid gap-0.5 border-b border-border px-4 py-3">
                <strong className="text-[0.9375rem]">{group.name}</strong>
                <span className="text-xs text-muted-foreground">{group.id === 'geral' ? 'Toda a empresa' : 'Grupo da unidade'} · você escreve como Equipe SIPAT Online, e a sua entrada fica na auditoria da empresa</span>
              </header>
              <Conversation group={group} key={`${companyId}:${group.id}`} state={state} />
            </>
          )
          : <p className="m-auto text-sm text-muted-foreground">Escolha um grupo.</p>}
      </div>
    </section>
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

  const load = useCallback(() => {
    listChatCompanies().then(setCompanies, failure => setError(message(failure)));
    listChatWords().then(setWords, failure => setError(message(failure)));
  }, []);
  useEffect(load, [load]);

  const act = async (action: () => Promise<unknown>) => {
    setError('');
    try { await action(); } catch (failure) { setError(message(failure)); }
    load();
  };
  const add = (event: FormEvent) => {
    event.preventDefault();
    const list = text.split(/[\n,;]+/).map(word => word.trim()).filter(Boolean);
    if (list.length === 0) return;
    void act(async () => { await addChatWords(list); setText(''); });
  };
  const shown = (companies ?? []).filter(company => company.name.toLocaleLowerCase('pt-BR').includes(search.trim().toLocaleLowerCase('pt-BR')));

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

      {tab === 'read' && (companies === null ? <p className="m-0 text-sm text-muted-foreground">Carregando…</p> : <Reader companies={companies} />)}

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
                    <Switch checked={company.help} label={`Pedidos de ajuda da empresa ${company.name}`} onChange={next => void act(() => setChatHelp(company.id, next))} />
                  </span>
                  <span className="flex items-center gap-1 text-[0.8125rem] font-medium text-muted-foreground">Grupos do chat
                    <Switch checked={company.enabled} disabled={!company.inPlan && !company.enabled} label={`Grupos do chat da empresa ${company.name}`}
                      onChange={next => void act(() => setChatCompany(company.id, next))} />
                  </span>
                </div>
                {company.enabled && company.units.length > 0 && (
                  <ul className="m-0 grid list-none gap-1.5 border-t border-border p-0 pt-2.5 sm:grid-cols-2">
                    {company.units.map(unit => (
                      <li className="flex items-center gap-3 rounded-md bg-secondary px-3 py-2" key={unit.id}>
                        <span className="min-w-0 flex-1 truncate text-sm">{unit.name}</span>
                        <Switch checked={unit.enabled} label={`Grupo da unidade ${unit.name}`} onChange={next => void act(() => setChatUnit(company.id, unit.id, next))} />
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
          <Button disabled={text.trim().length === 0} type="submit">Bloquear</Button>
        </form>
        {words === null ? <p className="m-0 text-sm text-muted-foreground">Carregando…</p> : words.length === 0
          ? <p className="m-0 text-sm text-muted-foreground">Nenhuma palavra bloqueada ainda.</p>
          : (
            <ul className="m-0 flex list-none flex-wrap gap-1.5 p-0">
              {words.map(word => (
                <li className="flex items-center gap-1 rounded-full bg-secondary py-1 pr-1 pl-3 text-sm" key={word.id}>
                  {word.word}
                  <button aria-label={`Liberar a palavra ${word.word}`} className="grid size-6 cursor-pointer place-items-center rounded-full border-0 bg-transparent p-0 text-muted-foreground hover:bg-border hover:text-foreground focus-visible:outline-2 focus-visible:outline-ring"
                    onClick={() => void act(() => removeChatWord(word.id))} type="button"><X aria-hidden="true" className="size-3.5" /></button>
                </li>
              ))}
            </ul>
          )}
      </section>}
    </Page>
  );
}

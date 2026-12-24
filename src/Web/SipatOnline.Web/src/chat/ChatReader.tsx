import { Bell, BellOff, MessageCircle } from 'lucide-react';
import { useEffect, useState } from 'react';
import { getChatState, readChatOfCompany, type ChatCompanySwitch, type ChatGroup, type ChatState } from '@/api';
import { cn } from '@/lib/utils';
import { useChatSound } from './chatSound';
import { Conversation } from './Conversation';
import { Moderation } from './Moderation';

/**
 * The group chats of many companies, on a wide screen: the companies with the chat on, the groups of the one chosen
 * (the general one and one per unit), and the conversation. The operation reads, answers and moderates them; a partner's
 * manager (and the operation seeing as one) only reads (`readOnly`): no moderation, nothing to write.
 */
export default function ChatReader({ companies, readOnly = false }: { companies: ChatCompanySwitch[]; readOnly?: boolean }) {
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
    return <p className="m-0 rounded-xl bg-card p-8 text-center text-sm text-muted-foreground shadow-card">{readOnly ? 'Nenhuma das suas empresas está com o chat ligado.' : 'Nenhuma empresa está com o chat ligado. Ligue em “Empresas e unidades”.'}</p>;
  }
  const item = 'flex min-h-11 w-full cursor-pointer items-center gap-2 rounded-lg border-0 bg-transparent px-3 py-2 text-left text-sm text-foreground transition-colors hover:bg-accent focus-visible:outline-2 focus-visible:outline-ring';
  const picked = 'bg-accent font-semibold text-accent-foreground';
  return (
    <section aria-label="Conversas das empresas" className="grid h-[calc(100dvh-15rem)] min-h-112 grid-cols-[14rem_14rem_minmax(0,1fr)] overflow-hidden rounded-xl bg-card shadow-card max-[980px]:h-auto max-[980px]:grid-cols-1">
      <nav aria-label="Empresas com o chat ligado" className="grid grid-cols-[minmax(0,1fr)] content-start gap-0.5 overflow-y-auto border-r border-border p-2 max-[980px]:max-h-44 max-[980px]:border-r-0 max-[980px]:border-b">
        <p className="m-0 flex min-h-8 items-center px-3 text-[0.6875rem] font-bold uppercase tracking-[0.08em] text-muted-foreground">Empresas</p>
        {on.map(company => (
          <button aria-current={company.id === companyId} className={cn(item, company.id === companyId && picked)} key={company.id} onClick={() => setCompanyId(company.id)} type="button">
            <span className="truncate" data-no-translate title={company.name}>{company.name}</span>
          </button>
        ))}
      </nav>
      <nav aria-label="Grupos da empresa" className="grid grid-cols-[minmax(0,1fr)] content-start gap-0.5 overflow-y-auto border-r border-border p-2 max-[980px]:max-h-44 max-[980px]:border-r-0 max-[980px]:border-b">
        <div className="flex items-center justify-between">
          <p className="m-0 px-3 py-1.5 text-[0.6875rem] font-bold uppercase tracking-[0.08em] text-muted-foreground">Grupos</p>
          <button aria-label={sound.on ? 'Desligar o som do chat' : 'Ligar o som do chat'} className="grid size-8 min-h-0 cursor-pointer place-items-center rounded-full border-0 bg-transparent p-0 text-muted-foreground transition-colors hover:bg-accent hover:text-foreground focus-visible:outline-2 focus-visible:outline-ring"
            onClick={() => { sound.toggle(); }} title={sound.on ? 'Som ligado' : 'Som desligado'} type="button">
            {sound.on ? <Bell aria-hidden="true" className="size-4" /> : <BellOff aria-hidden="true" className="size-4" />}
          </button>
        </div>
        {!readOnly && <button aria-pressed={moderating} className={cn(item, moderating && picked)} disabled={state === null} onClick={() => setModerating(true)} type="button">Moderação{state && state.reports > 0 ? ` (${state.reports})` : ''}</button>}
        {state === null && <p className="m-0 px-3 py-2 text-sm text-muted-foreground">Carregando…</p>}
        {state?.groups.map(entry => (
          <button aria-current={entry.id === group?.id} className={cn(item, entry.id === group?.id && picked)} key={entry.id} onClick={() => { setGroup(entry); setModerating(false); }} type="button">
            <MessageCircle aria-hidden="true" className="size-4 shrink-0" />
            <span className="min-w-0 flex-1 truncate" data-no-translate={entry.id !== 'geral' || undefined}>{entry.name}</span>
            {entry.unread > 0 && entry.id !== group?.id && <span className="rounded-full bg-sipat px-1.5 py-0.5 text-[0.6875rem] font-bold leading-none text-white">{entry.unread > 99 ? '99+' : entry.unread}</span>}
          </button>
        ))}
      </nav>
      <div className="flex min-h-0 min-w-0 flex-col max-[980px]:h-128">
        {state && moderating ? <Moderation key={companyId} onChanged={() => getChatState().then(setState)} /> : state && group
          ? (
            <>
              <header className="grid gap-0.5 border-b border-border px-4 py-3">
                <strong className="text-[0.9375rem]" data-no-translate={group.id !== 'geral' || undefined}>{group.name}</strong>
                <span className="text-xs text-muted-foreground">{group.id === 'geral' ? 'Toda a empresa' : 'Grupo da unidade'} · {readOnly ? 'só leitura' : 'você escreve como Equipe SIPAT Online, e a sua entrada fica na auditoria da empresa'}</span>
              </header>
              <Conversation group={group} key={`${companyId}:${group.id}`} state={state} />
            </>
          )
          : <p className="m-auto text-sm text-muted-foreground">Escolha um grupo.</p>}
      </div>
    </section>
  );
}

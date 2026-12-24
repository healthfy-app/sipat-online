import type { ChatCompanySwitch } from '@/api';
import { cn } from '@/lib/utils';
import ReaderGroups from './ReaderGroups';
import { item, picked } from './readerRow';
import ReaderTalk from './ReaderTalk';
import { useReaderChat } from './useReaderChat';

/**
 * The group chats of many companies, on a wide screen: the companies with the chat on, the groups of the one chosen
 * (the general one and one per unit), and the conversation. The operation reads, answers and moderates them; a partner's
 * manager (and the operation seeing as one) only reads (`readOnly`): no moderation, nothing to write.
 */
export default function ChatReader({ companies, readOnly = false }: { companies: ChatCompanySwitch[]; readOnly?: boolean }) {
  const on = companies.filter(company => company.enabled && company.inPlan);
  const chat = useReaderChat(on);
  const { companyId, setCompanyId } = chat;

  if (on.length === 0) {
    return <p className="m-0 rounded-xl bg-card p-8 text-center text-sm text-muted-foreground shadow-card">{readOnly ? 'Nenhuma das suas empresas está com o chat ligado.' : 'Nenhuma empresa está com o chat ligado. Ligue em “Empresas e unidades”.'}</p>;
  }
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
      <ReaderGroups chat={chat} readOnly={readOnly} />
      <ReaderTalk chat={chat} readOnly={readOnly} />
    </section>
  );
}

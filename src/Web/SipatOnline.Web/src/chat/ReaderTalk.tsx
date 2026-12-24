import { Conversation } from './Conversation';
import { Moderation } from './Moderation';
import type { useReaderChat } from './useReaderChat';

/** The third column of the reader: the conversation of the group open, or the moderation of the company. */
export default function ReaderTalk({ chat, readOnly }: { chat: ReturnType<typeof useReaderChat>; readOnly: boolean }) {
  const { companyId, state, group, moderating, refresh } = chat;
  return (
    <div className="flex min-h-0 min-w-0 flex-col max-[980px]:h-128">
      {state && moderating ? <Moderation key={companyId} onChanged={refresh} /> : state && group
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
  );
}

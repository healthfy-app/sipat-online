import { Trash2, VolumeX } from 'lucide-react';
import { useCallback, useEffect, useState } from 'react';
import { dismissChatReport, listChatAudit, listChatMuted, listChatReports, removeChatMessage, setChatMuted, type ChatAuditLine, type ChatMuted, type ChatReport } from '@/api';
import { Button } from '@/components/ui/button';
import { cn } from '@/lib/utils';
import { auditWords } from './auditWords';
import { kindName } from './reportKinds';
import { sayError as message } from '@/lib/errorMessage';
import { brasiliaShortMoment } from '@/lib/format';


const moderationTabs = [['reports', 'Denúncias'], ['muted', 'Silenciados'], ['audit', 'Auditoria']] as const;
/** The group of everybody, and the one of a unit that is gone. The others have the name of their unit. */
const ourGroups = ['Geral', 'Unidade'];

export function Moderation({ audits = true, onChanged }: { /** The audit trail is of the whole company. */ audits?: boolean; onChanged: () => Promise<unknown> }) {
  const [tab, setTab] = useState<'reports' | 'muted' | 'audit'>('reports');
  const [reports, setReports] = useState<ChatReport[] | null>(null);
  const [muted, setMuted] = useState<ChatMuted[] | null>(null);
  const [audit, setAudit] = useState<ChatAuditLine[] | null>(null);
  const [error, setError] = useState('');

  const load = useCallback(() => {
    setError('');
    const failed = (failure: unknown) => setError(message(failure));
    if (tab === 'reports') listChatReports().then(setReports, failed);
    if (tab === 'muted') listChatMuted().then(setMuted, failed);
    if (tab === 'audit') listChatAudit().then(setAudit, failed);
  }, [tab]);
  useEffect(load, [load]);
  const act = async (action: () => Promise<unknown>) => {
    try { await action(); load(); await onChanged(); } catch (failure) { setError(message(failure)); }
  };
  const empty = (text: string) => <p className="m-auto max-w-60 px-4 py-10 text-center text-sm text-muted-foreground">{text}</p>;

  return (
    <div className="flex flex-1 flex-col overflow-hidden">
      <div className="grid auto-cols-fr grid-flow-col gap-1 border-b border-border p-1.5" role="tablist">
        {moderationTabs.filter(([id]) => audits || id !== 'audit').map(([id, label]) => (
          <button aria-selected={tab === id} className={cn('min-h-9 cursor-pointer rounded-lg border-0 bg-transparent px-2 text-[0.8125rem] font-semibold text-muted-foreground transition-colors hover:bg-accent',
            tab === id && 'bg-accent text-accent-foreground')} key={id} onClick={() => setTab(id)} role="tab" type="button">{label}</button>
        ))}
      </div>
      {error && <p className="m-0 bg-warning-soft px-4 py-2 text-[0.8125rem] text-warning" role="alert">{error}</p>}
      <div className="flex flex-1 flex-col overflow-y-auto">
        {tab === 'reports' && (reports === null ? empty('Carregando…') : reports.length === 0 ? empty('Nenhuma denúncia para analisar.') : (
          <ul className="m-0 grid list-none gap-2.5 p-3">
            {reports.map(report => (
              <li className="grid gap-2 rounded-xl bg-canvas p-3" key={report.id}>
                <p className="m-0 text-xs text-muted-foreground"><strong className="text-foreground" data-no-translate="name">{report.author}</strong> em {ourGroups.includes(report.group) ? report.group : <span data-no-translate>{report.group}</span>} · {brasiliaShortMoment(report.createdAt)}</p>
                <p className="m-0 wrap-anywhere whitespace-pre-wrap rounded-lg bg-white px-3 py-2 text-sm" data-no-translate>{report.body}</p>
                <p className="m-0 text-xs text-muted-foreground">{kindName(report.category)}{report.removed ? ' · já apagada' : report.hidden ? ' · oculta do grupo até a decisão' : ''}{report.mine ? ' · é uma mensagem sua: outra pessoa decide' : ''}</p>
                {!report.mine && <div className="flex flex-wrap gap-1.5">
                  <Button onClick={() => void act(() => removeChatMessage(report.messageId, 'Denúncia aceita'))} size="sm" variant="destructive"><Trash2 aria-hidden="true" />Remover</Button>
                  <Button onClick={() => void act(() => dismissChatReport(report.id))} size="sm" variant="outline">Manter</Button>
                  {(report.mayMute ?? true) && <Button onClick={() => void act(() => setChatMuted(report.authorId, true, 'Silenciado a partir de uma denúncia'))} size="sm" variant="outline"><VolumeX aria-hidden="true" />Silenciar autor</Button>}
                </div>}
              </li>
            ))}
          </ul>
        ))}
        {tab === 'muted' && (muted === null ? empty('Carregando…') : muted.length === 0 ? empty('Ninguém está silenciado. Para silenciar alguém, toque nos três pontos de uma mensagem.') : (
          <ul className="m-0 list-none p-0">
            {muted.map(person => (
              <li className="flex items-center gap-3 border-b border-border px-4 py-3" key={person.userId}>
                <span className="grid min-w-0 flex-1">
                  <strong className="truncate text-sm" data-no-translate="name">{person.name}</strong>
                  <span className="text-xs text-muted-foreground">Desde {brasiliaShortMoment(person.mutedAt)}</span>
                </span>
                <Button onClick={() => void act(() => setChatMuted(person.userId, false))} size="sm" variant="outline">Liberar</Button>
              </li>
            ))}
          </ul>
        ))}
        {tab === 'audit' && (audit === null ? empty('Carregando…') : audit.length === 0 ? empty('Nada registrado ainda.') : (
          <ul className="m-0 list-none p-0">
            {audit.map((line, index) => (
              <li className="grid gap-0.5 border-b border-border px-4 py-2.5 text-[0.8125rem]" key={`${line.at}-${index}`}>
                <span><strong data-no-translate="name">{line.actor}</strong> {auditWords[line.action] ?? line.action}{line.action.startsWith('chat.person') && <> <span data-no-translate>{line.subject}</span></>}</span>
                <span className="text-xs text-muted-foreground">{brasiliaShortMoment(line.at)}</span>
              </li>
            ))}
          </ul>
        ))}
      </div>
    </div>
  );
}

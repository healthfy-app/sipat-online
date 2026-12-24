import { useEffect, useState, type FormEvent, type ReactNode } from 'react';
import { exportChat, listChatExports, releaseChatPreservation, type ChatCompanySwitch, type ChatExportLine } from '@/api';
import { Button } from '@/components/ui/button';
import { saveFile } from '@/lib/saveFile';
import { sayError } from '@/lib/errorMessage';
import { brasiliaExact } from '@/lib/format';
import { dayLabel } from '@/access/dates';
import { limits } from '@/lib/limits';

const field = 'h-10 w-full rounded-lg border border-border bg-card px-3 font-sans text-sm text-foreground outline-none focus:border-primary';

function Field({ label, children }: { label: string; children: ReactNode }) {
  return <label className="grid gap-1 text-[0.8125rem] font-semibold">{label}{children}</label>;
}

/** The operation takes a company's chat out as Excel, between two dates, for a reason it has to state. */
export function ChatExports({ companies }: { companies: ChatCompanySwitch[] }) {
  const [companyId, setCompanyId] = useState(companies.find(company => company.enabled)?.id ?? companies[0]?.id ?? '');
  const [group, setGroup] = useState('todos');
  const [from, setFrom] = useState('');
  const [to, setTo] = useState('');
  const [requestedBy, setRequestedBy] = useState('');
  const [reason, setReason] = useState('');
  const [preserve, setPreserve] = useState(true);
  const [busy, setBusy] = useState(false);
  const [note, setNote] = useState('');
  const [history, setHistory] = useState<ChatExportLine[]>([]);
  const company = companies.find(item => item.id === companyId);

  useEffect(() => {
    let alive = true;
    setHistory([]);
    if (companyId) listChatExports(companyId).then(lines => { if (alive) setHistory(lines); }, failure => { if (alive) setNote(sayError(failure)); });
    return () => { alive = false; };
  }, [companyId]);

  const run = async (action: () => Promise<string>) => {
    setBusy(true);
    setNote('');
    try { setNote(await action()); setHistory(await listChatExports(companyId)); } catch (failure) { setNote(sayError(failure)); } finally { setBusy(false); }
  };
  const submit = (event: FormEvent) => {
    event.preventDefault();
    void run(async () => {
      const file = await exportChat(companyId, { from, to, group, requestedBy, reason, preserve });
      saveFile(file.blob, file.name);
      return `Arquivo gerado. SHA-256: ${file.sha256}`;
    });
  };

  return (
    <section aria-labelledby="chat-export" className="grid gap-4 rounded-xl bg-card p-5 shadow-card">
      <div className="grid gap-1">
        <h2 className="m-0 text-lg font-semibold tracking-tight" id="chat-export">Exportar conversas</h2>
        <p className="m-0 text-sm text-muted-foreground">Excel com as mensagens do período, inclusive as removidas. Use para apurar um caso, a pedido da empresa ou de autoridade. O arquivo nunca mostra quem denunciou.</p>
      </div>
      <form className="grid grid-cols-2 gap-3 max-sm:grid-cols-1" onSubmit={submit}>
        <Field label="Empresa"><select className={field} disabled={busy} onChange={event => { setCompanyId(event.target.value); setGroup('todos'); }} value={companyId}>
          {companies.map(item => <option data-no-translate key={item.id} value={item.id}>{item.name}</option>)}</select></Field>
        <Field label="Grupo"><select className={field} onChange={event => setGroup(event.target.value)} value={group}>
          <option value="todos">Todos</option><option value="geral">Geral</option>
          {company?.units.map(unit => <option data-no-translate key={unit.id} value={unit.id}>{unit.name}</option>)}</select></Field>
        <Field label="Do dia"><input className={field} onChange={event => setFrom(event.target.value)} required type="date" value={from} /></Field>
        <Field label="Até o dia"><input className={field} onChange={event => setTo(event.target.value)} required type="date" value={to} /></Field>
        <Field label="Quem pediu (pessoa da empresa ou autoridade)"><input className={field} maxLength={limits.exportRequester} minLength={3} onChange={event => setRequestedBy(event.target.value)} required value={requestedBy} /></Field>
        <Field label="Motivo"><input className={field} maxLength={limits.exportReason} minLength={5} onChange={event => setReason(event.target.value)} placeholder="Ex.: apuração de denúncia de racismo" required value={reason} /></Field>
        <label className="col-span-full flex items-center gap-2 text-sm"><input checked={preserve} onChange={event => setPreserve(event.target.checked)} type="checkbox" />Preservar estas mensagens: não apagar aos 180 dias enquanto o caso estiver aberto</label>
        <div className="col-span-full flex flex-wrap gap-2">
          <Button disabled={busy || !companyId} type="submit">{busy ? 'Aguarde…' : 'Exportar Excel'}</Button>
          <Button disabled={busy || !from || !to || !companyId} onClick={() => {
            if (window.confirm(`Encerrar a preservação de ${dayLabel(from)} a ${dayLabel(to)}, em todos os grupos? As mensagens com mais de 180 dias serão apagadas de vez.`))
              void run(async () => { await releaseChatPreservation(companyId, from, to); return 'Preservação encerrada nesse período.'; });
          }} variant="outline">Encerrar preservação do período</Button>
        </div>
      </form>
      {note && <p className="m-0 wrap-anywhere rounded-lg bg-secondary px-4 py-3 text-sm" role="status">{note}</p>}
      {history.length > 0 && <ul className="m-0 grid list-none gap-2 p-0">{history.map(line => (
        <li className="grid gap-0.5 rounded-lg border border-border p-3 text-sm" key={line.sha256}>
          <strong>{`${dayLabel(line.from)} a ${dayLabel(line.to)} · ${line.messages} mensagens`}</strong>
          <span className="text-muted-foreground">{brasiliaExact(line.exportedAt)} por <span data-no-translate="name">{line.exportedBy}</span>. Pedido por <span data-no-translate>{line.requestedBy}</span>: <span data-no-translate>{line.reason}</span></span>
          <code className="wrap-anywhere text-xs text-muted-foreground">SHA-256 {line.sha256}</code>
        </li>))}</ul>}
    </section>
  );
}

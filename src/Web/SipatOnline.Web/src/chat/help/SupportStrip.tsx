import { ArrowLeft, BookPlus, Check } from 'lucide-react';
import { Link } from 'react-router-dom';
import type { HelpThread } from '@/api';
import { Button } from '@/components/ui/button';
import { Context } from './DeskChannel';
import { StatusPill, StripButton } from './HelpPieces';
import { subjectOf } from './subjects';

/** Who asked and what can be done with it. Of a person's request, the operation only reads: their administration answers. */
export function SupportStrip({ thread, busy, notice, onBack, onClose, onFaq }: { thread: HelpThread; busy: boolean; notice: string; onBack: () => void; onClose: () => void; onFaq: () => void }) {
  return (
    <header className="grid gap-2.5 border-b border-border px-5 py-3.5 max-[980px]:px-4">
      <div className="flex flex-wrap items-start justify-between gap-x-4 gap-y-2">
        <div className="flex min-w-0 items-start gap-2">
          <Button aria-label="Voltar aos pedidos" className="-ml-2 hidden max-[980px]:inline-flex" onClick={onBack} size="icon-sm" variant="ghost"><ArrowLeft aria-hidden="true" /></Button>
          <div className="grid min-w-0 gap-0.5">
            <strong className="text-[0.9375rem] leading-snug font-semibold wrap-anywhere" data-no-translate="name">{thread.requester}</strong>
            <span className="text-xs text-muted-foreground wrap-anywhere" data-no-translate>{[thread.company, thread.unit, thread.sector].filter(Boolean).join(' · ')}</span>
          </div>
        </div>
        <div className="flex flex-wrap items-center gap-1.5">
          <span className="rounded-full bg-muted px-2 py-0.5 text-xs font-semibold text-muted-foreground">{subjectOf(thread.subject).name}</span>
          {thread.canAnswer && <StatusPill asking={false} status={thread.status} />}
        </div>
      </div>
      <Context thread={thread} />
      {thread.origin && <p className="m-0 rounded-lg bg-muted px-3 py-2 text-[0.8125rem] leading-snug wrap-anywhere">Sobre o pedido de <strong data-no-translate="name">{thread.origin.requester}</strong>: “<span data-no-translate>{thread.origin.excerpt}</span>”</p>}
      {!thread.canAnswer && (
        <p className="m-0 flex flex-wrap items-center gap-x-3 gap-y-1 rounded-lg bg-warning-soft px-3 py-2 text-[0.8125rem] font-medium text-warning">
          <span className="min-w-0 flex-1 basis-64">Quem responde é a administração da empresa. Para responder por ela, abra a empresa e use o chat de lá.</span>
          <Link className="font-semibold text-inherit underline underline-offset-2" to={`/platform/companies/${thread.companyId}`}>Abrir a empresa</Link>
        </p>
      )}
      <div className="flex flex-wrap items-center gap-1.5">
        {thread.articleId
          ? <span className="inline-flex min-h-8 items-center gap-1.5 text-[0.8125rem] font-semibold text-success"><Check aria-hidden="true" className="size-4" />Já virou pergunta frequente</span>
          : <StripButton icon={BookPlus} onClick={onFaq}>Virar pergunta frequente</StripButton>}
        {thread.canAnswer && thread.status !== 'closed' && <StripButton disabled={busy} icon={Check} onClick={onClose}>Encerrar</StripButton>}
        {notice && <span className="text-[0.8125rem] font-medium text-success motion-safe:animate-arrive" role="status">{notice}</span>}
      </div>
    </header>
  );
}

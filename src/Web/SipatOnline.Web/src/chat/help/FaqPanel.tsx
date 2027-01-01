import { ArrowDown, ArrowUp, Pencil, Plus, Trash2 } from 'lucide-react';
import { lazy, Suspense, useCallback, useEffect, useState } from 'react';
import { getFaqDesk, orderFaq, removeFaq, type HelpArticleDraft, type HelpArticleRow, type HelpDemand, type HelpFaqDesk } from '@/api';
import { Badge } from '@/components/ui/badge';
import { Button } from '@/components/ui/button';
import { EmptyState } from '@/components/ui/page';
import { DrillText } from '@/drill/DrillNumber';
import { useHeldDrill } from '@/drill/useHeldDrill';
import { cascade } from '@/ui/motion';
import { cn } from '@/lib/utils';
import LoadingState from '@/components/LoadingState';
import { ErrorNote } from '@/components/ui/note';
import { audiences, emptyDraft, FaqDialog } from './FaqDialog';
import { companySubjects, personSubjects, subjectOf } from './subjects';
import { plural } from '@/lib/format';
import { sayError } from '@/lib/errorMessage';
import { subjectStep } from './subjectStep';

const LatelyAsked = lazy(() => import('./LatelyAsked'));

/** A subject only one side asks about is answered to that side; one both ask about, to everyone. */
const audienceOf = (subject: string): HelpArticleDraft['audience'] => {
  const people = personSubjects.some(item => item.id === subject), companies = companySubjects.some(item => item.id === subject);
  return people && !companies ? 'participants' : companies && !people ? 'administration' : 'everyone';
};

/** The frequent questions, in the order they show, and what is asked the most: what to write next. */
export function FaqPanel() {
  const [desk, setDesk] = useState<HelpFaqDesk | null>(null);
  const [error, setError] = useState('');
  const [editing, setEditing] = useState<{ article?: HelpArticleRow; draft?: HelpArticleDraft } | null>(null);
  const load = useCallback(() => { getFaqDesk().then(loaded => { setDesk(loaded); setError(''); }, (failure: unknown) => setError(sayError(failure))); }, []);
  useEffect(load, [load]);

  const act = async (work: () => Promise<unknown>) => {
    setError('');
    try { await work(); } catch (failure) { setError(sayError(failure)); }
    load();
  };
  const move = (index: number, by: -1 | 1) => {
    if (!desk) return;
    const items = [...desk.items];
    [items[index], items[index + by]] = [items[index + by], items[index]];
    // the list moves at once; the server says it after
    setDesk({ ...desk, items });
    void act(() => orderFaq(items.map(item => item.id)));
  };

  return (
    <div className="grid items-start gap-4 lg:grid-cols-[minmax(0,1fr)_22rem]">
      <section aria-labelledby="faq-title" className="grid gap-4 rounded-xl bg-card p-5 shadow-card">
        <div className="flex items-start justify-between gap-4 max-sm:flex-col">
          <div className="grid min-w-0 gap-1">
            <h2 className="m-0 text-lg font-semibold tracking-tight" id="faq-title">Perguntas frequentes</h2>
            <p className="m-0 text-sm text-muted-foreground">Aparecem no chat, por assunto, antes de a pessoa escrever. Valem para todas as empresas.</p>
          </div>
          <Button onClick={() => setEditing({ draft: emptyDraft() })}><Plus aria-hidden="true" />Nova pergunta</Button>
        </div>
        <ErrorNote retry={load}>{error}</ErrorNote>
        {!desk && !error && <LoadingState>Carregando as perguntas...</LoadingState>}
        {desk?.items.length === 0 && <EmptyState description="Escreva a primeira, ou abra um pedido em Suporte e toque em “Virar pergunta frequente”." title="Nenhuma pergunta ainda" />}
        {desk && desk.items.length > 0 && (
          <ul aria-label="Perguntas frequentes" className={cn('m-0 grid list-none gap-2 p-0', cascade)}>
            {desk.items.map((item, index) => (
              <li className={cn('grid grid-cols-[auto_minmax(0,1fr)_auto] items-start gap-3 rounded-lg border border-border p-3', !item.published && 'border-dashed')} key={item.id}>
                <div className="grid">
                  <Button aria-label={`Subir: ${item.question}`} disabled={index === 0} onClick={() => move(index, -1)} size="icon-sm" variant="ghost"><ArrowUp aria-hidden="true" /></Button>
                  <Button aria-label={`Descer: ${item.question}`} disabled={index === desk.items.length - 1} onClick={() => move(index, 1)} size="icon-sm" variant="ghost"><ArrowDown aria-hidden="true" /></Button>
                </div>
                <div className="grid min-w-0 gap-1.5 py-1">
                  <strong className="text-[0.9375rem] leading-snug font-semibold wrap-anywhere" data-no-translate>{item.question}</strong>
                  <p className="m-0 line-clamp-2 text-sm leading-relaxed wrap-anywhere whitespace-pre-line text-muted-foreground" data-no-translate>{item.answer}</p>
                  <p className="m-0 flex flex-wrap gap-1.5">
                    {!item.published && <Badge variant="warning">Rascunho</Badge>}
                    <Badge variant="neutral">{subjectOf(item.subject).name}</Badge>
                    <Badge variant="outline">{audiences.find(audience => audience.id === item.audience)?.name}</Badge>
                  </p>
                </div>
                <div className="flex">
                  <Button aria-label={`Editar: ${item.question}`} onClick={() => setEditing({ article: item })} size="icon-sm" variant="ghost"><Pencil aria-hidden="true" /></Button>
                  <Button aria-label={`Apagar: ${item.question}`} onClick={() => { if (window.confirm(`Apagar a pergunta “${item.question}”?`)) void act(() => removeFaq(item.id)); }} size="icon-sm" variant="ghost"><Trash2 aria-hidden="true" /></Button>
                </div>
              </li>
            ))}
          </ul>
        )}
      </section>
      {desk && <Demand days={desk.days} items={desk.demand} onWrite={subject => setEditing({ draft: emptyDraft({ subject, audience: audienceOf(subject) }) })} />}
      {editing && <FaqDialog article={editing.article} draft={editing.draft} onClose={() => setEditing(null)} onSaved={() => { setEditing(null); load(); }} />}
    </div>
  );
}

/** How much each subject was asked about, the most first. One measure, one color: the number is said beside its bar. */
function Demand({ items, days, onWrite }: { items: HelpDemand[]; days: number; onWrite: (subject: string) => void }) {
  const drill = useHeldDrill();
  const top = Math.max(1, ...items.map(item => item.requests));
  return (
    <section aria-labelledby="faq-demand" className="grid gap-4 rounded-xl bg-card p-5 shadow-card">
      <div className="grid gap-1">
        <h2 className="m-0 text-lg font-semibold tracking-tight" id="faq-demand">O que mais pedem</h2>
        <p className="m-0 text-sm text-muted-foreground">Pedidos por assunto nos últimos {days} dias.</p>
      </div>
      {items.length === 0
        ? <p className="m-0 text-sm text-muted-foreground">Nenhum pedido ainda. Quando chegarem, os assuntos mais pedidos aparecem aqui.</p>
        : <ul className="m-0 grid list-none gap-4 p-0">
            {items.map(item => {
              const { name, icon: Icon } = subjectOf(item.subject);
              const from = [item.fromPeople > 0 && plural(item.fromPeople, 'de participante', 'de participantes'), item.fromCompanies > 0 && plural(item.fromCompanies, 'de empresa', 'de empresas')].filter(Boolean).join(' · ');
              return (
                <li className="grid gap-1.5" key={item.subject}>
                  <span className="flex items-baseline justify-between gap-3 text-sm">
                    <span className="flex min-w-0 items-center gap-1.5 font-semibold"><Icon aria-hidden="true" className="size-4 shrink-0 text-primary" /><span className="truncate">{name}</span></span>
                    <DrillText className="shrink-0 font-semibold" onOpen={() => drill.open(subjectStep(item.subject))} says="Ver os pedidos">{plural(item.requests, 'pedido', 'pedidos')}</DrillText>
                  </span>
                  <span aria-hidden="true" className="block h-2 overflow-hidden rounded-full bg-muted" title={from}>
                    <span className="block h-full rounded-full bg-sipat" style={{ width: `${Math.max(3, Math.round(item.requests / top * 100))}%` }} />
                  </span>
                  <span className="flex min-h-6 flex-wrap items-center justify-between gap-x-3 text-xs text-muted-foreground">
                    {from}
                    {item.articles > 0
                      ? <span>{plural(item.articles, 'pergunta publicada', 'perguntas publicadas')}</span>
                      : <button aria-label={`Escrever pergunta sobre ${name}`} className="m-0 min-h-6 cursor-pointer rounded border-0 bg-transparent p-0 text-xs font-semibold text-primary underline-offset-2 hover:underline focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-ring"
                          onClick={() => onWrite(item.subject)} type="button">Escrever pergunta</button>}
                  </span>
                </li>
              );
            })}
          </ul>}
      {drill.steps.length > 0 && <Suspense fallback={null}><LatelyAsked days={days} drill={drill} /></Suspense>}
    </section>
  );
}

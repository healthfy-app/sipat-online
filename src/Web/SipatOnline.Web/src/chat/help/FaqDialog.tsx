import { useState } from 'react';
import { saveFaq, type HelpArticleDraft, type HelpArticleRow, type HelpAudience, type HelpThread } from '@/api';
import { Button } from '@/components/ui/button';
import { Dialog, DialogActions } from '@/components/ui/dialog';
import { Field } from '@/components/ui/field';
import { Input, NativeSelect, Textarea } from '@/components/ui/input';
import { lastOf } from './helpText';
import { allSubjects } from './subjects';
import { sayError } from '@/lib/errorMessage';
import { limits } from '@/lib/limits';

/** The longest the server keeps (HelpFaqService). */

export const audiences: { id: HelpAudience; name: string }[] = [
  { id: 'everyone', name: 'Todos' }, { id: 'participants', name: 'Participantes' }, { id: 'administration', name: 'Administração das empresas' },
];

export const emptyDraft = (over: Partial<HelpArticleDraft> = {}): HelpArticleDraft => ({ question: '', answer: '', subject: 'outro', audience: 'everyone', published: true, ...over });

/**
 * What a request gives to a frequent question: what was asked, and the last thing answered. The support about what a
 * person asked answers that person: the question is theirs, and so is who it is for.
 */
export const draftOf = (thread: HelpThread): HelpArticleDraft => emptyDraft({
  question: (thread.origin?.excerpt ?? thread.messages[0]?.body ?? '').replace(/\s+/g, ' ').trim().slice(0, limits.helpQuestion),
  answer: lastOf(thread.messages, item => item.side !== 'requester')?.body ?? '',
  subject: thread.origin?.subject ?? thread.subject,
  audience: thread.toOperation && !thread.origin ? 'administration' : 'participants',
  sourceRequestId: thread.id,
});

/** A frequent question being written: from nothing, from a request, or one that is already there. */
export function FaqDialog({ article, draft, onSaved, onClose }: {
  /** The one being corrected; none is a new one. */
  article?: HelpArticleRow;
  draft?: HelpArticleDraft;
  onSaved: () => void;
  onClose: () => void;
}) {
  const [form, setForm] = useState<HelpArticleDraft>(() => article
    ? { question: article.question, answer: article.answer, subject: article.subject, audience: article.audience, published: article.published }
    : draft ?? emptyDraft());
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState('');
  const set = (change: Partial<HelpArticleDraft>) => setForm(current => ({ ...current, ...change }));
  const ready = form.question.trim().length > 0 && form.answer.trim().length > 0;
  const save = async (published: boolean) => {
    if (!ready || busy) return;
    setBusy(true);
    setError('');
    try { await saveFaq(article?.id ?? null, { ...form, question: form.question.trim(), answer: form.answer.trim(), published }); onSaved(); }
    catch (failure) { setError(sayError(failure)); setBusy(false); }
  };
  return (
    <Dialog busy={busy} description="Aparece no chat de todas as empresas, antes de a pessoa escrever o pedido." onClose={onClose} size="lg"
      title={article ? 'Editar pergunta frequente' : 'Nova pergunta frequente'}>
      <form className="grid gap-4" onSubmit={event => { event.preventDefault(); void save(true); }}>
        {form.sourceRequestId && <p className="m-0 rounded-lg bg-warning-soft px-3 py-2.5 text-sm font-medium text-warning" role="note">Veio de um pedido. Antes de publicar, tire nomes e qualquer dado da pessoa ou da empresa.</p>}
        <Field htmlFor="faq-question" label="Pergunta">
          <Input autoComplete="off" data-autofocus id="faq-question" maxLength={limits.helpQuestion} onChange={event => set({ question: event.target.value })} placeholder="Como a pessoa perguntaria" value={form.question} />
        </Field>
        <Field htmlFor="faq-answer" label="Resposta">
          <Textarea className="min-h-36" id="faq-answer" maxLength={limits.helpAnswer} onChange={event => set({ answer: event.target.value })} placeholder="O que fazer, passo a passo" value={form.answer} />
        </Field>
        <div className="grid gap-4 sm:grid-cols-2">
          <Field htmlFor="faq-subject" label="Assunto">
            <NativeSelect id="faq-subject" onChange={event => set({ subject: event.target.value })} value={form.subject}>
              {allSubjects.map(subject => <option key={subject.id} value={subject.id}>{subject.name}</option>)}
            </NativeSelect>
          </Field>
          <Field htmlFor="faq-audience" label="Para quem">
            <NativeSelect id="faq-audience" onChange={event => set({ audience: event.target.value as HelpAudience })} value={form.audience}>
              {audiences.map(audience => <option key={audience.id} value={audience.id}>{audience.name}</option>)}
            </NativeSelect>
          </Field>
        </div>
        {error && <p className="m-0 text-sm font-medium text-destructive" role="alert">{error}</p>}
        <DialogActions>
          <Button disabled={busy} onClick={onClose} variant="ghost">Cancelar</Button>
          <Button disabled={busy || !ready} onClick={() => void save(false)} variant="outline">Guardar rascunho</Button>
          <Button disabled={busy || !ready} type="submit">{busy ? 'Salvando…' : 'Publicar'}</Button>
        </DialogActions>
      </form>
    </Dialog>
  );
}

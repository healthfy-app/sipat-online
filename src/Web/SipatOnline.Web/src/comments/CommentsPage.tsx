import { Search } from 'lucide-react';
import { useCallback, useEffect, useRef, useState } from 'react';
import {
  keepComment, listCommentMuted, listComments, partnerActing, releaseComment, removeComment, removePictureOf, replyToComment, setCommentMuted,
  type CommentDesk, type CommentMuted, type CommentView, type ModeratedComment,
} from '@/api';
import { Button } from '@/components/ui/button';
import { Field } from '@/components/ui/field';
import { Input, NativeSelect } from '@/components/ui/input';
import { EmptyState, Page, PageHeader } from '@/components/ui/page';
import { TabCount, Tabs, TabsContent, TabsList, TabsTrigger } from '@/components/ui/tabs';
import { cn } from '@/lib/utils';
import LoadingState from '@/LoadingState';
import { usePlan } from '@/plans/PlanContext';
import { useUnitScope } from '@/trainings/unitScope';
import CommentRow from './CommentRow';
import { commentsChanged } from './CommentsBadge';
import Enabled from './CommentsEnabled';
import { commentTime } from './commentText';
import { sampleDesk, sampleMuted } from './sampleComments';
import { sayError } from '@/lib/errorMessage';
import { planOf, whereItIs } from '@/plans/offers';

const views: { id: CommentView; label: string; empty: string; hint: string }[] = [
  { id: 'all', label: 'Todos', empty: 'Nenhum comentário ainda', hint: 'O que os participantes escreverem embaixo dos vídeos aparece aqui.' },
  { id: 'questions', label: 'Perguntas sem resposta', empty: 'Nenhuma pergunta esperando', hint: 'Um comentário com “?” fica aqui até alguém da administração responder.' },
  { id: 'reported', label: 'Denunciados', empty: 'Nenhuma denúncia para analisar', hint: 'Quem denuncia não é identificado. Racismo, assédio e ameaça saem da tela na hora, até você decidir.' },
  { id: 'removed', label: 'Removidos', empty: 'Nada foi removido', hint: 'O texto fica guardado por 180 dias, só para a moderação, e depois é apagado.' },
];

/**
 * The comments of the company's videos in one place: what is new, the questions nobody answered, what was reported and
 * what was removed. It answers, moderates and turns the comments on or off. It follows the unit chosen at the top.
 * On a plan without comments it opens on made-up ones, to be tried: what would change something offers the upgrade.
 * A coordinator has the ones of their units; turning them on or off is of who answers for the company.
 */
export default function CommentsPage() {
  const { place, unit, unplaced, mine } = useUnitScope();
  const { locked, ask: askUpgrade } = usePlan();
  const tasting = locked('comments');
  const [view, setView] = useState<CommentView | 'muted'>('all');
  const [trainingId, setTrainingId] = useState('');
  const [query, setQuery] = useState('');
  const [search, setSearch] = useState('');
  const [desk, setDesk] = useState<CommentDesk | null>(null);
  const [items, setItems] = useState<ModeratedComment[]>([]);
  const [muted, setMuted] = useState<CommentMuted[] | null>(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState('');
  const [notice, setNotice] = useState('');

  // typing searches a moment after it stops, on the server
  useEffect(() => {
    const timer = window.setTimeout(() => setSearch(query.trim()), 300);
    return () => window.clearTimeout(timer);
  }, [query]);

  const asked = useRef(0);
  const ask = useCallback((before?: number) =>
    listComments({ view: view === 'muted' ? 'all' : view, trainingId: trainingId || null, place, q: search, before }), [view, trainingId, place, search]);
  const load = useCallback(() => {
    if (tasting) {
      const sample = sampleDesk(view === 'muted' ? 'all' : view, search);
      setDesk(sample); setItems(sample.items); setMuted(sampleMuted()); setLoading(false);
      return;
    }
    const turn = ++asked.current;
    setLoading(true);
    setError('');
    const list = view === 'muted' ? listCommentMuted().then(setMuted) : Promise.resolve();
    Promise.all([ask(), list]).then(
      ([loaded]) => { if (turn === asked.current) { setDesk(loaded); setItems(loaded.items); setLoading(false); } },
      (failure: unknown) => { if (turn === asked.current) { setError(sayError(failure)); setLoading(false); } });
  }, [ask, view, tasting, search]);
  useEffect(() => { load(); }, [load]);
  // the last one of the page was dealt with, and there are more: they come
  const emptied = !loading && !error && view !== 'muted' && items.length === 0 && (desk?.more ?? false);
  useEffect(() => { if (emptied) load(); }, [emptied, load]);

  const older = async () => {
    const turn = asked.current;
    setLoading(true);
    try {
      const next = await ask(items.at(-1)?.id);
      if (turn !== asked.current) return;
      setItems(current => [...current, ...next.items.filter(item => !current.some(known => known.id === item.id))]);
      setDesk(current => current && { ...current, more: next.more });
    } catch (failure) { setError(sayError(failure)); } finally { if (turn === asked.current) setLoading(false); }
  };

  /** Something was done: the list already shows it; the numbers (here and in the menu) are read again. */
  const done = (said: string, next: (list: ModeratedComment[]) => ModeratedComment[]) => {
    setItems(next);
    setNotice(said);
    setError('');
    ask().then(loaded => setDesk(current => (current ? { ...loaded, more: current.more } : loaded)), () => undefined);
    window.dispatchEvent(new Event(commentsChanged));
  };
  const act = async (work: () => Promise<unknown>, said: string, next: (list: ModeratedComment[]) => ModeratedComment[]) => {
    setNotice('');
    if (tasting) { askUpgrade('comments'); return; }
    try { await work(); done(said, next); } catch (failure) { setError(sayError(failure)); }
  };
  const without = (id: number) => (list: ModeratedComment[]) =>
    list.filter(item => item.id !== id).map(item => ({ ...item, replies: item.replies.filter(reply => reply.id !== id) }));
  /** Every comment of one person, where it is, changed the same way. */
  const ofPerson = (authorId: string, change: Partial<ModeratedComment>) => (list: ModeratedComment[]) => {
    const marked = (item: ModeratedComment): ModeratedComment => ({ ...item, ...(item.authorId === authorId ? change : {}), replies: item.replies.map(marked) });
    return list.map(marked);
  };

  const row = (item: ModeratedComment) => (
    <CommentRow item={item} key={item.id} operation={desk?.operation ?? false} tasting={tasting} view={view === 'muted' ? 'all' : view}
      onKeep={target => act(() => keepComment(target.id), target.removed ? 'Denúncia encerrada.' : 'Comentário mantido. Ele está de volta para os participantes.', without(target.id))}
      onMute={(target, on) => act(() => setCommentMuted(target.authorId, on), on ? `${target.author} não escreve mais nos comentários nem no chat.` : `${target.author} voltou a poder escrever.`, ofPerson(target.authorId, { muted: on }))}
      onPicture={target => act(() => removePictureOf(target.authorId), `A foto de ${target.author} foi removida.`, ofPerson(target.authorId, { picture: null }))}
      onRelease={target => act(() => releaseComment(target.id), 'Caso encerrado. O comentário volta ao prazo normal de 180 dias.',
        list => list.map(other => (other.id === target.id ? { ...other, preserved: false } : other)))}
      onRemove={target => act(() => removeComment(target.id), target.mine ? 'Comentário apagado.' : 'Comentário removido.', without(target.id))}
      onReply={async (target, text) => {
        if (tasting) { askUpgrade('comments'); throw new Error(`Responder está disponível ${whereItIs('comments')}.`); }
        const sent = await replyToComment(target.id, text);
        done('Resposta publicada.', list => (view === 'questions' ? list.filter(other => other.id !== target.id)
          : list.map(other => (other.id === target.id ? { ...other, replies: [...other.replies, sent] } : other))));
      }} />
  );

  return <div className="page-content">
    <Page>
      <PageHeader
        actions={<Button disabled={loading} onClick={load} variant="outline">Atualizar</Button>}
        description={`O que os participantes escrevem embaixo dos vídeos${unit ? `, só da unidade ${unit.name}` : unplaced ? ', só de quem está sem unidade' : ''}.`}
        eyebrow={mine ? 'GESTÃO DA UNIDADE' : 'GESTÃO DA EMPRESA'}
        title="Comentários"
      />

      {desk?.inPlan === false && <p className="m-0 rounded-md bg-warning-soft px-3 py-2 text-sm font-medium text-warning" role="status">{`O plano desta empresa não tem comentários: os participantes não veem nem escrevem. O que já foi escrito continua aqui e volta se ela for para o ${planOf('comments')}.`}</p>}
      {desk && desk.inPlan !== false && mine && !desk.enabled && <p className="m-0 rounded-md bg-warning-soft px-3 py-2 text-sm font-medium text-warning" role="status">Os comentários estão desligados na sua empresa: ninguém lê nem escreve. Quem liga é o administrador.</p>}
      {desk && desk.inPlan !== false && !mine && !partnerActing() && <Enabled enabled={desk.enabled} onTry={tasting ? () => askUpgrade('comments') : undefined} onChanged={enabled => { setDesk({ ...desk, enabled }); window.dispatchEvent(new Event(commentsChanged)); }} />}

      {desk && <div className="flex flex-wrap items-end gap-3">
        {desk.trainings.length > 1 && <Field className="min-w-48 flex-1 sm:max-w-xs" htmlFor="comments-training" label="Treinamento">
          <NativeSelect id="comments-training" onChange={event => setTrainingId(event.target.value)} value={trainingId}>
            <option value="">Todos os treinamentos</option>
            {desk.trainings.map(training => <option key={training.id} value={training.id}>{training.title}</option>)}
          </NativeSelect>
        </Field>}
        <label className="relative flex min-w-48 flex-1 items-center text-muted-foreground sm:max-w-md">
          <Search aria-hidden="true" className="pointer-events-none absolute left-3 size-4" />
          <Input aria-label="Buscar nos comentários" className="pl-9" onChange={event => setQuery(event.target.value)} placeholder="Buscar por palavra, pessoa ou vídeo" type="search" value={query} />
        </label>
      </div>}

      <p aria-live="polite" className={cn('m-0 text-sm text-muted-foreground', !notice && 'sr-only')} role="status">{notice}</p>
      {error && <div className="flex flex-wrap items-center gap-3 rounded-md bg-destructive-soft px-3 py-2" role="alert">
        <p className="m-0 text-sm font-medium text-destructive">{error}</p>
        <Button onClick={load} size="sm" variant="outline">Tentar novamente</Button>
      </div>}
      {!desk && loading && <LoadingState className="list-state">Carregando os comentários...</LoadingState>}

      {/* the rows of one tab never show under another, with that one's buttons */}
      {desk && <Tabs onValueChange={value => { setView(value as CommentView | 'muted'); setItems([]); setLoading(true); setNotice(''); }} value={view}>
        <TabsList aria-label="Quais comentários ver">
          {views.map(item => <TabsTrigger key={item.id} value={item.id}>
            {item.label} <TabCount className={cn(desk.counts[item.id] > 0 && (item.id === 'questions' || item.id === 'reported') && 'bg-signal! font-bold text-on-signal!')}>{desk.counts[item.id].toLocaleString('pt-BR')}</TabCount>
          </TabsTrigger>)}
          {!partnerActing() && <TabsTrigger value="muted">Silenciados</TabsTrigger>}
        </TabsList>
        {views.map(item => <TabsContent className="data-[state=inactive]:hidden" key={item.id} value={item.id}>
          {view === item.id && <>
            <p className="m-0 text-sm text-muted-foreground">{item.hint}</p>
            {items.length === 0
              ? !loading && <EmptyState title={search ? 'Nada encontrado com essa busca' : item.empty} />
              : <ul className={cn('m-0 grid list-none gap-3 p-0 transition-opacity', loading && 'opacity-60')}>{items.map(row)}</ul>}
            {desk.more && items.length > 0 && <Button className="justify-self-center" disabled={loading} onClick={() => void older()} variant="outline">Ver mais</Button>}
          </>}
        </TabsContent>)}
        <TabsContent className="data-[state=inactive]:hidden" value="muted">
          <p className="m-0 text-sm text-muted-foreground">Quem está silenciado lê, mas não escreve nos comentários nem no chat.</p>
          {muted === null ? <LoadingState className="list-state">Carregando...</LoadingState>
            : muted.length === 0 ? <EmptyState title="Ninguém está silenciado" />
              : <ul className="m-0 grid list-none divide-y divide-border overflow-hidden rounded-lg bg-card p-0 shadow-card">
                {muted.map(person => <li className="flex items-center gap-3 px-4 py-3" key={person.userId}>
                  <span className="grid min-w-0 flex-1">
                    <strong className="truncate text-sm">{person.name}</strong>
                    <span className="text-xs text-muted-foreground">Silenciado {commentTime(person.mutedAt)}</span>
                  </span>
                  <Button onClick={() => void act(() => setCommentMuted(person.userId, false).then(() => setMuted(list => list && list.filter(other => other.userId !== person.userId))), `${person.name} voltou a poder escrever.`, list => list)} size="sm" variant="outline">Liberar</Button>
                </li>)}
              </ul>}
        </TabsContent>
      </Tabs>}
    </Page>
  </div>;
}

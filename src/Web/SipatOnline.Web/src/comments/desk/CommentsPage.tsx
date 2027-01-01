import { useState } from 'react';
import { useSearchParams } from 'react-router-dom';
import type { ModeratedComment } from '@/api';
import { Button } from '@/components/ui/button';
import { Page, PageHeader, PageContent } from '@/components/ui/page';
import { useDebounced } from '@/lib/useDebounced';
import { cn } from '@/lib/utils';
import LoadingState from '@/components/LoadingState';
import { ErrorNote } from '@/components/ui/note';
import { usePlan } from '@/plans/PlanContext';
import { useUnitScope } from '@/trainings/audience/unitScope';
import CommentRow from './CommentRow';
import { commentsChanged } from './CommentsBadge';
import { CommentsFilters } from './CommentsFilters';
import { CommentsNotes } from './CommentsNotes';
import { CommentsTabs } from './CommentsTabs';
import { commentTabOf, withCommentTab, type CommentTab } from './commentTab';
import { MutedPeople } from './MutedPeople';
import { useModeration } from './useModeration';
import { useModerationDesk } from './useModerationDesk';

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
  const [params, setParams] = useSearchParams();
  const view = commentTabOf(params.get('aba'));
  const setView = (tab: CommentTab) => setParams(now => withCommentTab(now, tab), { replace: true });
  const [trainingId, setTrainingId] = useState('');
  const [query, setQuery] = useState('');
  const search = useDebounced(query.trim(), 300);
  const reading = useModerationDesk(view, trainingId, place, search, tasting);
  const { desk, setDesk, items, setItems, muted, loading, setLoading, error, load, older } = reading;
  const { notice, setNotice, actions, release } = useModeration({ reading, view, tasting, askUpgrade: () => askUpgrade('comments') });

  const row = (item: ModeratedComment) => (
    <CommentRow item={item} key={item.id} operation={desk?.operation ?? false} view={view === 'muted' ? 'all' : view} {...actions} />
  );

  return <PageContent>
    <Page data-sample={tasting || undefined}>
      <PageHeader
        actions={<Button disabled={loading} onClick={load} variant="outline">Atualizar</Button>}
        description={`O que os participantes escrevem embaixo dos vídeos${unit ? `, só da unidade ${unit.name}` : unplaced ? ', só de quem está sem unidade' : ''}.`}
        eyebrow={mine ? 'GESTÃO DA UNIDADE' : 'GESTÃO DA EMPRESA'}
        title="Comentários"
      />

      <CommentsNotes desk={desk} mine={mine} onTry={tasting ? () => askUpgrade('comments') : undefined}
        onChanged={enabled => { if (!desk) return; setDesk({ ...desk, enabled }); window.dispatchEvent(new Event(commentsChanged)); }} />

      {desk && <CommentsFilters onQuery={setQuery} onTraining={setTrainingId} query={query} trainingId={trainingId} trainings={desk.trainings} />}

      <p aria-live="polite" className={cn('m-0 text-sm text-muted-foreground', !notice && 'sr-only')} role="status">{notice}</p>
      <ErrorNote retry={load}>{error}</ErrorNote>
      {!desk && loading && <LoadingState>Carregando os comentários...</LoadingState>}

      {/* the rows of one tab never show under another, with that one's buttons */}
      {desk && <CommentsTabs desk={desk} items={items} loading={loading} onOlder={() => void older()} row={row} searching={!!search} view={view}
        onView={value => { setView(value); setItems([]); setLoading(true); setNotice(''); }}
        silenced={<MutedPeople muted={muted} onRelease={(userId, name) => void release(userId, name)} />} />}
    </Page>
  </PageContent>;
}

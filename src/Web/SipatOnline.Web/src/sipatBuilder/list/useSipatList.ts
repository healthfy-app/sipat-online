import { useMemo, useState } from 'react';
import type { SipatEvent, SipatPlanSummary } from '@/api';
import { usePageSize } from '@/components/ui/pagination';
import { plain } from '@/lib/search';
import { inChoice } from '@/trainings/audience/UnitTree';
import { trainingInPlace, usePlaceReset, type UnitScope } from '@/trainings/audience/unitScope';
import { phaseGroup, sipatPhase, type PhaseGroup } from '@/sipatBuilder/sipatPhase';

/** What of the trainings is on screen: the search, the two filters, the page and the years it is split in. */
export function useSipatList({ events, summaries, place }: { events: SipatEvent[] | null; summaries: Map<string, SipatPlanSummary>; place: UnitScope['place'] }) {
  const [query, setQuery] = useState('');
  // every visit starts on all of them: a new draft must show up right away
  const [phase, setPhase] = useState<PhaseGroup | 'all'>('all');
  // the units and sectors marked in "Para quem" (none: everyone's)
  const [audience, setAudience] = useState(() => new Map<string, Set<string>>());
  const [page, setPage] = useState(0);
  const [size, setSize] = usePageSize();
  // another unit is another list, read from its first page
  usePlaceReset(() => setPage(0));

  // with a unit chosen at the top: its trainings and the ones of the whole company
  const inScope = useMemo(
    () => (events ?? []).filter(event => trainingInPlace(summaries.get(event.id), place)),
    [events, summaries, place],
  );
  const shown = useMemo(() => {
    const text = plain(query.trim());
    return inScope.filter(event => (phase === 'all' || phaseGroup(sipatPhase(event, summaries.get(event.id)?.days ?? 0)) === phase)
      && inChoice(summaries.get(event.id)?.targets ?? [], audience)
      && (!text || plain(event.title).includes(text)));
  }, [inScope, summaries, query, phase, audience]);

  // what was filtered out may leave the page asked for past the end
  const currentPage = Math.min(page, Math.max(0, Math.ceil(shown.length / size) - 1));
  const years = useMemo(() => {
    const yearOf = (event: SipatEvent) => new Date(event.startsAt).getUTCFullYear();
    const onPage = [...shown].sort((a, b) => yearOf(b) - yearOf(a)).slice(currentPage * size, (currentPage + 1) * size);
    const byYear = new Map<number, SipatEvent[]>();
    for (const event of onPage) byYear.set(yearOf(event), [...(byYear.get(yearOf(event)) ?? []), event]);
    return [...byYear.entries()];
  }, [shown, currentPage, size]);

  const filtered = query.trim() !== '' || phase !== 'all' || audience.size > 0;
  const showAll = () => { setQuery(''); setPhase('all'); setAudience(new Map()); setPage(0); };
  return {
    total: inScope.length, shown, years, filtered, showAll, query, phase, audience, size, setSize, setPage, currentPage,
    search: (value: string) => { setQuery(value); setPage(0); },
    pickPhase: (value: PhaseGroup | 'all') => { setPhase(value); setPage(0); },
    pickAudience: (value: Map<string, Set<string>>) => { setAudience(value); setPage(0); },
  };
}

export type SipatList = ReturnType<typeof useSipatList>;

import { useCallback, useMemo } from 'react';
import { listGivenLikes, type GivenLike, type LikesAsked, type LikesScope, type PartAsked } from '@/api';
import { whoColumn } from '@/collaborators/person/personColumns';
import { whenColumn } from '@/drill/recordColumns';
import type { RecordColumn } from '@/drill/RecordTable';
import { ServerRecordList } from '@/drill/ServerRecordList';
import { Quote } from './Quote';

type Column = 'name' | 'about' | 'likedAt';

/** The likes a number counts, one by one, the last ones first: who gave each, to which video and with what words. */
export function GivenLikes({ scope, label, days, day, reference, withWords, onOpen }: LikesAsked & { scope: LikesScope; label: string; onOpen: (like: GivenLike) => void }) {
  const read = useCallback((part: PartAsked) => listGivenLikes(scope, { days, day, reference, withWords }, part), [scope, days, day, reference, withWords]);
  const columns = useMemo((): RecordColumn<GivenLike, Column>[] => [
    whoColumn(scope === 'all'),
    reference
      ? { key: 'about', label: 'Feedback', fixed: true, by: like => like.words, show: like => <Quote words={like.words} /> }
      : { key: 'about', label: withWords ? 'Feedback' : 'Vídeo', fixed: true, by: like => like.title, show: like => <Quote video={like.title} words={like.words} /> },
    whenColumn('likedAt', 'Quando', like => like.likedAt),
  ], [scope, reference, withWords]);
  return <ServerRecordList columns={columns} empty="Nenhuma curtida aqui." find="Buscar por pessoa ou pelo que escreveu" label={label} onOpen={onOpen} opens={like => like.person !== null} read={read} start="likedAt" />;
}

import { Heart } from 'lucide-react';
import { useCallback, useMemo } from 'react';
import { listCommentLikers, listLikers, listWatchers, type CommentLiker, type LikesScope, type Liker, type PartAsked, type VideoWatcher } from '@/api';
import { whoColumn } from '@/collaborators/person/personColumns';
import { heartRed } from '@/comments/commentStyles';
import { countColumn, whenColumn } from '@/drill/recordColumns';
import type { RecordColumn } from '@/drill/RecordTable';
import { ServerRecordList } from '@/drill/ServerRecordList';

interface Of<Row> { scope: LikesScope; label: string; onOpen: (row: Row) => void }
const find = 'Buscar por nome ou login';
const known = (row: { person: string | null }) => row.person !== null;

/** Who liked something in the period, whoever liked the most first. */
export function Likers({ scope, label, days, onOpen }: Of<Liker> & { days?: number }) {
  const read = useCallback((part: PartAsked) => listLikers(scope, days, part), [scope, days]);
  const columns = useMemo((): RecordColumn<Liker, 'name' | 'likes' | 'feedbacks' | 'likedAt'>[] => [
    whoColumn(scope === 'all'),
    countColumn('likes', 'Curtidas', liker => liker.likes),
    countColumn('feedbacks', 'Feedbacks', liker => liker.feedbacks),
    whenColumn('likedAt', 'Última curtida', liker => liker.likedAt, 'max-sm:hidden'),
  ], [scope]);
  return <ServerRecordList columns={columns} empty="Ninguém curtiu neste período." find={find} label={label} onOpen={onOpen} opens={known} read={read} start="likes" />;
}

/** Who watched a video, whoever watched the most first, and which of them liked it. */
export function Watchers({ scope, label, reference, onOpen }: Of<VideoWatcher> & { reference: string }) {
  const read = useCallback((part: PartAsked) => listWatchers(scope, reference, part), [scope, reference]);
  const columns = useMemo((): RecordColumn<VideoWatcher, 'name' | 'watched' | 'liked' | 'lastAt'>[] => [
    whoColumn(scope === 'all'),
    { key: 'watched', label: 'Assistiu', by: watcher => watcher.watched, show: watcher => `${watcher.watched}%`, first: 'descending', className: 'text-right tabular-nums' },
    {
      key: 'liked', label: 'Curtiu', by: watcher => watcher.liked || null, first: 'descending', className: 'text-right',
      show: () => <span className="inline-flex items-center gap-1.5"><Heart aria-hidden="true" className="size-3.5" fill={heartRed} stroke={heartRed} />Sim</span>,
    },
    whenColumn('lastAt', 'Último acesso', watcher => watcher.lastAt, 'max-sm:hidden'),
  ], [scope]);
  return <ServerRecordList columns={columns} empty="Ninguém assistiu a este vídeo ainda." find={find} label={label} onOpen={onOpen} opens={known} read={read} start="watched" />;
}

/** Who liked a comment, or an answer to one. */
export function CommentLikers({ scope, label, commentId, days, onOpen }: Of<CommentLiker> & { commentId: string; days?: number }) {
  const read = useCallback((part: PartAsked) => listCommentLikers(scope, commentId, days, part), [scope, commentId, days]);
  const columns = useMemo((): RecordColumn<CommentLiker, 'name' | 'likedAt'>[] => [whoColumn(scope === 'all'), whenColumn('likedAt', 'Quando', liker => liker.likedAt)], [scope]);
  return <ServerRecordList columns={columns} empty="Ninguém curtiu este comentário no período." find={find} label={label} onOpen={onOpen} opens={known} read={read} start="likedAt" />;
}

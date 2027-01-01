import { useCallback, useMemo } from 'react';
import { listLikedComments, type LikedComment, type LikesScope, type PartAsked } from '@/api';
import { whoColumn } from '@/collaborators/person/personColumns';
import { Badge } from '@/components/ui/badge';
import { countColumn, whenColumn } from '@/drill/recordColumns';
import type { RecordColumn } from '@/drill/RecordTable';
import { ServerRecordList } from '@/drill/ServerRecordList';
import { Quote } from './Quote';

type Column = 'author' | 'words' | 'likes' | 'sentAt';

/** The comments and answers under the videos: the ones written in the period or, `liked`, the ones that got a like in it. */
export function LikedComments({ scope, label, days, liked = false, onOpen }: {
  scope: LikesScope; label: string; days?: number; liked?: boolean; /** Shows who liked it. */ onOpen: (comment: LikedComment) => void;
}) {
  const read = useCallback((part: PartAsked) => listLikedComments(scope, { days, liked }, part), [scope, days, liked]);
  const columns = useMemo((): RecordColumn<LikedComment, Column>[] => {
    const who = whoColumn(scope === 'all');
    return [
      { ...who, key: 'author', label: 'Quem escreveu', by: comment => comment.author ?? (comment.fromOperation ? 'Equipe SIPAT Online' : 'Pessoa removida'),
        show: comment => (comment.fromOperation ? <strong className="font-semibold">Equipe SIPAT Online</strong> : who.show?.({ person: comment.author, login: null, company: comment.company })) },
      { key: 'words', label: 'Comentário', fixed: true, by: comment => comment.body, show: comment => <span className="grid justify-items-start gap-1">
        <Quote video={comment.title} words={comment.body} />{comment.answer && <Badge variant="neutral">Resposta</Badge>}
      </span> },
      countColumn('likes', 'Curtidas', comment => comment.likes),
      whenColumn('sentAt', 'Quando', comment => comment.sentAt, 'max-sm:hidden'),
    ];
  }, [scope]);
  return <ServerRecordList columns={columns} empty={liked ? 'Nenhum comentário foi curtido neste período.' : 'Nenhum comentário neste período.'} find="Buscar por pessoa ou pelo que escreveu" label={label}
    onOpen={onOpen} opens={comment => comment.likes > 0} read={read} start={liked ? 'likes' : 'sentAt'} />;
}

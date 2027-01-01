import type { LikesScope } from '@/api';
import { personKind, personStep } from '@/collaborators/person/personStep';
import { personView } from '@/collaborators/person/personView';
import { DrillPanel, type DrillView, type DrillViews } from '@/drill/DrillPanel';
import type { Drill } from '@/drill/useDrill';
import { calendarDay } from '@/lib/format';
import { GivenLikes } from './GivenLikes';
import { CommentLikers, Likers, Watchers } from './LikePeople';
import { LikedComments } from './LikedComments';
import { likeStep } from './likeSteps';

/**
 * What is behind the numbers of the likes: each like, who gave it, who watched and what was said and, of each person,
 * the training to the last video.
 */
export function LikesDrill({ drill, scope, days, period, titles }: {
  drill: Drill; scope: LikesScope;
  /** How far back the page is looking, and how it says it. */
  days: number | undefined; period: string;
  /** The name of each video on the page, by its reference. */
  titles: ReadonlyMap<string, string>;
}) {
  const toPerson = (row: { personId: string; companyId: string }) => drill.open(personStep(row.personId, scope === 'all' ? row.companyId : undefined));
  const toComment = (comment: { id: string }) => drill.open(likeStep.comment(comment.id));
  const list = { scope, onOpen: toPerson };
  const of = (title: string, body: (label: string) => DrillView['body']): DrillView => ({ title, description: period, body: body(title) });
  const video = (reference: string, description: string, body: DrillView['body']): DrillView =>
    ({ title: titles.get(reference) ?? 'Vídeo', named: titles.has(reference), description, body });
  const views: DrillViews = {
    curtidas: () => of('Curtidas nos vídeos', label => <GivenLikes {...list} days={days} label={label} />),
    dia: day => (Number.isNaN(Date.parse(day)) ? null : { title: `Curtidas de ${calendarDay(day)}`, body: <GivenLikes {...list} day={day} label="Curtidas do dia" /> }),
    video: reference => video(reference, 'Quem curtiu', <GivenLikes {...list} days={days} label="Quem curtiu" reference={reference} />),
    assistiram: reference => video(reference, 'Quem assistiu, desde o início', <Watchers {...list} label="Quem assistiu" reference={reference} />),
    pessoas: () => of('Pessoas que curtiram', label => <Likers {...list} days={days} label={label} />),
    feedbacks: () => of('Feedbacks das curtidas', label => <GivenLikes {...list} days={days} label={label} withWords />),
    comentarios: () => of('Comentários e respostas', label => <LikedComments days={days} label={label} onOpen={toComment} scope={scope} />),
    comentados: () => of('Comentários curtidos', label => <LikedComments days={days} label={label} liked onOpen={toComment} scope={scope} />),
    comentario: id => of('Quem curtiu o comentário', label => <CommentLikers {...list} commentId={id} days={days} label={label} />),
    [personKind]: about => personView(about, { companyId: scope === 'all' ? undefined : scope ?? undefined }),
  };
  return <DrillPanel drill={drill} views={views} />;
}

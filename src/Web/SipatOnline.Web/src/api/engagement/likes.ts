import { manyCompanies, operationCatalogLinks, requestJson } from '../http';
import { queryString, type Part, type PartAsked } from '../query';

// ---------- Curtidas dos vídeos ----------

/** The view of the likes: the operation's, of any company, or the administrator's, of their own. `comments`: under the videos; `feedbacks`: of the likes (the box after liking). */
export interface VideoLikeCompany { id: string; name: string; likes: number }
export interface VideoLikeWords { author: string; company: string; body: string; sentAt: string; video: string | null; likes: number }
export interface VideoLikeRow {
  reference: string; title: string; picture: string | null; frame: string | null; provider: string; likes: number; viewers: number; rate: number;
  comments: number; feedbacks: number; lastLikedAt: string; companies: VideoLikeCompany[];
}
/** Everything said about one video: every feedback of its likes and every comment under it, with its answers. */
export interface VideoLikeThread { author: string; company: string; body: string; sentAt: string; replies: VideoLikeWords[]; likes: number }
export interface VideoLikeConversation { feedback: VideoLikeWords[]; comments: VideoLikeThread[] }
/** Whose likes: a company's, named by the operation; every company's, for the operation; or (null) those of the company of who is signed in. */
export type LikesScope = string | 'all' | null;
const likesOf = (scope: LikesScope): string => (scope ? manyCompanies('/video-likes') : '/api/admin/video-likes');
export const getVideoLikeConversation = (reference: string, companyId: LikesScope): Promise<VideoLikeConversation> => {
  const query = new URLSearchParams({ reference });
  if (companyId && companyId !== 'all') query.set('companyId', companyId);
  return requestJson<VideoLikeConversation>(`${likesOf(companyId)}/conversation?${query.toString()}`);
};
/** A comment (or an answer) among the most liked, with the video it is under. */
export interface VideoLikeTopComment {
  id: number; author: string; company: string; body: string; sentAt: string; likes: number; answer: boolean; video: string; picture: string | null; frame: string | null;
}
export interface VideoLikeAttention { reference: string; title: string; picture: string | null; frame: string | null; viewers: number; likes: number; rate: number }
export interface VideoLikeReport {
  likes: number; previousLikes: number | null; videos: number; people: number; comments: number; replies: number; commentLikes: number; feedbacks: number; rate: number;
  days: { day: string; likes: number }[]; companies: VideoLikeCompany[]; rows: VideoLikeRow[]; attention: VideoLikeAttention[]; latestFeedback: VideoLikeWords[];
  topComments: VideoLikeTopComment[];
}
export const getVideoLikeReport = (companyId: LikesScope, days?: number): Promise<VideoLikeReport> => {
  const query = new URLSearchParams();
  if (companyId && companyId !== 'all') query.set('companyId', companyId);
  if (days) query.set('days', String(days));
  const text = query.toString();
  const report = requestJson<VideoLikeReport>(`${likesOf(companyId)}${text ? `?${text}` : ''}`);
  // the company's report gives the company's own picture routes; the operation inside it reads them by the catalog's
  return companyId ? report : report.then(operationCatalogLinks);
};

// ---------- quem está em cada número ----------

/** Whose a like or a view is. Without a name, the account is gone and what it did is still counted. */
interface LikePerson { personId: string; person: string | null; login: string | null; companyId: string; company: string | null }
export interface GivenLike extends LikePerson { id: string; reference: string; title: string; likedAt: string; words: string | null }
export interface Liker extends LikePerson { id: string; likes: number; feedbacks: number; likedAt: string }
export interface CommentLiker extends LikePerson { id: string; likedAt: string }
/** `watched`: from 0 to 100. */
export interface VideoWatcher extends LikePerson { id: string; watched: number; liked: boolean; lastAt: string }
/** `author` null: the operation wrote it (`fromOperation`), or the account is gone. */
export interface LikedComment {
  id: string; answer: boolean; author: string | null; fromOperation: boolean; companyId: string; company: string | null; reference: string; title: string; body: string; sentAt: string; likes: number;
}

/** One of the lists, with what tells each line from the others. */
async function likeList<Row extends object>(scope: LikesScope, list: string, asked: Parameters<typeof queryString>[0], idOf: (row: Row) => string): Promise<Part<Row & { id: string }>> {
  const part = await requestJson<Part<Row>>(`${likesOf(scope)}/${list}${queryString({ ...asked, companyId: scope === 'all' ? null : scope })}`);
  return { ...part, items: part.items.map(row => ({ ...row, id: idOf(row) })) };
}

/** Which likes: of the last `days` or of one `day`, of every video or of one, all or only the ones that came with words. */
export interface LikesAsked { days?: number; day?: string; reference?: string; withWords?: boolean }
export const listGivenLikes = (scope: LikesScope, which: LikesAsked, part: PartAsked): Promise<Part<GivenLike>> =>
  likeList<Omit<GivenLike, 'id'>>(scope, 'given', { ...which, ...part }, like => `${like.personId}_${like.reference}`);
export const listLikers = (scope: LikesScope, days: number | undefined, part: PartAsked): Promise<Part<Liker>> =>
  likeList<Omit<Liker, 'id'>>(scope, 'people', { days, ...part }, liker => liker.personId);
export const listWatchers = (scope: LikesScope, reference: string, part: PartAsked): Promise<Part<VideoWatcher>> =>
  likeList<Omit<VideoWatcher, 'id'>>(scope, 'watchers', { reference, ...part }, watcher => watcher.personId);
/** The comments written in the days or, `liked`, the ones that got a like in them. */
export const listLikedComments = (scope: LikesScope, which: { days?: number; liked?: boolean }, part: PartAsked): Promise<Part<LikedComment>> =>
  likeList<Omit<LikedComment, 'id'> & { id: number | string }>(scope, 'comments', { ...which, ...part }, comment => String(comment.id));
export const listCommentLikers = (scope: LikesScope, commentId: string, days: number | undefined, part: PartAsked): Promise<Part<CommentLiker>> =>
  likeList<Omit<CommentLiker, 'id'>>(scope, `comments/${encodeURIComponent(commentId)}/likes`, { days, ...part }, liker => liker.personId);

import { json, manyCompanies, operationCatalogLinks, request, requestJson } from './http';
import { type Place, placeParams } from './people';
import { rankingQuery } from './ranking';

// ---------- Comentários nos vídeos ----------

/** A comment under a video, with its first answers and how many there are (an answer has none of its own). */
export interface VideoComment {
  id: number; author: string; picture: string | null; mine: boolean; fromOperation: boolean; fromCompany: boolean;
  body: string; sentAt: string; replyCount: number; replies: VideoComment[];
  /** How many liked the comment, and whether the person did. */
  likes: number; liked: boolean;
}
/** `available` false: the company has its comments off, and nothing of them shows. */
export interface VideoCommentPage {
  available: boolean; muted: boolean; moderates: boolean; myName: string; myPicture: string | null; total: number; items: VideoComment[]; more: boolean;
}
const commentsOf = (trackId: string, lessonId: string): string => `/api/learning/tracks/${trackId}/lessons/${lessonId}/comments`;
/** The comments of a video, the newest first; with `before`, the ones older than that one. */
export const listVideoComments = (trackId: string, lessonId: string, before?: number): Promise<VideoCommentPage> =>
  requestJson<VideoCommentPage>(`${commentsOf(trackId, lessonId)}${before === undefined ? '' : `?before=${before}`}`);
export const sendVideoComment = (trackId: string, lessonId: string, text: string, parentId?: number): Promise<VideoComment> =>
  requestJson<VideoComment>(commentsOf(trackId, lessonId), json('POST', { text, parentId }));
export const listVideoCommentReplies = (id: number, after?: number): Promise<VideoComment[]> =>
  requestJson<VideoComment[]>(`/api/learning/comments/${id}/replies${after === undefined ? '' : `?after=${after}`}`);
export const removeVideoComment = (id: number): Promise<unknown> => request(`/api/learning/comments/${id}/remove`, json('POST'));
export const reportVideoComment = (id: number, category: string): Promise<unknown> => request(`/api/learning/comments/${id}/report`, json('POST', { category }));
/** Likes a comment (or an answer) or takes the like back; says how many like it now. */
export const likeVideoComment = (id: number, liked: boolean): Promise<{ liked: boolean; likes: number }> =>
  requestJson<{ liked: boolean; likes: number }>(`/api/learning/comments/${id}/like`, json('PUT', { liked }));

/**
 * The like beside a video (there is no dislike). `count`: how many people of the company liked it. `comment`: the
 * feedback of the person's like (the box after liking), apart from the comments under the video.
 */
export interface VideoLike { liked: boolean; count: number; comment: string | null }
const likeOf = (trackId: string, lessonId: string): string => `/api/learning/tracks/${trackId}/lessons/${lessonId}/like`;
export const getVideoLike = (trackId: string, lessonId: string): Promise<VideoLike> => requestJson<VideoLike>(likeOf(trackId, lessonId));
export const saveVideoLike = (trackId: string, lessonId: string, liked: boolean): Promise<VideoLike> =>
  requestJson<VideoLike>(likeOf(trackId, lessonId), json('PUT', { liked }));
/** Keeps the feedback of the like: the person, the company's administrator and the operation read it. */
export const saveVideoLikeComment = (trackId: string, lessonId: string, text: string): Promise<VideoLike> =>
  requestJson<VideoLike>(`${likeOf(trackId, lessonId)}/comment`, json('PUT', { text }));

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
  author: string; company: string; body: string; sentAt: string; likes: number; answer: boolean; video: string; picture: string | null; frame: string | null;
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

/** The comments of one company in numbers; `enabled` false: its plan has none, or they are turned off. */
export interface CompanyComments { id: string; name: string; isActive: boolean; enabled: boolean; comments: number; questions: number; reported: number; lastAt: string | null }
/** Every company, the ones with nothing written too, for the operation. */
export const listCompanyComments = (): Promise<CompanyComments[]> => requestJson<CompanyComments[]>(manyCompanies('/comments'));

export type CommentView = 'all' | 'questions' | 'reported' | 'removed';
/** A comment as the company's moderation sees it; `reports`: what the open reports are about, never who reported; `removedBy`: null when the author took it back. */
export interface ModeratedComment {
  id: number; authorId: string; author: string; picture: string | null; unit: string | null; mine: boolean; fromOperation: boolean; fromCompany: boolean;
  muted: boolean; body: string; sentAt: string; video: string; training: string; removed: boolean; removedBy: string | null; hidden: boolean;
  preserved: boolean; reports: string[]; parent: { author: string; body: string } | null; replies: ModeratedComment[];
  /** Whoever reads may silence the author, and take their picture down. */
  mayMute?: boolean;
  /** Whoever reads may take it down. */
  mayModerate?: boolean;
}
export interface CommentDesk {
  enabled: boolean; operation: boolean; /** False: the company's plan has no comments. */ inPlan?: boolean; counts: Record<CommentView, number>; trainings: { id: string; title: string }[]; items: ModeratedComment[]; more: boolean;
}
export interface CommentMuted { userId: string; name: string; mutedAt: string }
export interface CommentQuery { view: CommentView; trainingId?: string | null; place?: Place; q?: string; before?: number }
const commentDesk = '/api/admin/comments';
export const listComments = ({ place, ...query }: CommentQuery): Promise<CommentDesk> =>
  requestJson<CommentDesk>(`${commentDesk}${rankingQuery({ ...query, ...placeParams(place) })}`);
/** What waits for someone of the company: comments reported, and questions nobody of it answered. */
export const getCommentAttention = (): Promise<{ reported: number; questions: number }> => requestJson(`${commentDesk}/attention`);
export const saveCommentSettings = (enabled: boolean): Promise<{ enabled: boolean }> => requestJson(`${commentDesk}/settings`, json('PUT', { enabled }));
export const replyToComment = (id: number, text: string): Promise<ModeratedComment> => requestJson<ModeratedComment>(`${commentDesk}/${id}/replies`, json('POST', { text }));
export const removeComment = (id: number): Promise<unknown> => request(`${commentDesk}/${id}/remove`, json('POST'));
export const keepComment = (id: number): Promise<unknown> => request(`${commentDesk}/${id}/keep`, json('POST'));
export const releaseComment = (id: number): Promise<unknown> => request(`${commentDesk}/${id}/release`, json('POST'));
export const listCommentMuted = (): Promise<CommentMuted[]> => requestJson<CommentMuted[]>(`${commentDesk}/muted`);
export const setCommentMuted = (userId: string, muted: boolean): Promise<unknown> => request(`${commentDesk}/muted/${userId}`, json('PUT', { muted }));

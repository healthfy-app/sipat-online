/** The video of a lesson, for a <video> element. */
export const lessonMediaUrl = (lessonId: string): string => `/api/learning/lessons/${encodeURIComponent(lessonId)}/media`;

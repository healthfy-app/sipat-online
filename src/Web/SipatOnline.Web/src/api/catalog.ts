import { fitPicture } from '../pictures/fitPicture';
import type { CompanyPlan } from './companies';
import type { GamificationGameType } from './games';
import { platformCatalog, request, requestJson, trainingEditor } from './http';
import type { PlatformCourseVideo, VideoSubject } from './videos';

export type PlatformCourseStatus = 'Draft' | 'Published';

export interface PlatformCourse {
  id: string;
  title: string;
  description: string | null;
  createdAt: string;
  status: PlatformCourseStatus;
  gamificationEnabled: boolean;
  gameType: GamificationGameType;
  videos: PlatformCourseVideo[];
  modules: CourseModulePlacement[];
  coverUrl: string | null;
  lessons?: PlatformCourseLesson[];
  categoryId?: string | null;
  /** The company the training belongs to; absent or null for a model of Conteúdo. */
  tenantId?: string | null;
  /** A model offered whole as a ready SIPAT: what a Bronze company picks. */
  isReadySipat?: boolean;
  /** Its days open to the participants each on its own date. */
  opensByDay?: boolean;
}

export interface PlatformCourseLesson {
  id: string;
  title: string;
  description: string | null;
  videoIds: string[];
}

export interface CourseLessonDraft {
  id: string | null;
  title: string;
  description: string | null;
  videos: { videoId: string; title: string | null }[];
}

export interface CourseModulePlacement {
  moduleId: string;
  afterVideoCount: number;
  /** The título whose first video this game comes before; empty, it stays with the video before it. */
  opensLessonId?: string | null;
}
export async function deletePlatformCourse(courseId: string): Promise<void> {
  await request(`/api/platform/catalog/courses/${courseId}`, { method: 'DELETE' });
}

export interface PlatformCourseData {
  title: string;
  description: string | null;
  gamificationEnabled: boolean;
}

export interface PlatformCourseUpdate extends PlatformCourseData {
  status: PlatformCourseStatus;
  gameType: GamificationGameType;
}
export let editorBase = platformCatalog;
/**
 * Where the video editor's calls go: the operation's catalog (Conteúdo), or the company's own training, which its
 * administrator edits inside what the plan allows. The page that opens the editor sets it and puts it back on leaving.
 */
export function setEditorScope(scope: 'platform' | 'company'): void {
  editorBase = scope === 'company' ? trainingEditor : platformCatalog;
}

/** What the company's plan lets it change in one of its trainings. */
export interface TrainingAccess { editDetails: boolean; editGrid: boolean; editActivities: boolean; uploadVideo: boolean; plan: string; /** False: it also reaches others, and is only seen. */ own?: boolean }
export interface TrainingEditorData { course: PlatformCourse; access: TrainingAccess; sipatId: string; sipatTitle: string; sipatStatus: string; unavailableVideoIds?: string[] }
/**
 * The cover of a company's training (PNG, JPEG or WebP, up to 2 MB), from its card or its page. It goes by the
 * company's own route, which the operation also uses while inside the company.
 */
export async function setTrainingCover(courseId: string, image: File): Promise<void> {
  const form = new FormData();
  // sent no larger than it is ever shown (see fitPicture): the cards and the participants' phones get a light picture
  form.append('cover', await fitPicture(image));
  await request(`${trainingEditor}/courses/${courseId}/cover`, { method: 'PUT', body: form });
}
export async function removeTrainingCover(courseId: string): Promise<void> {
  await request(`${trainingEditor}/courses/${courseId}/cover`, { method: 'DELETE' });
}

/** A company's training as its editor needs it: the content, and what the plan allows. */
export function getTrainingEditor(sipatId: string): Promise<TrainingEditorData> {
  return requestJson<TrainingEditorData>(`${trainingEditor}/sipats/${sipatId}`);
}
export function listSubjects(): Promise<VideoSubject[]> {
  return requestJson<VideoSubject[]>('/api/platform/catalog/subjects');
}
export function createSubject(name: string): Promise<VideoSubject> {
  return requestJson<VideoSubject>('/api/platform/catalog/subjects', { method: 'POST', body: JSON.stringify({ name }) });
}
export function deleteSubject(subjectId: string): Promise<void> {
  return request(`/api/platform/catalog/subjects/${subjectId}`, { method: 'DELETE' }).then(() => undefined);
}

export function listPlatformCourses(): Promise<PlatformCourse[]> {
  return requestJson<PlatformCourse[]>('/api/platform/catalog/courses');
}

export function createPlatformCourse(data: PlatformCourseData): Promise<PlatformCourse> {
  return requestJson<PlatformCourse>('/api/platform/catalog/courses', {
    method: 'POST',
    body: JSON.stringify(data),
  });
}

export function updatePlatformCourse(
  courseId: string,
  data: PlatformCourseUpdate,
): Promise<PlatformCourse> {
  return requestJson<PlatformCourse>(`${editorBase}/courses/${courseId}`, {
    method: 'PUT',
    body: JSON.stringify(data),
  });
}

export function duplicatePlatformCourse(courseId: string): Promise<PlatformCourse> {
  return requestJson<PlatformCourse>(`/api/platform/catalog/courses/${courseId}/duplicate`, {
    method: 'POST',
  });
}

export function setPlatformCourseStructure(
  courseId: string,
  lessons: CourseLessonDraft[],
): Promise<PlatformCourse> {
  return requestJson<PlatformCourse>(`${editorBase}/courses/${courseId}/structure`, {
    method: "PUT",
    body: JSON.stringify({ lessons }),
  });
}

export async function setPlatformCourseCover(courseId: string, file: File): Promise<PlatformCourse> {
  const formData = new FormData();
  formData.append('cover', await fitPicture(file));
  return requestJson<PlatformCourse>(`${editorBase}/courses/${courseId}/cover`, {
    method: 'PUT',
    body: formData,
  });
}

export function removePlatformCourseCover(courseId: string): Promise<PlatformCourse> {
  return requestJson<PlatformCourse>(`${editorBase}/courses/${courseId}/cover`, {
    method: 'DELETE',
  });
}

export function setPlatformCourseModules(
  courseId: string,
  items: CourseModulePlacement[],
): Promise<PlatformCourse> {
  return requestJson<PlatformCourse>(`${editorBase}/courses/${courseId}/modules`, {
    method: 'PUT',
    body: JSON.stringify({ items }),
  });
}
/** Which assuntos each plan cannot use (everything not listed is available). */
export interface PlanSubjects {
  /** companyId is set on an assunto with one company's internal videos: only that company sees it, and only on Diamante. */
  courses: { id: string; title: string; description: string | null; videoCount: number; categoryId?: string | null; companyId?: string | null }[];
  excluded: Record<string, string[]>;
}
export function getPlanSubjects(): Promise<PlanSubjects> {
  return requestJson<PlanSubjects>('/api/platform/catalog/plan-subjects');
}
export async function setPlanSubjects(plan: CompanyPlan, excludedCourseIds: string[]): Promise<void> {
  await request(`/api/platform/catalog/plan-subjects/${plan}`, { method: 'PUT', body: JSON.stringify({ excludedCourseIds }) });
}
/** Makes an assunto the internal videos of one company (Diamante), or gives it back to every company (null). */
export async function setSubjectCompany(courseId: string, companyId: string | null): Promise<void> {
  await request(`/api/platform/catalog/plan-subjects/courses/${courseId}/company`, { method: 'PUT', body: JSON.stringify({ companyId }) });
}

export interface CourseCategory { id: string; name: string; courseCount: number }

export function listCourseCategories(): Promise<CourseCategory[]> {
  return requestJson<CourseCategory[]>('/api/platform/catalog/categories');
}

export function createCourseCategory(name: string): Promise<CourseCategory> {
  return requestJson<CourseCategory>('/api/platform/catalog/categories', { method: 'POST', body: JSON.stringify({ name }) });
}

export async function renameCourseCategory(id: string, name: string): Promise<void> {
  await request(`/api/platform/catalog/categories/${id}`, { method: 'PUT', body: JSON.stringify({ name }) });
}

export async function deleteCourseCategory(id: string): Promise<void> {
  await request(`/api/platform/catalog/categories/${id}`, { method: 'DELETE' });
}

export async function setCourseCategory(courseId: string, categoryId: string | null): Promise<void> {
  await request(`/api/platform/catalog/courses/${courseId}/category`, { method: 'PUT', body: JSON.stringify({ categoryId }) });
}

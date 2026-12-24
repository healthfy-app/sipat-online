import type { PlatformCourse } from '../api';
import type { CourseSettingsValues } from './CourseConfigureStep';
import { getCourseDescription } from './courseFormat';

export function settingsFrom(course: PlatformCourse): CourseSettingsValues {
  return {
    title: course.title,
    description: getCourseDescription(course.description),
    gamificationEnabled: course.gamificationEnabled,
    gameType: course.gameType,
    categoryId: course.categoryId ?? null,
    readySipat: course.isReadySipat ?? false,
  };
}

export const sameSettings = (a: CourseSettingsValues, b: CourseSettingsValues) =>
  a.title === b.title && a.description === b.description
  && a.gamificationEnabled === b.gamificationEnabled && a.gameType === b.gameType && a.categoryId === b.categoryId && a.readySipat === b.readySipat;

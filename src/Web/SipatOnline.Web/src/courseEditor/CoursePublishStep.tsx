import type { Ref } from 'react';
import type { PlatformCourse, PlatformCourseStatus } from '@/api';
import CourseStepHeading, { StepPage } from './CourseStepHeading';
import PublishActionCard from './PublishActionCard';
import PublishDetailsCard from './PublishDetailsCard';

export default function CoursePublishStep({
  course,
  title,
  description,
  gamificationEnabled,
  status,
  busy,
  dirty,
  isSaving,
  headingRef,
  onReviewSettings,
  onPublish,
  onUnpublish,
}: {
  course: PlatformCourse;
  title: string;
  description: string;
  gamificationEnabled: boolean;
  status: PlatformCourseStatus;
  busy: boolean;
  dirty: boolean;
  isSaving: boolean;
  headingRef: Ref<HTMLHeadingElement>;
  onReviewSettings: () => void;
  onPublish: () => void;
  onUnpublish: () => void;
}) {
  return (
    <StepPage label="Revisar e publicar">
      <CourseStepHeading eyebrow="Etapa 3 · Publicar" headingRef={headingRef} status={status} title="Revisar e publicar">
        Confira os dados e os requisitos antes de disponibilizar o treinamento para as empresas.
      </CourseStepHeading>

      <div className="grid items-start gap-4 lg:grid-cols-[minmax(0,1.35fr)_minmax(18rem,0.85fr)]">
        <PublishDetailsCard course={course} description={description} gamificationEnabled={gamificationEnabled} onReviewSettings={onReviewSettings} title={title} />
        <PublishActionCard busy={busy} course={course} description={description} dirty={dirty} isSaving={isSaving} onPublish={onPublish} onUnpublish={onUnpublish} status={status} title={title} />
      </div>
    </StepPage>
  );
}

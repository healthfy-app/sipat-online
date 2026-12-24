import { cn } from '@/lib/utils';
import type { Subject } from '@/sipatBuilder/model';
import { subjectColor } from './subjectColors';
import { leadingInitials } from '@/lib/initials';

/** The picture of an assunto, or its initials on its color. */
export default function SubjectCover({ subject, className }: { subject: Subject; className?: string }) {
  if (subject.coverUrl) return <img alt="" className={cn('shrink-0 rounded-md object-cover', className)} src={subject.coverUrl} />;
  const initials = leadingInitials(subject.title);
  return <span aria-hidden="true" className={cn('grid shrink-0 place-items-center rounded-md text-xs font-bold text-white', className)} style={{ backgroundColor: subjectColor(subject.title) }}>{initials || 'T'}</span>;
}

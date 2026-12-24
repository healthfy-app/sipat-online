import { extrasSuffix } from '@/courseEditor/courseFormat';
import { formatSpan, type Subject } from '@/sipatBuilder/model';

/** How many videos an assunto has and how long they run. */
export const subjectSummary = (subject: Subject) => {
  const extras = subject.extraCount ?? 0;
  const house = subject.videoIds.length - extras;
  return `${house} ${house === 1 ? 'vídeo' : 'vídeos'} · ${formatSpan(subject.totalMs) || '0:00'}${extrasSuffix(extras)}`;
};

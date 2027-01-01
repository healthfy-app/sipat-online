import type { DrillStep } from '@/drill/drillSteps';

/** The first step from each number of the likes, by the name the address gives it. */
export const likeStep = {
  likes: { kind: 'curtidas' },
  people: { kind: 'pessoas' },
  feedbacks: { kind: 'feedbacks' },
  comments: { kind: 'comentarios' },
  likedComments: { kind: 'comentados' },
  day: (day: string) => ({ kind: 'dia', about: day }),
  video: (reference: string) => ({ kind: 'video', about: reference }),
  watchers: (reference: string) => ({ kind: 'assistiram', about: reference }),
  comment: (id: number | string) => ({ kind: 'comentario', about: String(id) }),
} satisfies Record<string, DrillStep | ((about: string) => DrillStep)>;

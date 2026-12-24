import type { ParticipantProgressStatus } from '../participantProgress';

/**
 * The colour of each situation, on the screens and in the spreadsheet. The situation is a scale (finished, in progress,
 * not started), not an identity: green, amber, then greys. It always comes with its label and its number.
 */
export const statusColors: Record<ParticipantProgressStatus, string> = {
  completed: '#0a7a2f',
  'in-progress': '#e8a400',
  'not-started': '#8b9a92',
  'no-tracks': '#c3cbc6',
  inactive: '#e1e6e3',
};

/** The people active on each day: a blue, checked against the green of a situation, because it is not one. */
export const activityColor = '#2a78d6';

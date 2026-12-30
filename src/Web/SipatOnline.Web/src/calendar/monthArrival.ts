/** The side a month comes from: the one it is on, seen from the month that was on the screen. */
export const arrivals = { next: 'motion-safe:animate-month-next', back: 'motion-safe:animate-month-back' } as const;

export type Arrival = keyof typeof arrivals;

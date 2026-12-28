/**
 * The colours the calendar gives, in turn, to the companies that chose none. Eight is as many as stay apart from one
 * another, also for who does not see every colour: the next company takes the first again, and the names tell them apart.
 * Their order is part of it (neighbours differ the most), so a new colour does not go in the middle.
 */
export const companyColors = ['#257de0', '#f47230', '#00b894', '#f2a600', '#ee7fac', '#008a17', '#6a4ce2', '#ec4647'] as const;

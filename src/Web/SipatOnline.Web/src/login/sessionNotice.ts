// whether the next login page has to say that the session ran out
let pending = false;

export const noteSessionEnded = (): void => { pending = true; };
export const sessionHadEnded = (): boolean => pending;
export const forgetSessionEnd = (): void => { pending = false; };

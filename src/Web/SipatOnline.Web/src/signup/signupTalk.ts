import { ApiError } from '@/api';

const offline = 'Sem conexão com o servidor. Confira a internet e tente de novo.';
export const say = (error: unknown) => (error instanceof TypeError ? offline : error instanceof Error ? error.message : 'Não foi possível concluir. Tente de novo.');
const wait = (milliseconds: number) => new Promise(resolve => window.setTimeout(resolve, milliseconds));
/** The answer did not come, or the server is taking breath with everyone signing up at once: asking again is the thing to do. */
export const isPassing = (error: unknown) => error instanceof TypeError ||
  (error instanceof ApiError && (error.code === 'signup.busy' || error.status >= 502 || (error.status === 429 && !error.code)));
/** Longer each time, and never the same for everyone, so a whole shift does not come back at the same instant. */
export const breath = (tries: number) => wait(Math.min(14_000, 1200 * 2 ** tries) + Math.random() * 800);

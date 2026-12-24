import type { CompanyPlan } from './companies';

export class ApiError extends Error {
  constructor(
    message: string,
    public readonly status: number,
    public readonly code?: string,
    /** Refused by the company's plan: the first plan that has it, and what it is. */
    public readonly plan?: CompanyPlan,
    public readonly feature?: string,
    /** Refused because the company's SIPAT is over: its last open day (yyyy-MM-dd) and its name. */
    public readonly accessUntil?: string,
    public readonly company?: string,
  ) {
    super(message);
    this.name = 'ApiError';
  }
}

export const offlineMessage = 'Sem conexão com o servidor. Confira a internet e tente de novo.';

/**
 * The request never got an answer: the network's error, in words a person reads (the browser's own say "Failed to fetch"
 * or "Load failed"). It stays a TypeError, which is how a retry tells it apart from a refusal.
 */
export class OfflineError extends TypeError {
  constructor(cause?: unknown) {
    super(offlineMessage, { cause });
    this.name = 'OfflineError';
  }
}
/** A network failure as `OfflineError`; anything else (a cancel, a refusal) as it came. */
export const asOffline = (error: unknown): unknown => (error instanceof TypeError && !(error instanceof OfflineError) ? new OfflineError(error) : error);

export const companyClosedCode = 'sipat.company_closed';
export const trainingEndedCode = 'sipat.training_ended';
const inAdministration = (): boolean => typeof window !== 'undefined' && /^\/(admin|platform)(\/|$)/.test(window.location.pathname);

export async function readError(response: Response): Promise<ApiError> {
  let message = `Não foi possível concluir a solicitação (HTTP ${response.status}).`;

  let code: string | undefined;
  let plan: CompanyPlan | undefined;
  let feature: string | undefined;
  let accessUntil: string | undefined;
  let company: string | undefined;
  try {
    const problem = (await response.json()) as { detail?: string; title?: string; code?: string; plan?: CompanyPlan; feature?: string; accessUntil?: string; company?: string };
    message = problem.detail ?? problem.title ?? message;
    code = problem.code;
    if (response.status === 403) ({ plan, feature } = problem);
    if (code === companyClosedCode) ({ accessUntil, company } = problem);
    // the server's words for an ended training are for administrators (they mention Duplicar); who is only taking it reads its own
    if (code === trainingEndedCode && !inAdministration()) message = 'Este treinamento já terminou.';
  } catch (error) {
    if (!(error instanceof SyntaxError)) {
      throw error;
    }
  }

  return new ApiError(message, response.status, code, plan, feature, accessUntil, company);
}

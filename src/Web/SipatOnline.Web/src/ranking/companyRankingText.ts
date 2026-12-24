export const percent = (part: number, total: number) => (total > 0 ? Math.round(part / total * 100) : 0);
export const message = (failure: unknown, fallback: string) => (failure instanceof Error ? failure.message : fallback);

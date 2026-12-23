export const whole = (value: number) => value.toLocaleString('pt-BR');
export const plural = (count: number, one: string, many: string) => `${whole(count)} ${count === 1 ? one : many}`;
export const percent = (part: number, total: number) => (total > 0 ? Math.round(part / total * 100) : 0);
export const message = (failure: unknown, fallback: string) => (failure instanceof Error ? failure.message : fallback);

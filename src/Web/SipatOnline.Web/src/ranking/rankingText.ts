// how the ranking writes its numbers
export const whole = (value: number) => value.toLocaleString('pt-BR');
export const plural = (count: number, one: string, many: string) => `${whole(count)} ${count === 1 ? one : many}`;

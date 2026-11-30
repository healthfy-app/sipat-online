import type { SignupAlert, SignupFieldRule, SignupLink, SignupWaiting } from '@/api';

/** Said by whatever changes who is waiting, so the number in the menu follows without a reload. */
export const signupChanged = 'sipat:signup-changed';

export const say = (error: unknown): string => (error instanceof TypeError ? 'Sem conexão com o servidor. Confira a internet e tente de novo.'
  : error instanceof Error ? error.message : 'Não foi possível concluir. Tente de novo.');

export const whole = (value: number): string => value.toLocaleString('pt-BR');

export const stateText: Record<SignupLink['state'], string> = { open: 'Aberto', closed: 'Encerrado', expired: 'Prazo terminou', full: 'Sem vagas' };

export const fieldText: Record<SignupFieldRule, string> = { none: 'Não pedir', optional: 'Opcional', required: 'Obrigatório' };

/** Why someone waiting needs a closer look, in words. */
export function alertText(alert: SignupAlert, person: Pick<SignupWaiting, 'listName'>): string {
  switch (alert) {
    case 'off_list': return 'Não está na lista do RH';
    case 'other_name': return `Na lista, essa matrícula é de ${person.listName ?? 'outra pessoa'}`;
    case 'claimed': return 'Essa matrícula da lista já foi usada';
    case 'taken': return 'Já existe um acesso com esse login';
    case 'same_name': return 'Já existe um colaborador com esse nome';
  }
}

/** "há 3 min", "há 2 h", "ontem", or the date. */
export function ago(date: string, now = Date.now()): string {
  const minutes = Math.floor((now - new Date(date).getTime()) / 60_000);
  if (minutes < 1) return 'agora';
  if (minutes < 60) return `há ${minutes} min`;
  if (minutes < 24 * 60) return `há ${Math.floor(minutes / 60)} h`;
  return minutes < 48 * 60 ? 'ontem' : new Date(date).toLocaleDateString('pt-BR');
}

/** The day a link ends, for a date field (aaaa-mm-dd), where the person is. */
export function dayOf(date: Date): string {
  const two = (value: number) => String(value).padStart(2, '0');
  return `${date.getFullYear()}-${two(date.getMonth() + 1)}-${two(date.getDate())}`;
}
/** The end of that day, as the server keeps it: "até 30/12" includes the 30th. */
export const endOfDay = (day: string): string => new Date(`${day}T23:59:59`).toISOString();

import { daysUntil, lastDayOf } from '@/access/dates';
import type { DrawChances, DrawMode, DrawPrize, DrawRound, DrawRule, DrawTraining } from '@/api';
import { brasiliaTime, brasiliaZone } from '@/lib/format';

// draws are set and drawn in Brasília time, so every screen says their dates and hours there, wherever it is opened

/** The moment of a draw set ahead, in Brasília: "sex., 18/12 às 17:20". */
export const drawWhen = (value: string) => {
  const at = new Date(value);
  const date = at.toLocaleDateString('pt-BR', { weekday: 'short', day: '2-digit', month: '2-digit', timeZone: brasiliaZone });
  return `${date} às ${brasiliaTime(at)}`;
};
/** The same moment said in full, for the person: "sexta-feira, 18/12 às 17:20". */
export const drawWhenLong = (value: string) => {
  const at = new Date(value);
  const date = at.toLocaleDateString('pt-BR', { weekday: 'long', day: '2-digit', month: '2-digit', timeZone: brasiliaZone });
  return `${date} às ${brasiliaTime(at)}`;
};
/** How long until a moment, short: "em 6 min", "em 3 h"; null once it came, or when it is more than a day away. */
export const untilText = (value: string, now: number) => {
  const left = new Date(value).getTime() - now;
  if (left <= 0 || left > 86_400_000) return null;
  const minutes = Math.ceil(left / 60_000);
  return minutes < 60 ? `em ${minutes} min` : `em ${Math.round(minutes / 60)} h`;
};
/** A day of the training (yyyy-MM-dd) said short: "seg., 07/12". */
export const dayShort = (date: string) => new Date(`${date}T12:00:00`).toLocaleDateString('pt-BR', { weekday: 'short', day: '2-digit', month: '2-digit' });
/** The instant of a day (yyyy-MM-dd) at an hour ("HH:mm") in Brasília, which keeps the same hour all year, as the server takes it. */
export const brasiliaInstant = (date: string, time: string) => Date.parse(`${date}T${time}:00-03:00`);

/** Said by the Funcionalidades page when the operation turns the draw on or off, for the menu to ask again. */
export const DRAW_CHANGED = 'sipat:draw-changed';
/** The urn a round is drawn from, as it is said. */
export const whereDrawn = (round: DrawRound) => round.unitName ?? 'Empresa inteira';
export const prizePhotoOf = (list: DrawPrize[], prize: number) => list.find(item => item.prize === prize)?.photo ?? null;

/** What a prize is called on the screens: its name when given, else its place ("1º prêmio"). */
export const prizeLabel = (prize: number, name?: string | null) => (name ? `${prize}º prêmio: ${name}` : `${prize}º prêmio`);

export const rules: { value: DrawRule; label: string; hint: string }[] = [
  { value: 'Completed', label: 'Quem concluiu o treinamento', hint: 'Todos os dias assistidos.' },
  { value: 'Half', label: 'Quem fez pelo menos metade', hint: 'Metade dos dias ou mais.' },
  { value: 'Everyone', label: 'Todos que receberam', hint: 'Mesmo quem não começou.' },
];
export const chancesOptions: { value: DrawChances; label: string; hint: string }[] = [
  { value: 'One', label: 'Uma chance por pessoa', hint: 'Todos com a mesma chance.' },
  { value: 'PerDay', label: 'Uma chance por dia concluído', hint: 'Quem fez mais dias tem mais chances.' },
];
export const modes: { value: DrawMode; label: string; hint: string }[] = [
  { value: 'Company', label: 'Empresa inteira', hint: 'Uma urna só, com todas as unidades marcadas.' },
  { value: 'Unit', label: 'Por unidade', hint: 'Cada unidade sorteia os seus prêmios, entre os colegas dela.' },
];
export const ruleLabel = (rule: DrawRule) => rules.find(item => item.value === rule)?.label ?? rule;
export const chancesLabel = (chances: DrawChances) => chancesOptions.find(item => item.value === chances)?.label ?? chances;

/**
 * Where a training stands for its draw: its last day is today ("today"), it ended without a published draw ("due"),
 * it ends within a week ("soon", with the days left), or its draw is out ("published"). Older or later ones say nothing.
 */
export type DrawMoment = { kind: 'today' | 'due' | 'published'; training: DrawTraining } | { kind: 'soon'; training: DrawTraining; days: number };

export function drawMoment(trainings: DrawTraining[], now = new Date()): DrawMoment | null {
  const moments = trainings.flatMap((training): DrawMoment[] => {
    const left = daysUntil(lastDayOf(training.endsAt), now);
    const published = training.draws.some(draw => draw.status === 'Published');
    if (published) return left >= -7 ? [{ kind: 'published', training }] : [];
    if (left === 0) return [{ kind: 'today', training }];
    if (left < 0 && left >= -14) return [{ kind: 'due', training }];
    if (left > 0 && left <= 7) return [{ kind: 'soon', training, days: left }];
    return [];
  });
  const order = ['today', 'due', 'soon', 'published'];
  return moments.sort((a, b) => order.indexOf(a.kind) - order.indexOf(b.kind))[0] ?? null;
}

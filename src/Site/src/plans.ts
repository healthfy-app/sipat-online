import { Award, BookOpenCheck, CalendarClock, ChartColumn, Clapperboard, Copy, Gamepad2, ImagePlus, LayoutGrid, MessageCircle, MessagesSquare, Palette, Trophy, Users, type LucideIcon } from 'lucide-react';

export type PlanName = 'Bronze' | 'Prata' | 'Ouro' | 'Diamante';
export const planNames: PlanName[] = ['Bronze', 'Prata', 'Ouro', 'Diamante'];

export interface Plan {
  name: PlanName;
  pitch: string;
  cta: string;
  /** What the list below starts with: each plan has everything of the one before. */
  head: string;
  features: { icon: LucideIcon; text: string }[];
}

/**
 * What each plan adds to the one before. The platform decides what a plan allows (PlanFeatures in the server and
 * plans/offers.ts in src/Web); this copy says the same in the site's words, so a change of plan there is a change here.
 */
export const plans: Plan[] = [
  {
    name: 'Bronze', pitch: 'Treinamentos prontos da SIPAT Online, no ar na data que você escolher.', cta: 'Começar no Bronze', head: 'Para começar:',
    features: [
      { icon: BookOpenCheck, text: 'Treinamentos prontos da SIPAT Online' },
      { icon: CalendarClock, text: 'Escolha a data e publique na hora' },
      { icon: ChartColumn, text: 'Relatório por dia de quem assistiu' },
      { icon: Award, text: 'Certificado padrão para cada pessoa' },
    ],
  },
  {
    name: 'Prata', pitch: 'Monte a SIPAT do jeito da sua empresa.', cta: 'Montar no Prata', head: 'Tudo do Bronze, mais:',
    features: [
      { icon: LayoutGrid, text: 'Monte a semana vídeo a vídeo, dia a dia' },
      { icon: CalendarClock, text: 'Datas, publicação e encerramento' },
      { icon: ImagePlus, text: 'Nome e capa do treinamento' },
      { icon: Users, text: 'Um treinamento para cada unidade e setor' },
      { icon: Copy, text: 'Duplique um treinamento inteiro' },
    ],
  },
  {
    name: 'Ouro', pitch: 'A SIPAT com a marca da sua empresa.', cta: 'Quero o Ouro', head: 'Tudo do Prata, mais:',
    features: [
      { icon: Palette, text: 'Logo e cores da empresa no portal' },
      { icon: ImagePlus, text: 'A capa da campanha na tela de entrada' },
      { icon: Award, text: 'Certificado com a cara da empresa' },
    ],
  },
  {
    name: 'Diamante', pitch: 'Tudo, com jogos, ranking, vídeos próprios e chat.', cta: 'Quero o Diamante', head: 'Tudo do Ouro, mais:',
    features: [
      { icon: Gamepad2, text: 'Mais de 200 jogos e quiz entre os vídeos' },
      { icon: Trophy, text: 'Ranking de pessoas, setores e unidades' },
      { icon: Clapperboard, text: 'Vídeos da própria empresa, 20 GB' },
      { icon: MessagesSquare, text: 'Comentários embaixo dos vídeos' },
      { icon: MessageCircle, text: 'Chat da empresa, com moderação' },
    ],
  },
];

/** The metal of each plan, the same of the platform (plans/metal.ts in src/Web): whatever sells a plan is made of it. */
export const metal: Record<PlanName, string> = {
  Bronze: 'bg-linear-to-br from-[#f7dcc0] via-[#e0a672] to-[#c38450] text-[#3d1f08]',
  Prata: 'bg-linear-to-br from-[#fafbfc] via-[#d6dde3] to-[#aab6c0] text-[#1b2733]',
  Ouro: 'bg-linear-to-br from-[#ffedbd] via-[#ffd166] to-[#eab02a] text-[#3d2c00]',
  Diamante: 'bg-linear-to-br from-[#effaff] via-[#a6e1fb] to-[#4fb9ea] text-[#06364f]',
};

export const isPlanName = (value: string | null): value is PlanName => planNames.includes(value as PlanName);

/** The brackets of people the price is set by. Above the last one, the price is a proposal. */
export const brackets = [50, 100, 300, 600, 1000] as const;
export type Bracket = (typeof brackets)[number];

export const bracketOf = (people: number): Bracket | null => brackets.find(top => people <= top) ?? null;

/**
 * The price of each plan for each bracket, in whole reais, for one SIPAT with 30 days of access: the table the owners
 * approved on 07/12/2026, sold as 12 months of access until the partner corrected it on 08/12/2026. Each plan costs a
 * fixed share of Bronze (Prata 1.35, Ouro 1.65, Diamante 2.2), rounded to end in 90.
 * A bracket without a price (null) shows "R$ [preço]" until it gets one.
 */
export const prices: Record<PlanName, Record<Bracket, number | null>> = {
  Bronze: { 50: 390, 100: 590, 300: 990, 600: 1490, 1000: 1990 },
  Prata: { 50: 490, 100: 790, 300: 1290, 600: 1990, 1000: 2690 },
  Ouro: { 50: 590, 100: 990, 300: 1590, 600: 2490, 1000: 3290 },
  Diamante: { 50: 890, 100: 1290, 300: 2190, 600: 3290, 1000: 4390 },
};

export type Price = { kind: 'value'; value: number } | { kind: 'pending' } | { kind: 'proposal' };

export function priceOf(plan: PlanName, people: number): Price {
  const top = bracketOf(people);
  if (!top) return { kind: 'proposal' };
  const value = prices[plan][top];
  return value == null ? { kind: 'pending' } : { kind: 'value', value };
}

/** "R$ 1.490": the prices are whole reais, so no cents. */
export const priceText = (price: Price) =>
  price.kind === 'value' ? price.value.toLocaleString('pt-BR', { style: 'currency', currency: 'BRL', minimumFractionDigits: 0, maximumFractionDigits: 0 })
    : price.kind === 'pending' ? 'R$ [preço]' : 'Sob proposta';

export function bracketText(people: number): string {
  const top = bracketOf(people);
  return top ? `até ${top.toLocaleString('pt-BR')} pessoas` : 'mais de 1.000 pessoas';
}

/** How many people a field says: at least one, and an empty field counts as one while it is typed. */
export const peopleFrom = (value: string) => Math.max(1, Math.min(1_000_000, Number.parseInt(value, 10) || 1));

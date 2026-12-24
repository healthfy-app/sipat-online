import { Award, Crown, Gem, Medal } from 'lucide-react';
import type { ComponentType } from 'react';
import type { CompanyPlan } from '@/api';

export interface PlanInfo {
  id: CompanyPlan;
  label: string;
  /** What the plan adds over the one before, as sold on the site. */
  summary: string;
  icon: ComponentType<{ className?: string }>;
  /** Medal colors: the tile behind the icon and the icon itself. */
  tint: string;
  ink: string;
}

/** The plans of sipatonline.com.br. The operator picks it; the company sees it as the medal beside its logo. */
export const planOptions: PlanInfo[] = [
  { id: 'Bronze', label: 'Bronze', summary: 'Treinamentos prontos, relatórios diários e certificado padrão', icon: Medal, tint: 'var(--color-bronze-tint)', ink: 'var(--color-bronze-ink)' },
  { id: 'Prata', label: 'Prata', summary: 'Tudo do Bronze + personalização da grade de vídeos', icon: Award, tint: 'var(--color-silver-tint)', ink: 'var(--color-silver-ink)' },
  { id: 'Ouro', label: 'Ouro', summary: 'Tudo da Prata + logo, cores e certificado personalizados', icon: Crown, tint: 'var(--color-gold-tint)', ink: 'var(--color-gold-ink)' },
  { id: 'Diamante', label: 'Diamante', summary: 'Tudo do Ouro + jogos e quiz, vídeos da empresa, comentários e chat', icon: Gem, tint: 'var(--color-diamond-tint)', ink: 'var(--color-diamond-ink)' },
];

/** The one to start with, and the one with everything. */
export const firstPlan: CompanyPlan = planOptions[0].id;
export const topPlan: CompanyPlan = planOptions[planOptions.length - 1].id;

export const planInfo = (plan: string | null | undefined): PlanInfo => planOptions.find(item => item.id === plan) ?? planOptions[0];

/** What each plan says of the one above it. */
export const nextPlan: Partial<Record<CompanyPlan, { title: string; text: string }>> = {
  Bronze: { title: 'Deixe a SIPAT com a cara da sua empresa', text: 'No Bronze você escolhe um treinamento pronto e acompanha. No Prata você monta vídeo a vídeo, muda os dias, o nome e a capa.' },
  Prata: { title: 'Coloque a sua marca em tudo', text: 'No Ouro o portal e o certificado saem com a logo, as cores e as imagens da sua empresa.' },
  Ouro: { title: 'Faça o time participar de verdade', text: 'No Diamante entram os jogos e o ranking, os vídeos da sua empresa, os comentários e o chat.' },
};

export const planRank = (plan: CompanyPlan) => planOptions.findIndex(item => item.id === plan);

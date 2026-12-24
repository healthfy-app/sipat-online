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

export interface PlanFeature {
  label: string;
  /** The first plan that includes it; every plan above includes it too. */
  from: CompanyPlan;
}

/** Everything the plans offer, in the order of the site and then what the platform adds, each from the plan that first includes it. */
export const planFeatures: PlanFeature[] = [
  { label: 'Escolher dentre os módulos prontos', from: 'Bronze' },
  { label: 'Relatórios diários de acompanhamento dos treinamentos', from: 'Bronze' },
  { label: 'Certificado padrão', from: 'Bronze' },
  { label: 'Personalização da grade de vídeos', from: 'Prata' },
  { label: 'Inclusão de logos e cores personalizadas', from: 'Ouro' },
  { label: 'Certificado personalizado', from: 'Ouro' },
  { label: 'Inclusão de vídeo interno da empresa na plataforma', from: 'Diamante' },
  { label: 'Quiz ao final de cada módulo', from: 'Diamante' },
  { label: 'Ranking dos jogos', from: 'Diamante' },
  { label: 'Comentários nos vídeos', from: 'Diamante' },
  { label: 'Chat entre os colaboradores', from: 'Diamante' },
];

export const planRank = (plan: CompanyPlan) => planOptions.findIndex(item => item.id === plan);

/** Whether the plan includes the feature (the plans are cumulative). */
export const planIncludes = (plan: CompanyPlan, feature: PlanFeature) => planRank(plan) >= planRank(feature.from);

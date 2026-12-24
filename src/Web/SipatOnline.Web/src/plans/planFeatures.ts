import type { CompanyPlan } from '@/api';
import { planOf } from './offers';
import { firstPlan, planRank } from './planCatalog';

export interface PlanFeature {
  label: string;
  /** The first plan that includes it; every plan above includes it too. */
  from: CompanyPlan;
}

/**
 * Everything the plans offer, in the order of the site and then what the platform adds. What a plan holds back takes its
 * plan from the lock itself, so the table and the padlock always say the same.
 */
export const planFeatures: PlanFeature[] = [
  { label: 'Escolher dentre os módulos prontos', from: firstPlan },
  { label: 'Relatórios diários de acompanhamento dos treinamentos', from: firstPlan },
  { label: 'Certificado padrão', from: firstPlan },
  { label: 'Personalização da grade de vídeos', from: planOf('grid') },
  { label: 'Inclusão de logos e cores personalizadas', from: planOf('branding') },
  { label: 'Certificado personalizado', from: planOf('certificate') },
  { label: 'Inclusão de vídeo interno da empresa na plataforma', from: planOf('videos') },
  { label: 'Quiz ao final de cada módulo', from: planOf('games') },
  { label: 'Ranking dos jogos', from: planOf('ranking') },
  { label: 'Comentários nos vídeos', from: planOf('comments') },
  { label: 'Chat entre os colaboradores', from: planOf('chat') },
];

/** Whether the plan includes the feature (the plans are cumulative). */
export const planIncludes = (plan: CompanyPlan, feature: PlanFeature) => planRank(plan) >= planRank(feature.from);

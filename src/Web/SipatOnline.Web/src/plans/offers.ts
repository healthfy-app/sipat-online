import { Award, CalendarClock, Clapperboard, Copy, Gamepad2, ImagePlus, LayoutGrid, MessageCircle, MessagesSquare, Palette, Trophy, Users, type LucideIcon } from 'lucide-react';
import { salesConversation } from '@/addresses';
import type { CompanyCapabilities, CompanyPlan } from '@/api';
import { planRank, topPlan } from './planCatalog';

/** What a screen can find locked: each is sold by a plan, and says so in its own words. */
export type PlanLock = 'grid' | 'stage' | 'cover' | 'audience' | 'duplicate' | 'branding' | 'certificate' | 'games' | 'ranking' | 'videos' | 'comments' | 'chat';

export interface PlanOffer {
  /** The first plan that has it. */
  from: CompanyPlan;
  icon: LucideIcon;
  /** As the menu and the buttons call it. */
  name: string;
  /** The promise, in the place of what the person was about to do. */
  title: string;
  text: string;
  points: string[];
}

export const offers: Record<PlanLock, PlanOffer> = {
  grid: {
    from: 'Prata', icon: LayoutGrid, name: 'Montar a própria SIPAT',
    title: 'Monte a SIPAT do jeito da sua empresa',
    text: 'Escolha vídeo a vídeo, dia a dia, e deixe a semana com a cara do seu time.',
    points: ['Toda a biblioteca de vídeos, com busca por assunto', 'Arraste, troque e reordene os vídeos de cada dia', 'Slogan de cada dia, mais dias ou menos dias', 'Nome e capa do seu treinamento'],
  },
  stage: {
    from: 'Prata', icon: CalendarClock, name: 'Datas e publicação',
    title: 'Decida quando cada treinamento acontece',
    text: 'Mude as datas, publique, encerre e reative os treinamentos da sua empresa na hora que quiser.',
    points: ['Data de cada dia e data limite', 'Todos os dias abertos, ou cada um só na sua data', 'Publique e atualize quando quiser', 'Encerre, reative e exclua treinamentos'],
  },
  cover: {
    from: 'Prata', icon: ImagePlus, name: 'Capa do treinamento',
    title: 'Coloque a sua capa no treinamento',
    text: 'A arte da sua campanha na frente de todo mundo, no card e na página do treinamento.',
    points: ['A sua imagem no card do treinamento', 'A mesma capa na área do participante', 'Troque quando quiser'],
  },
  audience: {
    from: 'Prata', icon: Users, name: 'Para quem é o treinamento',
    title: 'Escolha quem recebe cada treinamento',
    text: 'Uma SIPAT para a fábrica, outra para o escritório: cada unidade e setor com o seu conteúdo.',
    points: ['Treinamento por unidade e por setor', 'Quantos treinamentos quiser ao mesmo tempo', 'Quem muda de setor recebe o treinamento certo'],
  },
  duplicate: {
    from: 'Prata', icon: Copy, name: 'Duplicar treinamento',
    title: 'Reaproveite um treinamento inteiro',
    text: 'Duplique dias, vídeos e capa, mude as datas e publique de novo em minutos.',
    points: ['A cópia vem com os dias e os vídeos', 'Ajuste o que quiser antes de publicar', 'Uma cópia para cada unidade'],
  },
  branding: {
    from: 'Ouro', icon: Palette, name: 'Identidade visual',
    title: 'O portal com a marca da sua empresa',
    text: 'Logo, cores e capa da sua empresa na tela de entrada e em toda a área do participante.',
    points: ['A sua logo e as suas cores no portal', 'A capa da campanha na tela de entrada', 'Certificado com as suas imagens'],
  },
  certificate: {
    from: 'Ouro', icon: Award, name: 'Certificado personalizado',
    title: 'Certificado com a cara da sua empresa',
    text: 'Capa, emblema e rodapé da sua empresa no certificado de cada colaborador.',
    points: ['Capa e emblema no alto do certificado', 'Logo, selo ou assinatura no rodapé', 'Sai pronto em PDF para cada pessoa'],
  },
  games: {
    from: 'Diamante', icon: Gamepad2, name: 'Jogos e quiz',
    title: 'Quiz e jogos no meio e no fim de cada dia',
    text: 'Quem joga aprende mais: perguntas, memória, caça aos riscos e quebra-cabeça entre os vídeos.',
    points: ['Mais de 200 jogos prontos para usar', 'Crie os seus, com as perguntas da sua empresa', 'Jogo no meio do vídeo, no momento que você escolher', 'Ranking entre pessoas, setores e unidades'],
  },
  ranking: {
    from: 'Diamante', icon: Trophy, name: 'Ranking dos jogos',
    title: 'Uma disputa que faz todo mundo participar',
    text: 'Pontos a cada jogo, pódio da empresa e a briga saudável entre setores e unidades.',
    points: ['Pódio das pessoas, dos setores e das unidades', 'Cada colaborador vê a sua posição', 'Prêmio anunciado na tela do ranking'],
  },
  videos: {
    from: 'Diamante', icon: Clapperboard, name: 'Vídeos da empresa',
    title: 'Os vídeos da sua empresa na SIPAT',
    text: 'A fala do diretor, o risco da sua fábrica, a norma da casa: envie e coloque no dia que quiser.',
    points: ['20 GB só da sua empresa', 'Só a sua empresa usa os seus vídeos', 'Envie direto no dia do treinamento'],
  },
  comments: {
    from: 'Diamante', icon: MessagesSquare, name: 'Comentários',
    title: 'Ouça o que o seu time tem a dizer',
    text: 'Os colaboradores comentam embaixo de cada vídeo, e você responde e acompanha tudo num lugar só.',
    points: ['Comentários e respostas em cada vídeo', 'Perguntas sem resposta em destaque', 'Moderação e denúncias na mão da sua administração'],
  },
  chat: {
    from: 'Diamante', icon: MessageCircle, name: 'Chat',
    title: 'Um chat só da sua empresa',
    text: 'Um grupo com toda a empresa e um para cada unidade, dentro do próprio portal.',
    points: ['Grupo geral e um por unidade', 'Moderação da sua empresa', 'Funciona no celular e no computador'],
  },
};

const held: Record<PlanLock, keyof Omit<CompanyCapabilities, 'plan'>> = {
  grid: 'customizeGrid', stage: 'customizeGrid', cover: 'customizeGrid', audience: 'customizeGrid', duplicate: 'customizeGrid',
  branding: 'customBranding', certificate: 'customCertificate', games: 'quizzes', ranking: 'quizzes',
  videos: 'internalVideos', comments: 'comments', chat: 'chat',
};

/** Whether the plan holds it back. A plan not known (still loading, or the call failed) locks nothing: the server decides. */
export const isLocked = (capabilities: CompanyCapabilities | null, lock: PlanLock): boolean => capabilities?.[held[lock]] === false;

/** "no plano Diamante" for the top plan, "a partir do plano Prata" for the ones with others above. */
export const availableIn = (plan: CompanyPlan): string => (plan === topPlan ? `no plano ${plan}` : `a partir do plano ${plan}`);

/** The first plan that has it. */
export const planOf = (lock: PlanLock): CompanyPlan => offers[lock].from;

/** Where what a screen holds back is available: "a partir do plano Prata". */
export const whereItIs = (lock: PlanLock): string => availableIn(planOf(lock));

/** Whether a plan has it (the plans are cumulative). */
export const planHas = (plan: CompanyPlan, lock: PlanLock): boolean => planRank(plan) >= planRank(planOf(lock));

/** What the server calls each thing it refuses, as the screens know it. */
export const lockOf = (feature: string | undefined, plan: CompanyPlan): PlanLock =>
  (feature && feature in offers ? feature as PlanLock : plan === 'Prata' ? 'grid' : plan === 'Ouro' ? 'branding' : 'games');

/** The sales conversation of the site (sipatonline.com.br/plans.html), already saying which plan and which company. */
export const upgradeLink = (plan: CompanyPlan, companyName?: string): string =>
  talkLink(`Oi, gostaria de fazer upgrade para o plano ${plan}.`, companyName);

/** The same conversation, about anything else. */
export const talkLink = (text: string, companyName?: string): string =>
  salesConversation(`${text}${companyName ? ` Empresa: ${companyName}.` : ''}`);

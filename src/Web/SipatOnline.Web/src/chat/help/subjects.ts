import {
  Award, BadgeCheck, ChartColumn, Clapperboard, Gamepad2, GraduationCap, IdCard, MessageCircleQuestionMark, MonitorPlay, Palette, Users, type LucideIcon,
} from 'lucide-react';

/** What a request is about. `ask` is what helps who answers, said where the person writes. The ids are the server's (HelpSubjects). */
export interface HelpSubject { id: string; name: string; hint: string; ask: string; icon: LucideIcon }

const other: HelpSubject = { id: 'outro', name: 'Outro assunto', hint: 'Qualquer outra coisa', ask: 'Conte o que aconteceu.', icon: MessageCircleQuestionMark };

/** What a person asks the administration of their company about. */
export const personSubjects: HelpSubject[] = [
  { id: 'video', name: 'Vídeo', hint: 'Não abre, trava ou não conta', ask: 'Qual vídeo? O que acontece quando você abre?', icon: MonitorPlay },
  { id: 'jogo', name: 'Jogos', hint: 'Jogo, pontos ou ranking', ask: 'Qual jogo? O que aconteceu?', icon: Gamepad2 },
  { id: 'treinamento', name: 'Treinamento', hint: 'Não aparece ou não conclui', ask: 'Qual treinamento? O que está faltando?', icon: GraduationCap },
  { id: 'certificado', name: 'Certificado', hint: 'Não saiu ou saiu errado', ask: 'De qual treinamento? O que está errado?', icon: Award },
  { id: 'cadastro', name: 'Meu cadastro', hint: 'Nome, login, senha ou foto', ask: 'O que precisa ser corrigido? Não escreva a sua senha.', icon: IdCard },
  other,
];

/** What the administration of a company asks the operation about. */
export const companySubjects: HelpSubject[] = [
  { id: 'pessoas', name: 'Participantes e acessos', hint: 'Cadastro, planilha, senhas e limite', ask: 'O que você tentou fazer? Com quais pessoas?', icon: Users },
  { id: 'conteudo', name: 'Conteúdos e vídeos', hint: 'Treinamentos, dias e vídeos', ask: 'Qual treinamento? O que aconteceu?', icon: Clapperboard },
  { id: 'jogo', name: 'Jogos e ranking', hint: 'Jogos, pontos e premiação', ask: 'Qual jogo? O que aconteceu?', icon: Gamepad2 },
  { id: 'certificado', name: 'Certificados', hint: 'Modelo, emissão e dados', ask: 'De qual treinamento? De quem?', icon: Award },
  { id: 'relatorio', name: 'Acompanhamento', hint: 'Andamento e relatórios', ask: 'O que você precisa ver ou exportar?', icon: ChartColumn },
  { id: 'aparencia', name: 'Identidade visual', hint: 'Logo, cores e capa', ask: 'O que você quer mudar?', icon: Palette },
  { id: 'plano', name: 'Plano e contrato', hint: 'Plano, limite e cobrança', ask: 'O que você precisa?', icon: BadgeCheck },
  other,
];

/** Every subject there is, each one once: a frequent question may be about any of them. */
export const allSubjects: HelpSubject[] = [...new Map([...companySubjects, ...personSubjects].map(subject => [subject.id, subject])).values()].filter(subject => subject !== other).concat(other);

export const subjectOf = (id: string, subjects: HelpSubject[] = allSubjects): HelpSubject => subjects.find(subject => subject.id === id) ?? other;

/** The subject of the operation's that goes with a person's, when the administration asks for support about what they asked. */
export const supportSubject = (id: string): string => ({ video: 'conteudo', treinamento: 'conteudo', jogo: 'jogo', certificado: 'certificado', cadastro: 'pessoas' })[id] ?? other.id;

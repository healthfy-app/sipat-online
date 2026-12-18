import type { CompanyLevel, ParticipantProfile } from '@/api';
import type { ParticipantProgressFilter, ParticipantProgressStatus } from '@/participantProgress';

// the choices and words of the collaborators list

/** Who was taken out (inactive) is not in the list unless it is asked for. */
export type ListFilter = ParticipantProgressFilter | 'active';
export const filters: { value: ListFilter; label: string }[] = [
  { value: 'active', label: 'Com acesso' },
  { value: 'all', label: 'Todos, com inativos' },
  { value: 'in-progress', label: 'Em andamento' },
  { value: 'completed', label: 'Concluíram' },
  { value: 'not-started', label: 'Não iniciaram' },
  { value: 'no-tracks', label: 'Não recebem' },
  { value: 'inactive', label: 'Inativos' },
];

/** Everyone is a collaborator; the filter finds who, besides it, takes care of something. */
export const levelFilters: { value: CompanyLevel | 'all'; label: string }[] = [
  { value: 'all', label: 'Todos os papéis' },
  { value: 'Administrator', label: 'Administradores' },
  { value: 'Coordinator', label: 'Coordenadores' },
  { value: 'Collaborator', label: 'Só colaboradores' },
];

export const statusText: Record<ParticipantProgressStatus, string> = {
  completed: 'Concluiu', 'in-progress': 'Em andamento', 'not-started': 'Não iniciou', 'no-tracks': 'Não recebe', inactive: 'Inativo',
};

export const missingFields = [
  { rule: 'requireRegistration', label: 'matrícula', missing: (profile?: ParticipantProfile) => !profile?.registrationNumber },
  { rule: 'requireEmail', label: 'e-mail', missing: (profile?: ParticipantProfile) => !profile?.email },
  { rule: 'requirePhone', label: 'telefone', missing: (profile?: ParticipantProfile) => !profile?.phone },
  { rule: 'requireUnit', label: 'unidade', missing: (profile?: ParticipantProfile) => !profile?.unitId, filter: 'unit' },
  { rule: 'requireSector', label: 'setor', missing: (profile?: ParticipantProfile) => !profile?.sectorId, filter: 'sector' },
] as const;

export const initials = (name: string) => name.trim().split(/\s+/).slice(0, 2).map(word => word[0]?.toUpperCase() ?? '').join('') || '?';

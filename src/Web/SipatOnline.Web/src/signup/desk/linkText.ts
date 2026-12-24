import type { SignupLink, SignupLinkChange } from '@/api';

export const changeOf = (link: SignupLink): SignupLinkChange => ({
  name: link.name, unitId: link.unitId, sectorId: link.sectorId, rosterOnly: link.rosterOnly, instant: link.instant, direct: link.direct, maxPeople: link.maxPeople, expiresAt: link.expiresAt, isOpen: link.isOpen,
  registration: link.registration, email: link.email, phone: link.phone, picture: link.picture,
});

export const gateText = ({ rosterOnly, instant, direct }: Pick<SignupLink, 'rosterOnly' | 'instant' | 'direct'>) => direct ? 'Quem tiver o link se cadastra e entra na hora, sem esperar' : (instant
  ? rosterOnly ? 'Só quem está na lista do RH se cadastra, e entra na hora' : 'Quem está na lista do RH entra na hora; os outros esperam você liberar'
  : rosterOnly ? 'Só quem está na lista do RH pode pedir, e espera você liberar' : 'Todos esperam você liberar');

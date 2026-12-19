import { Building2, Heart, LibraryBig, MessageCircle, Palette, Users, type LucideIcon } from 'lucide-react';

/** One page of the partner's portal: where it is (after the portal's start), its name, its picture and its group in the menu. */
export interface PartnerSection { path: string; label: string; icon: LucideIcon; group: string; /** Only its managers change it: the operation seeing as the partner does not see it. */ manages?: boolean }

/**
 * The partner's pages, in the order of its side menu: its companies, what happens in them (the same pages the operation
 * has for every company, kept to the partner's) and its look.
 */
export const partnerSections: PartnerSection[] = [
  { path: '', label: 'Empresas', icon: Building2, group: 'Painel' },
  { path: '/conteudos', label: 'Conteúdos', icon: LibraryBig, group: 'Acompanhamento' },
  { path: '/colaboradores', label: 'Colaboradores', icon: Users, group: 'Acompanhamento' },
  { path: '/curtidas', label: 'Curtidas e comentários', icon: Heart, group: 'Acompanhamento' },
  { path: '/chat', label: 'Chat', icon: MessageCircle, group: 'Acompanhamento' },
  { path: '/identidade', label: 'Identidade visual', icon: Palette, group: 'Marca', manages: true },
];

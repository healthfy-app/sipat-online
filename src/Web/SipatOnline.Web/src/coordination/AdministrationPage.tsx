import { Page } from '@/components/ui/page';
import { isInsideCompany } from '@/api';
import AdministrationPanel from './AdministrationPanel';

/** The administration of the company, in its own portal (and for the operation inside it, which chooses who administrates). */
export default function AdministrationPage({ company }: { company: { id: string; name: string } | null }) {
  return <Page><AdministrationPanel company={isInsideCompany() && company ? company : undefined} unitsHref="/admin/cadastro" /></Page>;
}

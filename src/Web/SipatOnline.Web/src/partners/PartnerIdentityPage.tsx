import type { TenantBranding } from '@/api';
import { Page, PageHeader } from '@/components/ui/page';
import TenantAppearancePage from '@/appearance/TenantAppearancePage';
import { savePartnerIdentity } from './api';

/** The partner's own look: the colours, the logo and the cover of its address, as a company sets its own. */
export default function PartnerIdentityPage({ tenant, onSaved }: { tenant: TenantBranding; onSaved: (tenant: TenantBranding) => void }) {
  return (
    <Page>
      <PageHeader description="As cores, a logo e a capa do seu endereço. As empresas que você cuida mantêm a identidade delas." eyebrow="Parceiro" title="Identidade visual" />
      <TenantAppearancePage embedded onSaved={saved => onSaved({ ...saved, partnerPortal: true })} store={savePartnerIdentity} tenant={tenant} />
    </Page>
  );
}

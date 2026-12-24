import type { IdentitySession, TenantBranding } from './api';
import { PageContent } from '@/components/ui/page';
import { SettingsList, SettingsSection } from '@/components/ui/settings';
import OperatorsSection from './operators/OperatorsSection';

export default function PlatformSettingsPage({
  tenant,
  session,
}: {
  tenant: TenantBranding;
  session: IdentitySession;
}) {
  return (
    <PageContent>
      <div className="m-0 flex items-center justify-between gap-[20px] border-b border-(--admin-border) pb-[20px] max-[681px]:flex-col">
        <div>
          <p className="mx-0 mt-0 mb-[8px] inline-flex min-h-[24px] items-center rounded-full bg-success-soft px-[9px] py-[2px] text-[12px] font-semibold tracking-[0.07em] text-success">OPERAÇÃO DA PLATAFORMA</p>
          <h1 className="m-0 text-[26px] font-bold leading-[1.25] tracking-normal text-ink [font-family:Inter,'Plus_Jakarta_Sans',Arial,sans-serif] max-[601px]:text-[23px]">Configurações</h1>
          <p className="mx-0 mt-[8px] mb-0 text-[14px] leading-[1.45] text-(--admin-muted)">Informações gerais da operação e da conta administrativa.</p>
        </div>
      </div>

      <SettingsSection eyebrow="CONTA ADMINISTRATIVA" title="A sua conta" titleId="platform-settings-account">
        <SettingsList items={[['Nome', session.displayName], ['Login', session.loginIdentifier], ['Perfil', 'Superusuário']]} />
      </SettingsSection>

      <OperatorsSection ownLogin={session.loginIdentifier} />

      <SettingsSection eyebrow="APLICAÇÃO" title="Configurações do ambiente" titleId="platform-settings-app">
        <SettingsList items={[
          ['Produto', tenant.tenantName],
          ['Host de operação', window.location.host],
          ['Armazenamento de vídeo', 'Definido na configuração do servidor'],
          ['Contas administrativas', 'Autenticação com senha e proteção contra tentativas repetidas'],
        ]} />
        <p className="mx-0 mt-[1.125rem] mb-0 rounded-[8px] border border-(--admin-border) bg-(--admin-table-head) px-[20px] py-[16px] text-[14px] leading-[1.55] text-(--admin-muted)">
          Os valores de implantação são gerenciados por configuração segura do servidor. Não há painel
          para alterar secrets, domínio ou armazenamento em produção.
        </p>
      </SettingsSection>
    </PageContent>
  );
}

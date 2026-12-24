import type { ReactNode } from 'react';

/** One card of the settings screen: what it is about, its title, and beside them what can be done. */
export function SettingsSection({ eyebrow, title, titleId, action, children }: {
  eyebrow: string; title: string; titleId: string; action?: ReactNode; children: ReactNode;
}) {
  return (
    <section aria-labelledby={titleId} className="mb-[1.125rem] min-w-0 rounded-[12px] border border-(--admin-border) bg-white p-[24px] shadow-card">
      <div className="mb-[12px] flex items-center justify-between gap-[12px]">
        <div>
          <p className="m-0 text-[0.68rem] font-bold tracking-[0.14em] text-(--green)">{eyebrow}</p>
          <h2 className="m-0 text-[18px] font-semibold leading-[1.4] tracking-[-0.03em] text-ink" id={titleId}>{title}</h2>
        </div>
        {action}
      </div>
      {children}
    </section>
  );
}

/** A line of explanation under the title of a card. */
export const settingsNote = 'text-[14px] leading-[1.6] text-(--admin-muted)';

/** Names and values, two by row (one on the phone). */
export function SettingsList({ items }: { items: [name: string, value: ReactNode][] }) {
  return (
    <dl className="m-0 grid grid-cols-2 gap-x-6 max-[681px]:grid-cols-[1fr]">
      {items.map(([name, value]) => (
        <div className="border-b border-border py-[0.9375rem]" key={name}>
          <dt className="mb-[0.3125rem] text-[14px] text-(--admin-muted)">{name}</dt>
          <dd className="m-0 text-[15px] font-semibold text-ink wrap-anywhere">{value}</dd>
        </div>
      ))}
    </dl>
  );
}

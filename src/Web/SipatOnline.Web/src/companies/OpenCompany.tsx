import type { ReactNode } from 'react';
import { Link } from 'react-router-dom';
import { Button, buttonVariants } from '@/components/ui/button';
import { useCompanyDoor } from './companyDoor';

/** The button that opens a company at one of its pages, the way the page's reader goes into companies (see CompanyDoor). */
export default function OpenCompany({ companyId, page, label, children = 'Abrir' }: { companyId: string; page: string; label: string; children?: ReactNode }) {
  const way = useCompanyDoor()(companyId, page);
  if (!way) return null;
  return 'to' in way
    ? <Link aria-label={label} className={buttonVariants({ size: 'sm', variant: 'outline' })} to={way.to}>{children}</Link>
    : <Button aria-label={label} onClick={way.go} size="sm" variant="outline">{children}</Button>;
}

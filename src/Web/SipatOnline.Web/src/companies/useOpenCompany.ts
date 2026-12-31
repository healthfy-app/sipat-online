import { useNavigate } from 'react-router-dom';
import { useCompanyDoor } from './companyDoor';

/** What a number or a name of a company opens: the company, at one of its pages. Nothing for who has no way in (see CompanyDoor). */
export function useOpenCompany(): (companyId: string, page: string) => (() => void) | null {
  const door = useCompanyDoor();
  const navigate = useNavigate();
  return (companyId, page) => {
    const way = door(companyId, page);
    if (!way) return null;
    return 'to' in way ? () => void navigate(way.to) : way.go;
  };
}

import { useEffect, useState } from 'react';
import { getPlanSubjects, listPlatformCompanies, setPlanSubjects, setSubjectCompany, type CompanyPlan, type PlanSubjects, type PlatformCompany } from '@/api';
import { getErrorMessage } from '@/lib/errorMessage';

/** The treinamentos of each plan as the server has them, and the two things changed here: what a plan leaves out and whose a treinamento is. */
export function usePlanSubjects() {
  const [data, setData] = useState<PlanSubjects | null>(null);
  const [error, setError] = useState('');
  const [busy, setBusy] = useState('');
  const [companies, setCompanies] = useState<PlatformCompany[]>([]);

  useEffect(() => {
    let current = true;
    getPlanSubjects().then(result => { if (current) setData(result); }).catch((failure: unknown) => { if (current) setError(getErrorMessage(failure)); });
    // the companies are only needed to give an treinamento to one of them; without them the panel still works
    listPlatformCompanies().then(result => { if (current) setCompanies(result ?? []); }).catch(() => undefined);
    return () => { current = false; };
  }, []);

  async function save(target: CompanyPlan, excluded: string[]) {
    if (!data) return;
    const before = data;
    setData({ ...data, excluded: { ...data.excluded, [target]: excluded } });
    setBusy(target); setError('');
    try {
      await setPlanSubjects(target, excluded);
    } catch (failure) {
      setData(before);
      setError(getErrorMessage(failure));
    } finally { setBusy(''); }
  }

  /** An treinamento with the internal videos of one company: only it sees the treinamento, and only while on Diamante. */
  async function giveTo(courseId: string, companyId: string | null) {
    if (!data) return;
    const before = data;
    setData({ ...data, courses: data.courses.map(course => (course.id === courseId ? { ...course, companyId } : course)) });
    setBusy(courseId); setError('');
    try {
      await setSubjectCompany(courseId, companyId);
    } catch (failure) {
      setData(before);
      setError(getErrorMessage(failure));
    } finally { setBusy(''); }
  }

  return { data, error, busy, companies, save, giveTo };
}

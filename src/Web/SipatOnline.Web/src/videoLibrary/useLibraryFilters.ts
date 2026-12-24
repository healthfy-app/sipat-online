import { useState } from 'react';
import { useSearchParams } from 'react-router-dom';
import { usePageSize } from '@/components/ui/pagination';

/** What narrows the list, kept in the address, and the page of it on screen. */
export function useLibraryFilters() {
  const [params, setParams] = useSearchParams();
  const query = params.get('q') ?? '';
  // '' every video, 'none' those without an assunto, or one assunto
  const subjectFilter = params.get('assunto') ?? '';
  const [page, setPage] = useState(0);
  const [size, setSize] = usePageSize();

  const setParam = (key: string, value: string) => { setPage(0); setParams(current => {
    const next = new URLSearchParams(current);
    if (value) next.set(key, value); else next.delete(key);
    return next;
  }, { replace: true }); };
  const clear = () => { setPage(0); setParams(new URLSearchParams(), { replace: true }); };
  const narrowed = query.trim() !== '' || subjectFilter !== '';

  return { query, subjectFilter, narrowed, setParam, clear, page, setPage, size, setSize };
}

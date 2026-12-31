/** What is asked, as the end of an address; what was not said is left out. */
export const queryString = (query: Record<string, string | number | boolean | null | undefined>) => {
  const text = Object.entries(query).filter(([, value]) => value !== null && value !== undefined && value !== '')
    .map(([key, value]) => `${key}=${encodeURIComponent(String(value))}`).join('&');
  return text ? `?${text}` : '';
};

/** A list the server gives a page at a time: one stretch of it, and how many there are in all. */
export interface Part<Row> { items: Row[]; totalCount: number }

/** What is asked of such a list, in the words of its address: the stretch, what is looked for and the order. */
export interface PartAsked { offset: number; limit: number; search?: string; sort?: string; descending?: boolean }

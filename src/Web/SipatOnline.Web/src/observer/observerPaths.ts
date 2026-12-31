/** Where the operation, inside a company, sees the trainings as the people of the company do. */
export const observerRoot = '/admin/observador';

export const isObserving = (pathname: string): boolean => pathname === observerRoot || pathname.startsWith(`${observerRoot}/`);

import type { FinanceCompanyRow } from '@/api';

/** What tells a company of the report from the others. One that is gone, or has no portal yet, has no more than a name: it goes by its newest sale. */
export const companyKey = ({ id, sales, otherYears }: FinanceCompanyRow) => id ?? [...sales, ...otherYears][0].id;

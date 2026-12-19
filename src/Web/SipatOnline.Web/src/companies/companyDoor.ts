import { createContext, useContext } from 'react';

/** The way into one company, at one of its pages: an address of this app, something to do, or none. */
export type CompanyWay = { to: string } | { go: () => void } | null;

/**
 * How a page of many companies (likes, comments, chat) opens one of them. The operation goes to its own page of the
 * company (the default); a partner's manager goes into the company; who only looks has no way in.
 */
export type CompanyDoor = (companyId: string, page: string) => CompanyWay;

const operation: CompanyDoor = (companyId, page) => ({ to: `/platform/companies/${companyId}/${page}` });

export const CompanyDoorContext = createContext<CompanyDoor>(operation);

export const useCompanyDoor = (): CompanyDoor => useContext(CompanyDoorContext);

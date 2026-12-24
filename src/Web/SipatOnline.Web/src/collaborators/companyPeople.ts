import { getCompanyRegistry, listAllParticipants, listLearningParticipation, listParticipantProfiles, type Place } from '@/api';
import { adminCompany } from '@/api/http';
import { written } from '@/api/written';
import { registryChangedEvent } from '@/api/registry';

/**
 * The heavy reads about the people of a company, shared by the screens that need them:
 * going from one to the other asks the server once. What is kept is of one company and
 * one place, lasts little (someone else may be changing it), and any write from this tab throws it all away.
 */
const freshFor = 30_000;
const kept = new Map<string, { at: number; value: Promise<unknown> }>();

/** For "Atualizar", and after a change made here: the next read asks the server. */
export const forgetCompanyPeople = () => kept.clear();
window.addEventListener(written, forgetCompanyPeople);
window.addEventListener(registryChangedEvent, forgetCompanyPeople);

function shared<T>(what: string, place: Place, read: () => Promise<T>, companyId?: string): Promise<T> {
  const key = `${companyId ?? adminCompany() ?? ''}|${what}|${place ?? ''}`;
  const found = kept.get(key);
  if (found && Date.now() - found.at < freshFor) return found.value as Promise<T>;
  const entry = { at: Date.now(), value: Promise.resolve(read()) };
  kept.set(key, entry);
  // a failure is not kept: whoever asks next asks the server
  entry.value.catch(() => { if (kept.get(key) === entry) kept.delete(key); });
  return entry.value;
}

export const companyParticipants = (place: Place) => shared('people', place, () => (place ? listAllParticipants(place) : listAllParticipants()));
export const companyParticipation = (place: Place) => shared('participation', place, () => (place ? listLearningParticipation(place) : listLearningParticipation()));
export const companyProfiles = (place: Place) => shared('profiles', place, () => (place ? listParticipantProfiles(place) : listParticipantProfiles()));
/** The units and sectors: the company the screen is in, or the one the operation is looking at (`companyId`). */
export const companyRegistry = (companyId?: string) => shared('registry', null, () => (companyId ? getCompanyRegistry(companyId) : getCompanyRegistry()), companyId);

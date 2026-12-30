import { adminCompany, request, requestJson } from './http';
import { type Place, placeParams, placeQuery } from './people';
import { companyFileAddress } from './session';

export interface ParticipationCertificate {
  id: string; participantName: string; companyName: string; eventTitle: string;
  startsAt: string; endsAt: string; durationMilliseconds: number; issuedAt: string;
  isDemonstration: boolean;
}

export interface CertificateEligibility {
  sipatEventId: string; eventTitle: string; totalCourses: number; completedCourses: number;
  isEligible: boolean; certificate: ParticipationCertificate | null; hasCompanyLogo: boolean;
  startsAt?: string; endsAt?: string;
}

export function getCompanyCertificateLogo(companyId: string): Promise<{ configured: boolean }> {
  return requestJson(`/api/platform/companies/${companyId}/learning/certificate-logo`);
}

export function saveCompanyCertificateLogo(companyId: string, file: File): Promise<{ configured: boolean }> {
  return requestJson(`/api/platform/companies/${companyId}/learning/certificate-logo`, {
    method: 'PUT', headers: { 'Content-Type': 'image/png' }, body: file,
  });
}

export function listCertificates(): Promise<CertificateEligibility[]> {
  return requestJson('/api/learning/certificates');
}

export function issueCertificate(sipatId: string): Promise<ParticipationCertificate> {
  return requestJson(`/api/learning/sipats/${sipatId}/certificate`, { method: 'POST', body: '{}' });
}

/** A certificate of the company beside its person, whom the overview already knows by `participantId`. */
export interface CompanyCertificate {
  id: string;
  participantId: string;
  /** The training it is for. */
  sipatEventId: string;
  eventTitle: string;
  issuedAt: string;
  isDemonstration: boolean;
}

/** Every certificate the company's people were given; with a unit, only its people's. */
export function listCompanyCertificates(place?: Place): Promise<CompanyCertificate[]> {
  return requestJson<CompanyCertificate[]>(`/api/admin/learning/certificates${placeQuery(place, true)}`);
}

export interface PersonCertificate { id: string; sipatEventId: string; eventTitle: string; issuedAt: string; isDemonstration: boolean }
export interface CertificatePerson {
  participantId: string; participantName: string; login: string; registrationNumber: string | null; isActive: boolean;
  unitName: string | null; sectorName: string | null; count: number; latest: PersonCertificate;
}
/** A page of the "Certificados" page; `trainings` comes with the first page only. */
export interface CertificatePeople {
  people: CertificatePerson[]; total: number; certificates: number; more: boolean; trainings: { id: string; title: string }[] | null;
}

/** The columns the page of certificates is put in order by, on the server. */
export type CertificatePeopleColumn = 'name' | 'unit' | 'count' | 'latest';

/** The people who have certificates, by name unless another order is asked, 100 at a time; searched, ordered and counted by the server. */
export function listCertificatePeople(place: Place | undefined, { training, search, skip, sort, descending }: { training?: string | null; search?: string; skip?: number; sort?: CertificatePeopleColumn; descending?: boolean },
  signal?: AbortSignal): Promise<CertificatePeople> {
  const query = new URLSearchParams(placeParams(place));
  if (training) query.set('training', training);
  if (search?.trim()) query.set('search', search.trim());
  if (skip) query.set('skip', String(skip));
  if (sort) { query.set('sort', sort); query.set('descending', String(descending ?? false)); }
  const text = query.toString();
  return requestJson<CertificatePeople>(`/api/admin/learning/certificates/people${text ? `?${text}` : ''}`, { signal });
}

/** One person's certificates, the newest first. */
export function listPersonCertificates(participantId: string, training?: string | null): Promise<PersonCertificate[]> {
  return requestJson<PersonCertificate[]>(`/api/admin/learning/certificates/people/${participantId}${training ? `?training=${training}` : ''}`);
}

/** Every certificate of the place, training and search the page shows, in one .zip. */
export async function downloadCertificatesZip(place: Place | undefined, { training, search }: { training?: string | null; search?: string }): Promise<Blob> {
  const query = new URLSearchParams(placeParams(place));
  if (training) query.set('training', training);
  if (search?.trim()) query.set('search', search.trim());
  const text = query.toString();
  return (await request(`/api/admin/learning/certificates/zip${text ? `?${text}` : ''}`)).blob();
}

/**
 * Where a certificate's PDF is downloaded, or with `view` shown in the browser's own viewer (opened in a new tab). The
 * operator looking at a company (inside it, or on its pages in the operation) goes through the company's own address.
 */
export function certificatePdfUrl(certificateId: string, view = false, companyId: string | null | undefined = adminCompany()): string {
  const path = companyId
    ? `/api/platform/companies/${companyId}/learning/certificates/${certificateId}/pdf`
    : `/api/learning/certificates/${certificateId}/pdf`;
  return view ? `${path}?inline=true` : path;
}

/** The pictures of the company's certificate, each an address or null; `logoReference` is the logo the operation set. */
export interface CertificateTemplate {
  coverReference: string | null;
  emblemReference: string | null;
  footerReference: string | null;
  logoReference: string | null;
}

export interface CertificateTemplateData {
  coverBase64?: string | null; removeCover?: boolean;
  emblemBase64?: string | null; removeEmblem?: boolean;
  footerBase64?: string | null; removeFooter?: boolean;
}

async function withCertificatePictures(template: CertificateTemplate): Promise<CertificateTemplate> {
  const address = (reference: string | null) => (reference ? companyFileAddress(reference) : Promise.resolve(null));
  const [coverReference, emblemReference, footerReference, logoReference] = await Promise.all([
    address(template.coverReference), address(template.emblemReference), address(template.footerReference), address(template.logoReference),
  ]);
  return { ...template, coverReference, emblemReference, footerReference, logoReference };
}

export async function getCertificateTemplate(): Promise<CertificateTemplate> {
  return withCertificatePictures(await requestJson<CertificateTemplate>('/api/tenant/certificate-template'));
}

export async function saveCertificateTemplate(data: CertificateTemplateData): Promise<CertificateTemplate> {
  return withCertificatePictures(
    await requestJson<CertificateTemplate>('/api/tenant/certificate-template', { method: 'PUT', body: JSON.stringify(data) }));
}

/** The company's logo for its certificates, as a picture; `version` changes with the file. */
export const companyCertificateLogoUrl = (companyId: string, version: number): string =>
  `/api/platform/companies/${companyId}/learning/certificate-logo/image?v=${version}`;

/** A sample certificate with the company's template. */
export const certificateSampleUrl = '/api/tenant/certificate-template/preview';

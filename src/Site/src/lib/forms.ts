/** Only the digits of a value. */
export const digitsOf = (value: string) => value.replace(/\D/g, '');

/**
 * The characters of a CNPJ, in capitals. From July 2026 the Receita Federal gives CNPJs with letters in the first twelve
 * places (the two check digits stay digits), so letters are kept.
 */
const cnpjCharacters = (value: string) => value.toUpperCase().replace(/[^0-9A-Z]/g, '').slice(0, 14);

/** 11.222.333/0001-81 as it is typed. */
export function maskCnpj(value: string): string {
  const c = cnpjCharacters(value);
  let masked = c.slice(0, 2);
  if (c.length > 2) masked += `.${c.slice(2, 5)}`;
  if (c.length > 5) masked += `.${c.slice(5, 8)}`;
  if (c.length > 8) masked += `/${c.slice(8, 12)}`;
  if (c.length > 12) masked += `-${c.slice(12, 14)}`;
  return masked;
}

/** The CNPJ without its punctuation, as BrasilAPI and the platform take it. */
export const cnpjKey = (value: string) => cnpjCharacters(value);

/** Whether the check digits add up. Each character counts as its code minus 48, which is the digit itself for 0-9. */
export function isCnpj(value: string): boolean {
  const c = cnpjCharacters(value);
  if (!/^[0-9A-Z]{12}[0-9]{2}$/.test(c) || /^(.)\1{13}$/.test(c)) return false;
  const checkDigit = (length: number) => {
    let weight = 2;
    let sum = 0;
    for (let i = length - 1; i >= 0; i--) {
      sum += (c.charCodeAt(i) - 48) * weight;
      weight = weight === 9 ? 2 : weight + 1;
    }
    const rest = sum % 11;
    return rest < 2 ? 0 : 11 - rest;
  };
  return checkDigit(12) === Number(c[12]) && checkDigit(13) === Number(c[13]);
}

/** 111.222.333-44 as it is typed. */
export function maskCpf(value: string): string {
  const d = digitsOf(value).slice(0, 11);
  let masked = d.slice(0, 3);
  if (d.length > 3) masked += `.${d.slice(3, 6)}`;
  if (d.length > 6) masked += `.${d.slice(6, 9)}`;
  if (d.length > 9) masked += `-${d.slice(9, 11)}`;
  return masked;
}

/** Whether the two check digits of a CPF add up. */
export function isCpf(value: string): boolean {
  const d = digitsOf(value);
  if (d.length !== 11 || /^(\d)\1{10}$/.test(d)) return false;
  const checkDigit = (length: number) => {
    let sum = 0;
    for (let i = 0; i < length; i++) sum += Number(d[i]) * (length + 1 - i);
    return (sum * 10) % 11 % 10;
  };
  return checkDigit(9) === Number(d[9]) && checkDigit(10) === Number(d[10]);
}

/** (31) 99999-0000 or (31) 3333-0000, as it is typed. */
export function maskPhone(value: string): string {
  const d = digitsOf(value).slice(0, 11);
  if (!d) return '';
  if (d.length <= 2) return `(${d}`;
  const area = d.slice(0, 2);
  const rest = d.slice(2);
  if (rest.length <= 4) return `(${area}) ${rest}`;
  const split = rest.length > 8 ? 5 : 4;
  return `(${area}) ${rest.slice(0, split)}-${rest.slice(split)}`;
}

/** A Brazilian phone with its area code: ten digits, or eleven for a mobile. */
export function isPhone(value: string): boolean {
  const d = digitsOf(value);
  return (d.length === 10 || d.length === 11) && Number(d.slice(0, 2)) >= 11;
}

export const isEmail = (value: string) => /^[^\s@]+@[^\s@]+\.[^\s@]{2,}$/.test(value.trim());

const smallWords = new Set(['de', 'da', 'do', 'das', 'dos', 'e', 'em']);
const legalEnding = /\s+(LTDA|S\.?\/?A\.?|ME|EPP|EIRELI)\.?$/i;
// the trade name of a head office is often the kind of place, not the brand: "DIRECAO GERAL", "MATRIZ"
const placeName = /^(matriz|sede|filial|dire[cç][aã]o geral|escrit[oó]rio( central| sede)?|administra[cç][aã]o( central)?)$/i;

/** "BOA SAFRA ALIMENTOS LTDA" → "Boa Safra Alimentos": the name people will see, from the records of the Receita. */
export function displayName(legalName: string, tradeName: string | null): string {
  const trade = tradeName?.trim() ?? '';
  const base = (trade && !placeName.test(trade) ? trade : '') || legalName.replace(legalEnding, '').replace(legalEnding, '');
  return base.toLowerCase().split(/\s+/).filter(Boolean)
    .map((word, i) => (i > 0 && smallWords.has(word) ? word : word.charAt(0).toUpperCase() + word.slice(1)))
    .join(' ');
}

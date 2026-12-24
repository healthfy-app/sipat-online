/** The first letters of the first two words ("Boa Safra" is BS); empty for no word, and each screen says what stands then. */
export const leadingInitials = (name: string): string => name.trim().split(/\s+/).slice(0, 2).map(word => word[0]?.toUpperCase() ?? '').join('');

/** What a message of the chat, or a comment under a video, can be reported for. */
export const reportKinds = [['racismo', 'Racismo ou discriminação'], ['assedio', 'Assédio'], ['ameaca', 'Ameaça'], ['ofensa', 'Ofensa'], ['outro', 'Outro']] as const;

export const kindName = (category: string): string => reportKinds.find(([id]) => id === category)?.[1] ?? 'Outro';

/** The serious ones leave everyone's sight at once, until the moderation decides (ChatReportCategory on the server). */
export const hidesAtOnce = (category: string): boolean => category === 'racismo' || category === 'assedio' || category === 'ameaca';

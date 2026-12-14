/** "2026-12-21" → "21/12/2026": a day as the server writes it, which is a day and not a moment. */
export const dayText = (day: string) => day.split('-').reverse().join('/');

/** "segunda-feira", for a day to be paid by. */
export const weekday = (day: string) => new Date(`${day}T12:00:00`).toLocaleDateString('pt-BR', { weekday: 'long' });

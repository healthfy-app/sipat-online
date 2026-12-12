/** The day and the hour in Brasília, as the operation reads them. */
export const when = new Intl.DateTimeFormat('pt-BR', { day: '2-digit', month: '2-digit', year: 'numeric', hour: '2-digit', minute: '2-digit', timeZone: 'America/Sao_Paulo' });

export const money = (value: number) => value.toLocaleString('pt-BR', { style: 'currency', currency: 'BRL' });

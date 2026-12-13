/** The first words of a message to a company, for the operator to change. */
export function firstWords({ name, isClient }: { name: string; isClient: boolean }) {
  if (isClient) return {
    subject: `SIPAT Online: um recado para a ${name}`,
    email: `Olá, equipe da ${name}.\n\nEscreva aqui o recado.`,
    whatsapp: 'Olá! Aqui é da SIPAT Online.\n',
  };
  return {
    subject: `A SIPAT da ${name}, toda online`,
    email: `Olá, equipe da ${name}.\n\nA SIPAT de vocês pode acontecer sem parar a produção e sem montar sala: cada pessoa participa pelo celular ou pelo computador, no próprio horário.\n\nPodemos mostrar a plataforma em uma conversa de 15 minutos, no dia que for melhor para vocês.`,
    whatsapp: `Olá! Aqui é da SIPAT Online.\n\nA SIPAT da ${name} pode ser toda online: os vídeos e os jogos já estão prontos, cada pessoa participa no próprio horário, pelo celular ou pelo computador, e quem conclui recebe o certificado.\n\nPosso mostrar como funciona em uma conversa rápida?`,
  };
}

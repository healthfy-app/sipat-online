import { readsChatOnly, type ChatState } from '@/api';
import type { Heading, Place } from './chatPlace';
import { askKind, coordinatorAskKind, supportKind } from './help/kinds';

/** What the channels of the help are called for this person, and the title of the place on screen. */
export function chatHeading(state: ChatState, place: Place, heading: Heading | null) {
  // who coordinates a unit answers its people and asks the administrators
  const coordinates = state.help.asks && state.help.answers;
  const asking = coordinates ? coordinatorAskKind : askKind;
  const asked = coordinates ? 'De quem você coordena' : 'Dos colaboradores';
  const support = state.operation ? { title: 'Suporte da empresa', subtitle: 'O que ela pediu à SIPAT Online' } : { title: supportKind.title, subtitle: supportKind.subtitle };
  const said: Heading = heading ?? {
    list: { title: 'Chat', subtitle: readsChatOnly() ? 'Só leitura' : state.operation ? 'Você fala como Equipe SIPAT Online' : state.myName },
    group: place.at === 'group' ? { title: place.group.name, subtitle: place.group.id === 'geral' ? 'Toda a empresa' : 'Grupo da unidade' } : null,
    moderation: { title: 'Moderação', subtitle: state.myName },
    ask: { title: asking.title, subtitle: asking.subtitle },
    desk: { title: 'Pedidos de ajuda', subtitle: asked },
    support,
    new: place.at === 'new' ? { title: 'Novo pedido', subtitle: place.channel === 'ask' ? asking.subtitle : 'À equipe da SIPAT Online' } : null,
    request: { title: 'Pedido', subtitle: '' },
  }[place.at] ?? { title: 'Chat', subtitle: '' };
  return { asking, asked, support, said };
}

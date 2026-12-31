import { useCallback } from 'react';
import { listSupportDesk, type HelpRow } from '@/api';
import { DrillPanel } from '@/drill/DrillPanel';
import type { Drill } from '@/drill/useDrill';
import { HelpConversation } from './HelpConversation';
import { HelpList } from './HelpList';
import { QueueRow } from './HelpPieces';
import { operationTalk } from './kinds';
import { subjectOf } from './subjects';
import { subjectKind } from './subjectStep';
import { useHelpList } from './useHelpList';

/** The step from a request of the list to its conversation. */
const requestKind = 'pedido';

function Requests({ subject, onOpen }: { subject: string; onOpen: (row: HelpRow) => void }) {
  const list = useHelpList(useCallback((offset: number) => listSupportDesk({ view: 'lately', subject, offset }), [subject]));
  return <div className="-mx-2 grid"><HelpList empty="Nenhum pedido deste assunto." list={list}>{row => <QueueRow onOpen={() => onOpen(row)} row={row} status />}</HelpList></div>;
}

/** What is behind the demand of the frequent questions. */
export default function LatelyAsked({ drill, days }: { drill: Drill; days: number }) {
  return <DrillPanel drill={drill} views={{
    [subjectKind]: subject => ({
      title: subjectOf(subject).name, description: `Pedidos nos últimos ${days} dias`,
      body: <Requests onOpen={row => drill.open({ kind: requestKind, about: String(row.id) })} subject={subject} />,
    }),
    [requestKind]: id => ({
      title: 'Pedido', description: 'A conversa toda',
      body: <div className="-m-5 flex h-[calc(100%+2.5rem)] min-h-0 flex-col"><HelpConversation id={Number(id)} talk={operationTalk} /></div>,
    }),
  }} />;
}

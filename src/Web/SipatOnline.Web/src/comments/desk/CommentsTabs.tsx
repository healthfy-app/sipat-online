import type { ReactNode } from 'react';
import { partnerActing, type CommentDesk, type CommentView, type ModeratedComment } from '@/api';
import { Button } from '@/components/ui/button';
import { EmptyState } from '@/components/ui/page';
import { TabCount, Tabs, TabsContent, TabsList, TabsTrigger } from '@/components/ui/tabs';
import { cn } from '@/lib/utils';
import type { CommentTab } from './commentTab';

const views: { id: CommentView; label: string; empty: string; hint: string }[] = [
  { id: 'all', label: 'Todos', empty: 'Nenhum comentário ainda', hint: 'O que os participantes escreverem embaixo dos vídeos aparece aqui.' },
  { id: 'questions', label: 'Perguntas sem resposta', empty: 'Nenhuma pergunta esperando', hint: 'Um comentário com “?” fica aqui até alguém da administração responder.' },
  { id: 'reported', label: 'Denunciados', empty: 'Nenhuma denúncia para analisar', hint: 'Quem denuncia não é identificado. Racismo, assédio e ameaça saem da tela na hora, até você decidir.' },
  { id: 'removed', label: 'Removidos', empty: 'Nada foi removido', hint: 'O texto fica guardado por 180 dias, só para a moderação, e depois é apagado.' },
];

/** The comments by what is waiting for them, and who is silenced. */
export function CommentsTabs({ desk, view, onView, items, row, loading, searching, onOlder, silenced }: {
  desk: CommentDesk;
  view: CommentTab;
  onView: (view: CommentTab) => void;
  items: ModeratedComment[];
  row: (item: ModeratedComment) => ReactNode;
  loading: boolean;
  searching: boolean;
  onOlder: () => void;
  silenced: ReactNode;
}) {
  // what was removed is read by who moderates: the partner does not, and the server sends them none of it
  const offered = views.filter(item => item.id !== 'removed' || !partnerActing());
  return (
    <Tabs onValueChange={value => onView(value as CommentTab)} value={view}>
      <TabsList aria-label="Quais comentários ver">
        {offered.map(item => <TabsTrigger key={item.id} value={item.id}>
          {item.label} <TabCount className={cn(desk.counts[item.id] > 0 && (item.id === 'questions' || item.id === 'reported') && 'bg-signal! font-bold text-on-signal!')}>{desk.counts[item.id].toLocaleString('pt-BR')}</TabCount>
        </TabsTrigger>)}
        {!partnerActing() && <TabsTrigger value="muted">Silenciados</TabsTrigger>}
      </TabsList>
      {offered.map(item => <TabsContent className="data-[state=inactive]:hidden" key={item.id} value={item.id}>
        {view === item.id && <>
          <p className="m-0 text-sm text-muted-foreground">{item.hint}</p>
          {items.length === 0
            ? !loading && <EmptyState title={searching ? 'Nada encontrado com essa busca' : item.empty} />
            : <ul className={cn('m-0 grid list-none gap-3 p-0 transition-opacity', loading && 'opacity-60')}>{items.map(row)}</ul>}
          {desk.more && items.length > 0 && <Button className="justify-self-center" disabled={loading} onClick={onOlder} variant="outline">Ver mais</Button>}
        </>}
      </TabsContent>)}
      <TabsContent className="data-[state=inactive]:hidden" value="muted">
        {silenced}
      </TabsContent>
    </Tabs>
  );
}

import type { ClipboardEvent, Ref } from 'react';
import { Plus, Trash2 } from 'lucide-react';
import { Button } from '@/components/ui/button';
import { Input } from '@/components/ui/input';
import { limits } from '@/lib/limits';
import { cn } from '@/lib/utils';
import { readGap, rewrite, tapWord, wordsChosen, wordsIn, writeGap } from './gapDraft';
import { useRowFocus } from './useRowFocus';

/** The sentences of "Complete a frase": each is written whole, and the word that will be missing is chosen with a tap. */
export default function SentencesEditor({ sentences, onChange }: { sentences: string[]; onChange: (sentences: string[]) => void }) {
  const { rowAt, focusRow } = useRowFocus();

  function paste(event: ClipboardEvent, index: number) {
    const lines = event.clipboardData.getData('text').split(/\r?\n/).map(line => line.trim()).filter(Boolean);
    if (lines.length < 2) return;
    event.preventDefault();
    onChange([...sentences.slice(0, index), ...lines, ...sentences.slice(index + 1).filter(sentence => sentence.trim())].slice(0, limits.mostPieces));
  }

  return <div className="grid gap-3">
    <p className="m-0 text-xs leading-relaxed text-muted-foreground">
      {`De ${limits.fewestPieces} a ${limits.mostPieces} frases do treinamento.`} Escreva a frase inteira e toque na palavra que vai faltar, ou em mais de uma, se forem seguidas. As palavras das outras frases aparecem como opções erradas.
    </p>
    <ol className="m-0 grid list-none gap-2.5 p-0">
      {sentences.map((sentence, index) => <Sentence key={index} number={index + 1} onChange={next => onChange(sentences.map((other, current) => (current === index ? next : other)))}
        onPaste={event => paste(event, index)} onRemove={sentences.length > limits.fewestPieces ? () => onChange(sentences.filter((_, current) => current !== index)) : undefined}
        ref={rowAt(index)} sentence={sentence} />)}
    </ol>
    {sentences.length < limits.mostPieces && <Button className="justify-self-start" onClick={() => { onChange([...sentences, '']); focusRow(sentences.length); }} variant="outline">
      <Plus /> Adicionar frase
    </Button>}
  </div>;
}

function Sentence({ number, sentence, onChange, onPaste, onRemove, ref }: {
  number: number; sentence: string; onChange: (sentence: string) => void; onPaste: (event: ClipboardEvent) => void;
  /** Absent while there are no more sentences than a game needs. */
  onRemove?: () => void; ref: Ref<HTMLInputElement>;
}) {
  const draft = readGap(sentence);
  const words = wordsIn(draft.text);
  const chosen = wordsChosen(draft);
  return <li className="grid gap-2.5 rounded-lg border border-border bg-card p-3">
    <div className="flex items-center gap-2">
      <Input aria-label={`Frase ${number}`} maxLength={limits.gameText - 2} onChange={event => onChange(writeGap(rewrite(draft, event.target.value)))} onPaste={onPaste}
        placeholder={number === 1 ? 'Ex.: Acima de 2 metros é obrigatório usar o cinto' : 'Escreva uma frase'} ref={ref} required={number <= limits.fewestPieces} value={draft.text} />
      <Button aria-label={`Remover a frase ${number}`} disabled={!onRemove} onClick={onRemove} size="icon-sm" variant="ghost"><Trash2 /></Button>
    </div>
    {words.length > 1 && <>
      <div aria-label={`Palavra que falta na frase ${number}`} className="flex flex-wrap gap-1.5" role="group">
        {words.map(([from, to], place) => {
          const isMissing = !!chosen && place >= chosen[0] && place <= chosen[1];
          return <button aria-pressed={isMissing} className={cn('m-0 min-h-8 cursor-pointer rounded-md border px-2.5 text-sm transition-colors focus-visible:outline-2 focus-visible:outline-offset-1 focus-visible:outline-ring',
            isMissing ? 'border-primary bg-primary font-semibold text-primary-foreground' : 'border-border bg-muted/50 text-foreground hover:border-primary hover:bg-accent')}
            data-no-translate key={from} onClick={() => onChange(writeGap(tapWord(draft, place)))} type="button">{draft.text.slice(from, to)}</button>;
        })}
      </div>
      {!chosen && <p className="m-0 text-xs font-semibold text-warning">Toque na palavra que vai faltar.</p>}
    </>}
  </li>;
}

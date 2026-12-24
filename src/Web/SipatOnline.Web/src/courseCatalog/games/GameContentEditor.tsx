import type { Dispatch, SetStateAction } from 'react';
import type { GameContent, GamificationGameType } from '@/api';
import { Field } from '@/components/ui/field';
import { NativeSelect, Textarea } from '@/components/ui/input';
import GameImageField from './GameImageField';
import GameRiskAreas from './GameRiskAreas';
import SafeCardsEditor from './SafeCardsEditor';

export const emptyGameContent: GameContent = {
  imageUrl: '', items: [], pairs: [], risks: [], columns: 2,
  cards: [{ text: '', safe: false, explanation: '' }, { text: '', safe: true, explanation: '' }, { text: '', safe: false, explanation: '' }],
};

/** Conteúdo dos jogos que não são de perguntas (quebra-cabeça, memória, ordenação, caça aos riscos). */
export default function GameContentEditor({ type, content, onChange }: {
  type: GamificationGameType;
  content: GameContent;
  onChange: Dispatch<SetStateAction<GameContent>>;
}) {
  // on the content as it is by then: what is typed while a picture goes up stays
  const patch = (change: Partial<GameContent>) => onChange(current => ({ ...current, ...change }));

  return (
    <fieldset className="m-0 grid gap-4 rounded-lg border border-border p-4">
      <legend className="px-1 text-[0.8125rem] font-semibold">Conteúdo da atividade</legend>

      {(type === 'Puzzle' || type === 'RiskSpotting') && <GameImageField imageUrl={content.imageUrl} onImage={(imageUrl) => patch({ imageUrl })} preview={type === 'Puzzle'} />}

      {type === 'Puzzle' && (
        <Field htmlFor="game-puzzle-columns" label="Quantidade de peças">
          <NativeSelect id="game-puzzle-columns" value={content.columns} onChange={(event) => patch({ columns: Number(event.target.value) })}>
            <option value={2}>4 peças (2 × 2)</option>
            <option value={3}>9 peças (3 × 3)</option>
          </NativeSelect>
        </Field>
      )}

      {type === 'Memory' && (
        <Field hint="De 2 a 12 pares, um por linha: Capacete|Protege a cabeça" htmlFor="game-pairs" label="Pares de cartas">
          <Textarea id="game-pairs" required rows={6}
            value={(content.pairs ?? []).map((pair) => `${pair.first}|${pair.second}`).join('\n')}
            onChange={(event) => patch({
              pairs: event.target.value.split('\n').map((line) => {
                const [first, ...rest] = line.split('|');
                return { first, second: rest.join('|') };
              }),
            })} />
        </Field>
      )}

      {type === 'Ordering' && (
        <Field hint="De 2 a 12 etapas diferentes, uma por linha. O jogo vai embaralhá-las." htmlFor="game-ordered-items" label="Etapas na ordem correta">
          <Textarea id="game-ordered-items" required rows={6} value={(content.items ?? []).join('\n')}
            onChange={(event) => patch({ items: event.target.value.split('\n') })} />
        </Field>
      )}

      {type === 'SafeOrRisky' && (
        <SafeCardsEditor cards={content.cards?.length ? content.cards : emptyGameContent.cards!} onChange={(cards) => patch({ cards })} />
      )}

      {type === 'RiskSpotting' && <GameRiskAreas content={content} onPatch={patch} />}
    </fieldset>
  );
}

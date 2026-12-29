import type { Dispatch, SetStateAction } from 'react';
import type { GameContent, GamificationGameType } from '@/api';
import { Field } from '@/components/ui/field';
import { NativeSelect, Textarea } from '@/components/ui/input';
import GameImageField from './GameImageField';
import GameRiskAreas from './GameRiskAreas';
import GroupsEditor from './GroupsEditor';
import PairsEditor from './PairsEditor';
import SafeCardsEditor from './SafeCardsEditor';
import SentencesEditor from './SentencesEditor';

/** What the games that ask no questions are made of: a way of writing it for each kind. */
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

      {(type === 'Memory' || type === 'WordSearch' || type === 'SecretWord') && <PairsEditor kind={type} onChange={(pairs) => patch({ pairs })} pairs={content.pairs ?? []} />}

      {type === 'FillGap' && <SentencesEditor onChange={(items) => patch({ items })} sentences={content.items ?? []} />}

      {type === 'Sorting' && <GroupsEditor groups={content.groups ?? []} onChange={(groups) => patch({ groups })} />}

      {type === 'Ordering' && (
        <Field hint="De 2 a 12 etapas diferentes, uma por linha. O jogo vai embaralhá-las." htmlFor="game-ordered-items" label="Etapas na ordem correta">
          <Textarea id="game-ordered-items" required rows={6} value={(content.items ?? []).join('\n')}
            onChange={(event) => patch({ items: event.target.value.split('\n') })} />
        </Field>
      )}

      {(type === 'SafeOrRisky' || type === 'RiskCut') && <SafeCardsEditor cards={content.cards ?? []} onChange={(cards) => patch({ cards })} />}

      {type === 'RiskSpotting' && <GameRiskAreas content={content} onPatch={patch} />}
    </fieldset>
  );
}

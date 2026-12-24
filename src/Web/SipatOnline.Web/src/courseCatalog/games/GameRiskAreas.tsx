import type { GameContent } from '@/api';
import { Button } from '@/components/ui/button';
import { Field } from '@/components/ui/field';
import { Input } from '@/components/ui/input';
import { limits } from '@/lib/limits';

const riskFields = { x: 'Esquerda', y: 'Topo', width: 'Largura', height: 'Altura' } as const;

/** Where the risks are on the picture: each area with its description. */
export default function GameRiskAreas({ content, onPatch }: { content: GameContent; onPatch: (change: Partial<GameContent>) => void }) {
  const updateRisk = (index: number, change: Partial<NonNullable<GameContent['risks']>[number]>) =>
    onPatch({ risks: content.risks?.map((item, current) => (current === index ? { ...item, ...change } : item)) });

  return (
    <>
      <p className="m-0 text-xs text-muted-foreground">Adicione de 1 a 12 riscos. A posição e o tamanho são percentuais da imagem, de 0 a 100.</p>
      {content.imageUrl && (
        <img alt="Referência para posicionar as áreas de risco" className="max-h-64 max-w-full rounded-md object-contain" src={content.imageUrl} />
      )}
      {(content.risks ?? []).map((risk, index) => (
        <fieldset className="m-0 grid gap-3 rounded-md border border-border p-3" key={index}>
          <legend className="px-1 text-[0.8125rem] font-semibold">Risco {index + 1}</legend>
          <Field htmlFor={`risk-label-${index}`} label={`Descrição do risco ${index + 1}`}>
            <Input id={`risk-label-${index}`} maxLength={limits.gameText} required value={risk.label}
              onChange={(event) => updateRisk(index, { label: event.target.value })} />
          </Field>
          <div className="grid grid-cols-2 gap-3 sm:grid-cols-4">
            {(Object.keys(riskFields) as (keyof typeof riskFields)[]).map((key) => (
              <Field htmlFor={`risk-${key}-${index}`} key={key} label={`${riskFields[key]} (%) · risco ${index + 1}`}>
                <Input id={`risk-${key}-${index}`} max={100} min={key === 'width' || key === 'height' ? 1 : 0} required type="number"
                  value={risk[key]} onChange={(event) => updateRisk(index, { [key]: Number(event.target.value) })} />
              </Field>
            ))}
          </div>
          <Button className="justify-self-start" size="sm" variant="ghost"
            onClick={() => onPatch({ risks: content.risks?.filter((_, current) => current !== index) })}>
            Remover risco {index + 1}
          </Button>
        </fieldset>
      ))}
      {(content.risks?.length ?? 0) < limits.gameRisks && (
        <Button className="justify-self-start" variant="outline"
          onClick={() => onPatch({ risks: [...content.risks ?? [], { label: '', x: 10, y: 10, width: 20, height: 20 }] })}>
          Adicionar risco
        </Button>
      )}
    </>
  );
}

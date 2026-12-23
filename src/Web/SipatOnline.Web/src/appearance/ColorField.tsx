import { Field } from '@/components/ui/field';
import { Input } from '@/components/ui/input';
import { isBrandColor } from '../branding';

export default function ColorField({ label, value, fallback, onChange, disabled, id }: {
  label: string; value: string; fallback: string; onChange: (value: string) => void; disabled: boolean; id: string;
}) {
  return (
    <Field htmlFor={`appearance-${id}`} label={label}>
      <div className="flex items-center gap-2">
        <input
          aria-label={`Selecionar ${label.toLowerCase()}`}
          className="m-0 size-9 min-h-9 shrink-0 cursor-pointer rounded-md border border-border bg-card p-0.5"
          disabled={disabled}
          onChange={(event) => onChange(event.target.value)}
          type="color"
          value={isBrandColor(value) ? value : fallback}
        />
        <Input
          aria-invalid={!isBrandColor(value)}
          aria-label={`${label} (HEX)`}
          className="font-mono"
          disabled={disabled}
          id={`appearance-${id}`}
          maxLength={7}
          onChange={(event) => onChange(event.target.value)}
          pattern="#[0-9a-fA-F]{6}"
          spellCheck={false}
          value={value}
        />
      </div>
    </Field>
  );
}

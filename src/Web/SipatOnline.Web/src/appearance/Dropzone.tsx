import { ImagePlus } from 'lucide-react';
import { cn } from '@/lib/utils';

export function Dropzone({ id, ariaLabel, accept, title, hint, fileName, disabled, resetKey, onFile }: {
  id: string; ariaLabel: string; accept: string; title: string; hint: string;
  fileName: string; disabled: boolean; resetKey: number; onFile: (file?: File) => void;
}) {
  return (
    <div className="grid gap-2">
      <label data-write
        className={cn(
          'relative m-0 grid cursor-pointer justify-items-start gap-0.5 rounded-lg border border-dashed border-input px-4 py-3.5 text-sm transition-colors',
          'hover:bg-accent has-[:focus-visible]:outline-2 has-[:focus-visible]:outline-offset-2 has-[:focus-visible]:outline-ring',
          disabled && 'pointer-events-none opacity-60',
        )}
        htmlFor={id}
        onDragOver={(event) => event.preventDefault()}
        onDrop={(event) => { event.preventDefault(); onFile(event.dataTransfer.files[0]); }}
      >
        <span aria-hidden="true" className="mb-1 text-primary"><ImagePlus className="size-5" /></span>
        <strong className="font-semibold">{title}</strong>
        <span className="text-[0.8125rem] text-muted-foreground">{hint}</span>
        <input data-write
          accept={accept}
          aria-label={ariaLabel}
          className="absolute inset-0 size-full cursor-pointer opacity-0"
          disabled={disabled}
          id={id}
          key={resetKey}
          onChange={(event) => onFile(event.target.files?.[0])}
          type="file"
        />
      </label>
      {fileName && <p className="m-0 text-sm text-primary" role="status"><span data-no-translate>{fileName}</span> · pronto para salvar</p>}
    </div>
  );
}

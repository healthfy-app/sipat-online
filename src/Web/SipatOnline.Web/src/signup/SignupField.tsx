import { useId, type ReactNode } from 'react';
import { failure, hint, label } from './look';

export default function Field({ title, hint: help, error, children }: { title: string; hint?: string; error?: string; children: (props: { id: string; 'aria-describedby': string | undefined; 'aria-invalid': boolean | undefined }) => ReactNode }) {
  const id = useId();
  const described = [error ? `${id}-error` : '', help ? `${id}-hint` : ''].filter(Boolean).join(' ');
  return <div className="grid gap-2">
    <label className={label} htmlFor={id}>{title}</label>
    {children({ id, 'aria-describedby': described || undefined, 'aria-invalid': error ? true : undefined })}
    {error && <p className={failure} id={`${id}-error`} role="alert">{error}</p>}
    {help && <p className={hint} id={`${id}-hint`}>{help}</p>}
  </div>;
}

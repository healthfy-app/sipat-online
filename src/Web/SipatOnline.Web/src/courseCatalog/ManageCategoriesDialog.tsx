import { Check, Pencil, Plus, Trash2, X } from 'lucide-react';
import { useState } from 'react';
import { Link } from 'react-router-dom';
import { createCourseCategory, deleteCourseCategory, renameCourseCategory, type CourseCategory } from '@/api';
import { Button } from '@/components/ui/button';
import { Dialog } from '@/components/ui/dialog';
import { Input } from '@/components/ui/input';
import { ErrorNote } from '@/components/ui/note';
import { pluralize } from '@/courseEditor/courseFormat';
import { limits } from '@/lib/limits';
import { useSending } from '@/lib/useSending';

/** The list of categories of the library: add, rename and remove. Removing one only unplaces its subjects. */
export default function ManageCategoriesDialog({
  categories,
  onChanged,
  onClose,
}: {
  categories: CourseCategory[];
  onChanged: () => Promise<void>;
  onClose: () => void;
}) {
  const [newName, setNewName] = useState('');
  const [editing, setEditing] = useState<{ id: string; name: string } | null>(null);
  const [removing, setRemoving] = useState<string | null>(null);
  const { busy, error, send } = useSending();
  const run = (action: () => Promise<unknown>) => send(async () => { await action(); await onChanged(); });

  async function add() {
    if (!newName.trim()) return;
    await run(async () => { await createCourseCategory(newName.trim()); setNewName(''); });
  }

  async function rename() {
    if (!editing || !editing.name.trim()) return;
    await run(async () => { await renameCourseCategory(editing.id, editing.name.trim()); setEditing(null); });
  }

  async function remove(category: CourseCategory) {
    await run(() => deleteCourseCategory(category.id));
    setRemoving(null);
  }

  return (
    <Dialog busy={busy} onClose={onClose} title="Categorias da biblioteca">
      <div className="grid gap-4">
        <p className="m-0 text-sm text-muted-foreground">
          Agrupam os treinamentos da biblioteca (Alimentação, Postura...). Excluir uma categoria não apaga os treinamentos.
        </p>
        <ErrorNote>{error}</ErrorNote>

        <ul aria-label="Categorias" className="m-0 grid list-none gap-2 p-0">
          {categories.map((category) => (
            <li className="flex items-center gap-2 rounded-xl border border-border px-3 py-2" key={category.id}>
              {editing?.id === category.id ? (
                <>
                  <Input
                    aria-label={`Novo nome de ${category.name}`}
                    autoFocus
                    disabled={busy}
                    maxLength={limits.categoryName}
                    onChange={(event) => setEditing({ id: category.id, name: event.target.value })}
                    onKeyDown={(event) => { if (event.key === 'Enter') { event.preventDefault(); void rename(); } if (event.key === 'Escape') setEditing(null); }}
                    value={editing.name}
                  />
                  <Button aria-label="Salvar nome" disabled={busy} onClick={() => void rename()} size="icon-sm" variant="ghost"><Check /></Button>
                  <Button aria-label="Cancelar edição" disabled={busy} onClick={() => setEditing(null)} size="icon-sm" variant="ghost"><X /></Button>
                </>
              ) : removing === category.id ? (
                <>
                  <span className="min-w-0 flex-1 text-sm" role="alert">
                    Excluir <strong className="font-semibold" data-no-translate>{category.name}</strong>?
                    {category.courseCount > 0 && ` ${pluralize(category.courseCount, 'treinamento fica', 'treinamentos ficam')} sem categoria.`}
                  </span>
                  <Button autoFocus disabled={busy} onClick={() => void remove(category)} size="sm" variant="destructive">Excluir</Button>
                  <Button disabled={busy} onClick={() => setRemoving(null)} size="sm" variant="outline">Cancelar</Button>
                </>
              ) : (
                <>
                  <span className="min-w-0 flex-1 truncate font-semibold" data-no-translate>{category.name}</span>
                  {category.courseCount === 0 ? <span className="whitespace-nowrap text-xs tabular-nums text-muted-foreground">nenhum treinamento</span>
                    : <Link className="relative whitespace-nowrap text-xs tabular-nums text-primary no-underline underline-offset-2 after:absolute after:-inset-2 hover:underline" onClick={onClose}
                        title="Ver os treinamentos da categoria" to={`/platform/courses?categoria=${category.id}&status=all`}>{pluralize(category.courseCount, 'treinamento', 'treinamentos')}</Link>}
                  <Button aria-label={`Renomear ${category.name}`} disabled={busy} onClick={() => setEditing({ id: category.id, name: category.name })} size="icon-sm" variant="ghost"><Pencil /></Button>
                  <Button aria-label={`Excluir ${category.name}`} disabled={busy} onClick={() => { setEditing(null); setRemoving(category.id); }} size="icon-sm" variant="ghost"><Trash2 /></Button>
                </>
              )}
            </li>
          ))}
          {categories.length === 0 && <li className="text-sm text-muted-foreground">Nenhuma categoria ainda.</li>}
        </ul>

        <form className="flex gap-2" onSubmit={(event) => { event.preventDefault(); void add(); }}>
          <Input aria-label="Nova categoria" disabled={busy} maxLength={limits.categoryName} onChange={(event) => setNewName(event.target.value)} placeholder="Nova categoria" value={newName} />
          <Button disabled={busy || !newName.trim()} type="submit"><Plus /> Adicionar</Button>
        </form>
      </div>
    </Dialog>
  );
}

import { useState, type FormEvent } from 'react';
import { ApiError, apiRequest } from '../../services/api';
import type { CategoryResponse, EditionResponse } from '../../types/api';

interface Props {
  editions: EditionResponse[];
  categories: CategoryResponse[];
  onRefresh: () => Promise<void>;
}

export function AdminEditionsTab({ editions, categories, onRefresh }: Props) {
  const [error, setError] = useState<string | null>(null);
  const [year, setYear] = useState(new Date().getFullYear());
  const [name, setName] = useState(`Leopoldina Game Awards ${new Date().getFullYear()}`);

  const [linkEditionId, setLinkEditionId] = useState('');
  const [linkCategoryId, setLinkCategoryId] = useState('');

  const [elCategoryAwardId, setElCategoryAwardId] = useState('');
  const [opensAt, setOpensAt] = useState('');
  const [closesAt, setClosesAt] = useState('');

  async function runAction(fn: () => Promise<void>) {
    setError(null);
    try {
      await fn();
      await onRefresh();
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'Erro ao executar operação.');
    }
  }

  async function handleCreateEdition(e: FormEvent) {
    e.preventDefault();
    await runAction(() =>
      apiRequest('/api/editions', {
        method: 'POST',
        body: JSON.stringify({ year: Number(year), name }),
      })
    );
  }

  async function handleAddCategory(e: FormEvent) {
    e.preventDefault();
    await runAction(() =>
      apiRequest(`/api/editions/${linkEditionId}/categories`, {
        method: 'POST',
        body: JSON.stringify({ categoryId: linkCategoryId }),
      })
    );
  }

  async function handleCreateNomination(e: FormEvent) {
    e.preventDefault();
    await runAction(async () => {
      await apiRequest('/api/elections', {
        method: 'POST',
        body: JSON.stringify({
          categoryAwardId: elCategoryAwardId,
          opensAt: new Date(opensAt).toISOString(),
          closesAt: new Date(closesAt).toISOString(),
        }),
      });
      setOpensAt('');
      setClosesAt('');
    });
  }

  const allCategoryAwards = editions.flatMap((ed) =>
    ed.categories.map((ca) => ({
      id: ca.id,
      label: `${ed.year} — ${ca.categoryName}`,
    }))
  );

  return (
    <div className="space-y-8">
      {error && (
        <div className="rounded-lg border border-red-500/40 bg-red-500/10 px-4 py-3 text-sm text-red-300">
          {error}
        </div>
      )}

      <section className="rounded-2xl border border-zinc-800 bg-zinc-900/50 p-6 space-y-4">
        <h2 className="text-lg font-semibold text-amber-400">Nova Edição</h2>
        <form onSubmit={handleCreateEdition} className="grid gap-3 sm:grid-cols-3">
          <input
            type="number"
            required
            value={year}
            onChange={(e) => setYear(Number(e.target.value))}
            className="rounded-lg border border-zinc-700 bg-zinc-950 px-3 py-2 text-sm"
          />
          <input
            type="text"
            required
            value={name}
            onChange={(e) => setName(e.target.value)}
            className="sm:col-span-2 rounded-lg border border-zinc-700 bg-zinc-950 px-3 py-2 text-sm"
          />
          <button type="submit" className="w-fit rounded-lg bg-amber-500 px-4 py-2 text-sm font-semibold text-zinc-950 hover:bg-amber-400 cursor-pointer">
            Criar edição
          </button>
        </form>
      </section>

      <section className="rounded-2xl border border-zinc-800 bg-zinc-900/50 p-6 space-y-4">
        <h2 className="text-lg font-semibold text-amber-400">Vincular Categoria à Edição</h2>
        <form onSubmit={handleAddCategory} className="grid gap-3 sm:grid-cols-2">
          <select
            required
            value={linkEditionId}
            onChange={(e) => setLinkEditionId(e.target.value)}
            className="rounded-lg border border-zinc-700 bg-zinc-950 px-3 py-2 text-sm"
          >
            <option value="">Selecione a edição</option>
            {editions.map((ed) => (
              <option key={ed.id} value={ed.id}>{ed.name}</option>
            ))}
          </select>
          <select
            required
            value={linkCategoryId}
            onChange={(e) => setLinkCategoryId(e.target.value)}
            className="rounded-lg border border-zinc-700 bg-zinc-950 px-3 py-2 text-sm"
          >
            <option value="">Selecione a categoria</option>
            {categories.filter((c) => c.isActive).map((c) => (
              <option key={c.id} value={c.id}>{c.name}</option>
            ))}
          </select>
          <button type="submit" className="w-fit rounded-lg bg-amber-500 px-4 py-2 text-sm font-semibold text-zinc-950 hover:bg-amber-400 cursor-pointer">
            Adicionar categoria
          </button>
        </form>
      </section>

      <section className="rounded-2xl border border-zinc-800 bg-zinc-900/50 p-6 space-y-4">
        <h2 className="text-lg font-semibold text-amber-400">Criar Eleição de Indicação</h2>
        <form onSubmit={handleCreateNomination} className="grid gap-3 sm:grid-cols-3">
          <select
            required
            value={elCategoryAwardId}
            onChange={(e) => setElCategoryAwardId(e.target.value)}
            className="sm:col-span-3 rounded-lg border border-zinc-700 bg-zinc-950 px-3 py-2 text-sm"
          >
            <option value="">Selecione Edição / Categoria</option>
            {allCategoryAwards.map((ca) => (
              <option key={ca.id} value={ca.id}>{ca.label}</option>
            ))}
          </select>
          <div>
            <label className="block text-xs text-zinc-400 mb-1">Abertura (horário local)</label>
            <input
              type="datetime-local"
              required
              value={opensAt}
              onChange={(e) => setOpensAt(e.target.value)}
              className="w-full rounded-lg border border-zinc-700 bg-zinc-950 px-3 py-2 text-sm"
            />
          </div>
          <div>
            <label className="block text-xs text-zinc-400 mb-1">Encerramento (horário local)</label>
            <input
              type="datetime-local"
              required
              value={closesAt}
              onChange={(e) => setClosesAt(e.target.value)}
              className="w-full rounded-lg border border-zinc-700 bg-zinc-950 px-3 py-2 text-sm"
            />
          </div>
          <div className="flex items-end">
            <button type="submit" className="rounded-lg bg-amber-500 px-4 py-2 text-sm font-semibold text-zinc-950 hover:bg-amber-400 cursor-pointer">
              Agendar indicação
            </button>
          </div>
        </form>
      </section>
    </div>
  );
}
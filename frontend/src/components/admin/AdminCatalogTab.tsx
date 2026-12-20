import { useState, type FormEvent } from 'react';
import { ApiError, apiRequest } from '../../services/api';
import type { CategoryResponse, GameResponse, GenreResponse } from '../../types/api';

interface Props {
  genres: GenreResponse[];
  games: GameResponse[];
  categories: CategoryResponse[];
  onRefresh: () => Promise<void>;
}

export function AdminCatalogTab({ genres, games, categories, onRefresh }: Props) {
  const [error, setError] = useState<string | null>(null);

  const [genreName, setGenreName] = useState('');
  const [gameName, setGameName] = useState('');
  const [gameYear, setGameYear] = useState(new Date().getFullYear());
  const [gameGenreId, setGameGenreId] = useState('');

  const [catName, setCatName] = useState('');
  const [catDesc, setCatDesc] = useState('');
  const [catGenreId, setCatGenreId] = useState('');

  async function runAction(fn: () => Promise<void>) {
    setError(null);
    try {
      await fn();
      await onRefresh();
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'Erro ao executar operação.');
    }
  }

  async function handleCreateGenre(e: FormEvent) {
    e.preventDefault();
    await runAction(async () => {
      await apiRequest('/api/genres', {
        method: 'POST',
        body: JSON.stringify({ name: genreName }),
      });
      setGenreName('');
    });
  }

  async function handleCreateGame(e: FormEvent) {
    e.preventDefault();
    await runAction(async () => {
      await apiRequest('/api/games', {
        method: 'POST',
        body: JSON.stringify({ name: gameName, releaseYear: Number(gameYear), genreId: gameGenreId }),
      });
      setGameName('');
    });
  }

  async function handleCreateCategory(e: FormEvent) {
    e.preventDefault();
    await runAction(async () => {
      await apiRequest('/api/categories', {
        method: 'POST',
        body: JSON.stringify({
          name: catName,
          description: catDesc,
          genreId: catGenreId || null,
        }),
      });
      setCatName('');
      setCatDesc('');
    });
  }

  return (
    <div className="space-y-8">
      {error && (
        <div className="rounded-lg border border-red-500/40 bg-red-500/10 px-4 py-3 text-sm text-red-300">
          {error}
        </div>
      )}

      {/* Gêneros */}
      <section className="rounded-2xl border border-zinc-800 bg-zinc-900/50 p-6 space-y-4">
        <h2 className="text-lg font-semibold text-amber-400">Gêneros</h2>
        <form onSubmit={handleCreateGenre} className="flex flex-wrap gap-2">
          <input
            type="text"
            required
            placeholder="Nome do gênero (ex.: RPG)"
            value={genreName}
            onChange={(e) => setGenreName(e.target.value)}
            className="flex-1 min-w-48 rounded-lg border border-zinc-700 bg-zinc-950 px-3 py-2 text-sm"
          />
          <button type="submit" className="rounded-lg bg-amber-500 px-4 py-2 text-sm font-semibold text-zinc-950 hover:bg-amber-400 cursor-pointer">
            Adicionar gênero
          </button>
        </form>
        <div className="flex flex-wrap gap-2">
          {genres.map((g) => (
            <span key={g.id} className="rounded-full border border-zinc-700 bg-zinc-950 px-3 py-1 text-xs text-zinc-300">
              {g.name}
            </span>
          ))}
        </div>
      </section>

      {/* Jogos */}
      <section className="rounded-2xl border border-zinc-800 bg-zinc-900/50 p-6 space-y-4">
        <h2 className="text-lg font-semibold text-amber-400">Jogos</h2>
        <form onSubmit={handleCreateGame} className="grid gap-3 sm:grid-cols-4">
          <input
            type="text"
            required
            placeholder="Nome do jogo"
            value={gameName}
            onChange={(e) => setGameName(e.target.value)}
            className="sm:col-span-2 rounded-lg border border-zinc-700 bg-zinc-950 px-3 py-2 text-sm"
          />
          <input
            type="number"
            required
            min={1970}
            max={2100}
            value={gameYear}
            onChange={(e) => setGameYear(Number(e.target.value))}
            className="rounded-lg border border-zinc-700 bg-zinc-950 px-3 py-2 text-sm"
          />
          <select
            required
            value={gameGenreId}
            onChange={(e) => setGameGenreId(e.target.value)}
            className="rounded-lg border border-zinc-700 bg-zinc-950 px-3 py-2 text-sm"
          >
            <option value="">Selecione o gênero</option>
            {genres.map((g) => (
              <option key={g.id} value={g.id}>{g.name}</option>
            ))}
          </select>
          <button type="submit" className="sm:col-span-4 w-fit rounded-lg bg-amber-500 px-4 py-2 text-sm font-semibold text-zinc-950 hover:bg-amber-400 cursor-pointer">
            Cadastrar jogo
          </button>
        </form>

        <div className="divide-y divide-zinc-800">
          {games.map((game) => (
            <div key={game.id} className="flex items-center justify-between py-2.5 text-sm">
              <div>
                <span className={game.isActive ? 'text-zinc-100' : 'text-zinc-500 line-through'}>
                  {game.name}
                </span>
                <span className="ml-2 text-xs text-zinc-400">
                  ({game.genreName} · {game.releaseYear})
                </span>
              </div>
              <button
                type="button"
                onClick={() =>
                  runAction(() =>
                    apiRequest(`/api/games/${game.id}/status`, {
                      method: 'PATCH',
                      body: JSON.stringify({ isActive: !game.isActive }),
                    })
                  )
                }
                className="rounded-md border border-zinc-700 px-2.5 py-1 text-xs text-zinc-300 hover:border-amber-500 cursor-pointer"
              >
                {game.isActive ? 'Desativar' : 'Ativar'}
              </button>
            </div>
          ))}
        </div>
      </section>

      {/* Categorias */}
      <section className="rounded-2xl border border-zinc-800 bg-zinc-900/50 p-6 space-y-4">
        <h2 className="text-lg font-semibold text-amber-400">Categorias</h2>
        <form onSubmit={handleCreateCategory} className="grid gap-3 sm:grid-cols-3">
          <input
            type="text"
            required
            placeholder="Nome (ex.: Jogo do Ano)"
            value={catName}
            onChange={(e) => setCatName(e.target.value)}
            className="rounded-lg border border-zinc-700 bg-zinc-950 px-3 py-2 text-sm"
          />
          <input
            type="text"
            required
            placeholder="Descrição"
            value={catDesc}
            onChange={(e) => setCatDesc(e.target.value)}
            className="rounded-lg border border-zinc-700 bg-zinc-950 px-3 py-2 text-sm"
          />
          <select
            value={catGenreId}
            onChange={(e) => setCatGenreId(e.target.value)}
            className="rounded-lg border border-zinc-700 bg-zinc-950 px-3 py-2 text-sm"
          >
            <option value="">Todos os gêneros (geral)</option>
            {genres.map((g) => (
              <option key={g.id} value={g.id}>{g.name}</option>
            ))}
          </select>
          <button type="submit" className="sm:col-span-3 w-fit rounded-lg bg-amber-500 px-4 py-2 text-sm font-semibold text-zinc-950 hover:bg-amber-400 cursor-pointer">
            Cadastrar categoria
          </button>
        </form>

        <div className="divide-y divide-zinc-800">
          {categories.map((cat) => (
            <div key={cat.id} className="flex items-center justify-between py-2.5 text-sm">
              <div>
                <span className={cat.isActive ? 'text-zinc-100' : 'text-zinc-500 line-through'}>
                  {cat.name}
                </span>
                <span className="ml-2 text-xs text-zinc-400">
                  ({cat.genreName ?? 'Geral'})
                </span>
              </div>
              <button
                type="button"
                onClick={() =>
                  runAction(() =>
                    apiRequest(`/api/categories/${cat.id}/status`, {
                      method: 'PATCH',
                      body: JSON.stringify({ isActive: !cat.isActive }),
                    })
                  )
                }
                className="rounded-md border border-zinc-700 px-2.5 py-1 text-xs text-zinc-300 hover:border-amber-500 cursor-pointer"
              >
                {cat.isActive ? 'Desativar' : 'Ativar'}
              </button>
            </div>
          ))}
        </div>
      </section>
    </div>
  );
}
import { Gamepad2, Tag } from 'lucide-react';
import { useEffect, useState } from 'react';
import { apiRequest } from '../services/api';
import type { CategoryResponse, GameResponse, GenreResponse } from '../types/api';

export function CatalogPage() {
  const [games, setGames] = useState<GameResponse[]>([]);
  const [categories, setCategories] = useState<CategoryResponse[]>([]);
  const [genres, setGenres] = useState<GenreResponse[]>([]);
  const [genreFilter, setGenreFilter] = useState('');
  const [yearFilter, setYearFilter] = useState('');
  const [loading, setLoading] = useState(true);

  useEffect(() => {
    Promise.all([
      apiRequest<GameResponse[]>('/api/games?activeOnly=true'),
      apiRequest<CategoryResponse[]>('/api/categories?activeOnly=true'),
      apiRequest<GenreResponse[]>('/api/genres'),
    ])
      .then(([g, c, gn]) => {
        setGames(g);
        setCategories(c);
        setGenres(gn);
      })
      .finally(() => setLoading(false));
  }, []);

  const filteredGames = games.filter((g) => {
    if (genreFilter && g.genreId !== genreFilter) return false;
    if (yearFilter && g.releaseYear !== Number(yearFilter)) return false;
    return true;
  });

  if (loading) return <p className="text-sm text-zinc-400">Carregando catálogo...</p>;

  return (
    <div className="space-y-10">
      <section className="space-y-4">
        <div className="flex flex-wrap items-center justify-between gap-4">
          <h1 className="flex items-center gap-2 text-2xl font-bold text-amber-400">
            <Gamepad2 className="h-6 w-6" /> Catálogo de Jogos
          </h1>
          <div className="flex gap-2">
            <select
              value={genreFilter}
              onChange={(e) => setGenreFilter(e.target.value)}
              className="rounded-lg border border-zinc-700 bg-zinc-900 px-3 py-1.5 text-sm"
            >
              <option value="">Todos os gêneros</option>
              {genres.map((g) => (
                <option key={g.id} value={g.id}>{g.name}</option>
              ))}
            </select>
            <input
              type="number"
              placeholder="Ano"
              value={yearFilter}
              onChange={(e) => setYearFilter(e.target.value)}
              className="w-24 rounded-lg border border-zinc-700 bg-zinc-900 px-3 py-1.5 text-sm"
            />
          </div>
        </div>

        <div className="grid gap-3 sm:grid-cols-2 lg:grid-cols-3">
          {filteredGames.map((game) => (
            <div key={game.id} className="rounded-xl border border-zinc-800 bg-zinc-900/50 p-4">
              <p className="font-semibold text-zinc-100">{game.name}</p>
              <p className="mt-1 text-xs text-zinc-400">
                {game.genreName} · Lançamento: {game.releaseYear}
              </p>
            </div>
          ))}
        </div>
      </section>

      <section className="space-y-4">
        <h2 className="flex items-center gap-2 text-xl font-bold text-amber-400">
          <Tag className="h-5 w-5" /> Categorias
        </h2>
        <div className="grid gap-3 sm:grid-cols-2">
          {categories.map((cat) => (
            <div key={cat.id} className="rounded-xl border border-zinc-800 bg-zinc-900/50 p-4">
              <div className="flex items-center justify-between gap-2">
                <p className="font-semibold text-zinc-100">{cat.name}</p>
                <span className="rounded-full border border-zinc-700 px-2 py-0.5 text-xs text-zinc-400">
                  {cat.genreName ?? 'Todos os gêneros'}
                </span>
              </div>
              <p className="mt-1 text-xs text-zinc-400">{cat.description}</p>
            </div>
          ))}
        </div>
      </section>
    </div>
  );
}
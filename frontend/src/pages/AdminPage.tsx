import { useCallback, useEffect, useState } from 'react';
import { AdminCatalogTab } from '../components/admin/AdminCatalogTab';
import { AdminEditionsTab } from '../components/admin/AdminEditionsTab';
import { AdminElectionsTab } from '../components/admin/AdminElectionsTab';
import { apiRequest } from '../services/api';
import type { CategoryResponse, EditionResponse, ElectionResponse, GameResponse, GenreResponse } from '../types/api';

type Tab = 'elections' | 'editions' | 'catalog';

export function AdminPage() {
  const [tab, setTab] = useState<Tab>('elections');
  const [genres, setGenres] = useState<GenreResponse[]>([]);
  const [games, setGames] = useState<GameResponse[]>([]);
  const [categories, setCategories] = useState<CategoryResponse[]>([]);
  const [editions, setEditions] = useState<EditionResponse[]>([]);
  const [elections, setElections] = useState<ElectionResponse[]>([]);
  const [loading, setLoading] = useState(true);

  const loadAll = useCallback(async () => {
    const [gn, gm, ct, ed, el] = await Promise.all([
      apiRequest<GenreResponse[]>('/api/genres'),
      apiRequest<GameResponse[]>('/api/games'),
      apiRequest<CategoryResponse[]>('/api/categories'),
      apiRequest<EditionResponse[]>('/api/editions'),
      apiRequest<ElectionResponse[]>('/api/elections'),
    ]);
    setGenres(gn);
    setGames(gm);
    setCategories(ct);
    setEditions(ed);
    setElections(el);
    setLoading(false);
  }, []);

  useEffect(() => {
    loadAll();
  }, [loadAll]);

  const tabClass = (t: Tab) =>
    `rounded-lg px-4 py-2 text-sm font-medium cursor-pointer transition ${
      tab === t
        ? 'bg-amber-500 text-zinc-950 font-semibold'
        : 'border border-zinc-800 text-zinc-300 hover:border-zinc-700'
    }`;

  if (loading) return <p className="text-sm text-zinc-400">Carregando painel...</p>;

  return (
    <div className="space-y-6">
      <div className="flex flex-wrap items-center justify-between gap-4">
        <h1 className="text-2xl font-bold text-amber-400">Painel Administrativo</h1>
        <div className="flex gap-2">
          <button type="button" onClick={() => setTab('elections')} className={tabClass('elections')}>
            Eleições
          </button>
          <button type="button" onClick={() => setTab('editions')} className={tabClass('editions')}>
            Edições
          </button>
          <button type="button" onClick={() => setTab('catalog')} className={tabClass('catalog')}>
            Catálogo
          </button>
        </div>
      </div>

      {tab === 'elections' && <AdminElectionsTab elections={elections} onRefresh={loadAll} />}
      {tab === 'editions' && <AdminEditionsTab editions={editions} categories={categories} onRefresh={loadAll} />}
      {tab === 'catalog' && (
        <AdminCatalogTab genres={genres} games={games} categories={categories} onRefresh={loadAll} />
      )}
    </div>
  );
}
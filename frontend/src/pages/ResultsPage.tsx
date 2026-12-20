import { Crown, Trophy } from 'lucide-react';
import { useEffect, useState } from 'react';
import { apiRequest } from '../services/api';
import type { EditionResponse, ElectionResultsResponse } from '../types/api';

export function ResultsPage() {
  const [editions, setEditions] = useState<EditionResponse[]>([]);
  const [selectedEditionId, setSelectedEditionId] = useState('');
  const [results, setResults] = useState<ElectionResultsResponse[]>([]);
  const [loading, setLoading] = useState(true);

  useEffect(() => {
    apiRequest<EditionResponse[]>('/api/editions')
      .then((eds) => {
        setEditions(eds);
        if (eds.length > 0) setSelectedEditionId(eds[0].id);
      })
      .finally(() => setLoading(false));
  }, []);

  useEffect(() => {
    if (!selectedEditionId) return;
    apiRequest<ElectionResultsResponse[]>(`/api/editions/${selectedEditionId}/results`)
      .then(setResults)
      .catch(() => setResults([]));
  }, [selectedEditionId]);

  if (loading) return <p className="text-sm text-zinc-400">Carregando resultados...</p>;

  return (
    <div className="space-y-6">
      <div className="flex flex-wrap items-center justify-between gap-4">
        <h1 className="flex items-center gap-2 text-2xl font-bold text-amber-400">
          <Trophy className="h-6 w-6" /> Resultados e Vencedores
        </h1>
        {editions.length > 0 && (
          <select
            value={selectedEditionId}
            onChange={(e) => setSelectedEditionId(e.target.value)}
            className="rounded-lg border border-zinc-700 bg-zinc-900 px-3 py-2 text-sm"
          >
            {editions.map((ed) => (
              <option key={ed.id} value={ed.id}>{ed.name}</option>
            ))}
          </select>
        )}
      </div>

      {results.length === 0 ? (
        <div className="rounded-xl border border-zinc-800 bg-zinc-900/40 p-6 text-sm text-zinc-400">
          Nenhum resultado final publicado para esta edição ainda.
        </div>
      ) : (
        <div className="grid gap-6 md:grid-cols-2">
          {results.map((cat) => (
            <div key={cat.votingRoundId} className="rounded-2xl border border-zinc-800 bg-zinc-900/60 p-6 space-y-4">
              <h2 className="text-lg font-bold text-zinc-100">{cat.categoryName}</h2>
              <ul className="space-y-2">
                {cat.entries.map((entry) => (
                  <li
                    key={entry.gameId}
                    className={`flex items-center justify-between rounded-lg border px-4 py-2.5 text-sm ${
                      entry.isWinner
                        ? 'border-amber-500/60 bg-amber-500/15 text-amber-200'
                        : 'border-zinc-800 bg-zinc-950/60 text-zinc-300'
                    }`}
                  >
                    <span className="flex items-center gap-2 font-medium">
                      {entry.isWinner && <Crown className="h-4 w-4 text-amber-400" />}
                      {entry.gameName}
                    </span>
                    <span className="text-xs text-zinc-400">{entry.voteCount} voto(s)</span>
                  </li>
                ))}
              </ul>
            </div>
          ))}
        </div>
      )}
    </div>
  );
}
import { CheckCircle2 } from 'lucide-react';
import { useEffect, useState } from 'react';
import { Link } from 'react-router-dom';
import { formatLocalDateTime } from '../components/StatusBadge';
import { apiRequest } from '../services/api';
import type { ParticipationHistoryItem } from '../types/api';

export function ParticipationsPage() {
  const [items, setItems] = useState<ParticipationHistoryItem[]>([]);
  const [loading, setLoading] = useState(true);

  useEffect(() => {
    apiRequest<ParticipationHistoryItem[]>('/api/elections/my-participations')
      .then(setItems)
      .finally(() => setLoading(false));
  }, []);

  if (loading) return <p className="text-sm text-zinc-400">Carregando participações...</p>;

  return (
    <div className="space-y-6">
      <div>
        <h1 className="text-2xl font-bold text-amber-400">Minhas Participações</h1>
        <p className="mt-1 text-sm text-zinc-400">
          Registro de comparecimento às urnas. Por sigilo, suas escolhas não são armazenadas com sua conta.
        </p>
      </div>

      {items.length === 0 ? (
        <div className="rounded-xl border border-zinc-800 bg-zinc-900/40 p-6 text-sm text-zinc-400">
          Você ainda não participou de nenhuma votação.
        </div>
      ) : (
        <div className="space-y-3">
          {items.map((item) => (
            <Link
              key={item.votingRoundId}
              to={`/elections/${item.votingRoundId}`}
              className="flex items-center justify-between rounded-xl border border-zinc-800 bg-zinc-900/60 p-4 hover:border-amber-500/40"
            >
              <div>
                <p className="font-semibold text-zinc-100">{item.categoryName}</p>
                <p className="text-xs text-zinc-400">
                  {item.editionName} · {item.type === 'Nomination' ? 'Indicação' : 'Final'}
                </p>
              </div>
              <div className="flex items-center gap-2 text-xs text-emerald-400">
                <CheckCircle2 className="h-4 w-4" />
                {formatLocalDateTime(item.submittedAt)}
              </div>
            </Link>
          ))}
        </div>
      )}
    </div>
  );
}
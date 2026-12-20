import { useEffect, useState } from 'react';
import { formatLocalDateTime, StatusBadge } from '../StatusBadge';
import { ApiError, apiRequest } from '../../services/api';
import type { ElectionResponse, ElectionStatsResponse, TallyResponse } from '../../types/api';

interface Props {
  elections: ElectionResponse[];
  onRefresh: () => Promise<void>;
}

function toLocalInput(iso: string | null): string {
  if (!iso) return '';
  const d = new Date(iso);
  const pad = (n: number) => String(n).padStart(2, '0');
  return `${d.getFullYear()}-${pad(d.getMonth() + 1)}-${pad(d.getDate())}T${pad(d.getHours())}:${pad(d.getMinutes())}`;
}

export function AdminElectionsTab({ elections, onRefresh }: Props) {
  const [stats, setStats] = useState<Record<string, number>>({});
  const [dates, setDates] = useState<Record<string, { opensAt: string; closesAt: string }>>({});
  const [tallyPreview, setTallyPreview] = useState<Record<string, TallyResponse>>({});
  const [error, setError] = useState<string | null>(null);

  useEffect(() => {
    const initialDates: Record<string, { opensAt: string; closesAt: string }> = {};
    for (const el of elections) {
      initialDates[el.id] = {
        opensAt: toLocalInput(el.opensAt),
        closesAt: toLocalInput(el.closesAt),
      };
    }
    setDates(initialDates);

    Promise.all(
      elections.map((el) =>
        apiRequest<ElectionStatsResponse>(`/api/elections/${el.id}/stats`)
          .then((s) => [el.id, s.totalParticipants] as const)
          .catch(() => [el.id, 0] as const)
      )
    ).then((pairs) => setStats(Object.fromEntries(pairs)));
  }, [elections]);

  async function runAction(fn: () => Promise<void>) {
    setError(null);
    try {
      await fn();
      await onRefresh();
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'Erro ao executar operação.');
    }
  }

  return (
    <div className="space-y-4">
      {error && (
        <div className="rounded-lg border border-red-500/40 bg-red-500/10 px-4 py-3 text-sm text-red-300">
          {error}
        </div>
      )}

      {elections.length === 0 ? (
        <p className="text-sm text-zinc-400">Nenhuma eleição cadastrada ainda.</p>
      ) : (
        elections.map((el) => {
          const d = dates[el.id] ?? { opensAt: '', closesAt: '' };
          const preview = tallyPreview[el.id];

          return (
            <div key={el.id} className="rounded-2xl border border-zinc-800 bg-zinc-900/50 p-6 space-y-4">
              <div className="flex flex-wrap items-center justify-between gap-2">
                <div>
                  <span className="text-xs text-zinc-400">
                    {el.editionName} · {el.type === 'Nomination' ? 'Indicação' : 'Final'}
                  </span>
                  <h3 className="text-lg font-semibold text-zinc-100">{el.categoryName}</h3>
                </div>
                <div className="flex items-center gap-3">
                  <span className="text-xs text-zinc-400">
                    Opções: <strong className="text-zinc-200">{el.optionCount}</strong> · Votantes:{' '}
                    <strong className="text-amber-400">{stats[el.id] ?? 0}</strong>
                  </span>
                  <StatusBadge status={el.effectiveStatus} />
                </div>
              </div>

              <p className="text-xs text-zinc-400">
                Janela atual: {formatLocalDateTime(el.opensAt)} até {formatLocalDateTime(el.closesAt)}
              </p>

              {el.effectiveStatus === 'Scheduled' && (
                <div className="flex flex-wrap items-end gap-3 border-t border-zinc-800 pt-4">
                  <div>
                    <label className="block text-xs text-zinc-400 mb-1">Abertura</label>
                    <input
                      type="datetime-local"
                      value={d.opensAt}
                      onChange={(e) =>
                        setDates({ ...dates, [el.id]: { ...d, opensAt: e.target.value } })
                      }
                      className="rounded-lg border border-zinc-700 bg-zinc-950 px-3 py-1.5 text-xs"
                    />
                  </div>
                  <div>
                    <label className="block text-xs text-zinc-400 mb-1">Encerramento</label>
                    <input
                      type="datetime-local"
                      value={d.closesAt}
                      onChange={(e) =>
                        setDates({ ...dates, [el.id]: { ...d, closesAt: e.target.value } })
                      }
                      className="rounded-lg border border-zinc-700 bg-zinc-950 px-3 py-1.5 text-xs"
                    />
                  </div>
                  <button
                    type="button"
                    disabled={!d.opensAt || !d.closesAt}
                    onClick={() =>
                      runAction(() =>
                        apiRequest(`/api/elections/${el.id}/schedule`, {
                          method: 'PUT',
                          body: JSON.stringify({
                            opensAt: new Date(d.opensAt).toISOString(),
                            closesAt: new Date(d.closesAt).toISOString(),
                          }),
                        })
                      )
                    }
                    className="rounded-lg bg-amber-500 px-3 py-1.5 text-xs font-semibold text-zinc-950 hover:bg-amber-400 disabled:opacity-40 cursor-pointer"
                  >
                    Salvar datas
                  </button>
                  {el.type === 'Nomination' && (
                    <button
                      type="button"
                      onClick={() =>
                        runAction(() =>
                          apiRequest(`/api/elections/${el.id}/refresh-options`, { method: 'POST' })
                        )
                      }
                      className="rounded-lg border border-zinc-700 px-3 py-1.5 text-xs text-zinc-300 hover:border-amber-500 cursor-pointer"
                    >
                      Atualizar opções do catálogo
                    </button>
                  )}
                </div>
              )}

              {el.effectiveStatus === 'Closed' && (
                <div className="border-t border-zinc-800 pt-4">
                  <button
                    type="button"
                    onClick={() =>
                      runAction(async () => {
                        const res = await apiRequest<TallyResponse>(`/api/elections/${el.id}/tally`, {
                          method: 'POST',
                        });
                        setTallyPreview((prev) => ({ ...prev, [el.id]: res }));
                      })
                    }
                    className="rounded-lg bg-amber-500 px-4 py-2 text-xs font-semibold text-zinc-950 hover:bg-amber-400 cursor-pointer"
                  >
                    Apurar eleição
                  </button>
                </div>
              )}

              {el.effectiveStatus === 'Tallied' && (
                <div className="border-t border-zinc-800 pt-4">
                  <button
                    type="button"
                    onClick={() =>
                      runAction(() =>
                        apiRequest(`/api/elections/${el.id}/publish-results`, { method: 'POST' })
                      )
                    }
                    className="rounded-lg bg-emerald-500 px-4 py-2 text-xs font-semibold text-zinc-950 hover:bg-emerald-400 cursor-pointer"
                  >
                    Publicar resultados
                  </button>
                </div>
              )}

              {preview && (
                <div className="rounded-xl border border-sky-500/30 bg-sky-500/10 p-4 text-xs space-y-1">
                  <p className="font-semibold text-sky-300">Prévia da apuração ({preview.status}):</p>
                  {preview.entries.map((entry) => (
                    <p key={entry.gameId} className="text-zinc-300">
                      {entry.position}º {entry.gameName} —{' '}
                      {preview.type === 'Nomination' ? `${entry.points} pts` : `${entry.voteCount} voto(s)`}
                      {entry.isWinner ? ' 🏆' : ''}
                    </p>
                  ))}
                </div>
              )}
            </div>
          );
        })
      )}
    </div>
  );
}
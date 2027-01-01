import { ArrowDown, ArrowUp, CheckCircle2, Lock, Plus, Trash2 } from 'lucide-react';
import { useEffect, useState } from 'react';
import { Link, useParams } from 'react-router-dom';
import { formatLocalDateTime, StatusBadge } from '../components/StatusBadge';
import { useAuth } from '../contexts/AuthContext';
import { ApiError, apiRequest } from '../services/api';
import type {
  ElectionResponse,
  ParticipationResponse,
  RoundOptionResponse,
  VoteConfirmationResponse,
} from '../types/api';

export function ElectionVotePage() {
  const { id } = useParams<{ id: string }>();
  const { user, isAdmin } = useAuth();

  const [election, setElection] = useState<ElectionResponse | null>(null);
  const [options, setOptions] = useState<RoundOptionResponse[]>([]);
  const [participation, setParticipation] = useState<ParticipationResponse | null>(null);
  const [selectedIds, setSelectedIds] = useState<string[]>([]);
  const [loading, setLoading] = useState(true);
  const [submitting, setSubmitting] = useState(false);
  const [error, setError] = useState<string | null>(null);

  useEffect(() => {
    if (!id) return;
    setLoading(true);
    Promise.all([
      apiRequest<ElectionResponse>(`/api/elections/${id}`),
      apiRequest<RoundOptionResponse[]>(`/api/elections/${id}/options`),
      user && !isAdmin
        ? apiRequest<ParticipationResponse>(`/api/elections/${id}/participation`)
        : Promise.resolve(null),
    ])
      .then(([el, opts, part]) => {
        setElection(el);
        setOptions(opts);
        setParticipation(part);
      })
      .catch((err) => setError(err instanceof ApiError ? err.message : 'Erro ao carregar eleição.'))
      .finally(() => setLoading(false));
  }, [id, user]);

  if (loading) return <p className="text-sm text-zinc-400">Carregando eleição...</p>;
  if (!election) return <p className="text-sm text-red-400">{error ?? 'Eleição não encontrada.'}</p>;

  const requiredCount = election.type === 'Final' ? 1 : Math.min(5, options.length);
  const isOpen = election.effectiveStatus === 'Open';
  const canVote = Boolean(user && !isAdmin && isOpen && !participation?.hasVoted);

  function addSelection(optionId: string) {
    if (selectedIds.includes(optionId)) return;
    if (election?.type === 'Final') {
      setSelectedIds([optionId]);
      return;
    }
    if (selectedIds.length < requiredCount) {
      setSelectedIds([...selectedIds, optionId]);
    }
  }

  function removeSelection(optionId: string) {
    setSelectedIds(selectedIds.filter((x) => x !== optionId));
  }

  function moveSelection(index: number, delta: -1 | 1) {
    const target = index + delta;
    if (target < 0 || target >= selectedIds.length) return;
    const copy = [...selectedIds];
    [copy[index], copy[target]] = [copy[target], copy[index]];
    setSelectedIds(copy);
  }

  async function handleSubmitVote() {
    if (!id) return;
    setError(null);
    setSubmitting(true);
    try {
      const conf = await apiRequest<VoteConfirmationResponse>(`/api/elections/${id}/vote`, {
        method: 'POST',
        body: JSON.stringify({ rankedOptionIds: selectedIds }),
      });
      setParticipation({ hasVoted: true, submittedAt: conf.submittedAt });
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'Erro ao registrar voto.');
    } finally {
      setSubmitting(false);
    }
  }

  const optionMap = new Map(options.map((o) => [o.id, o]));

  return (
    <div className="space-y-6">
      <div className="rounded-2xl border border-zinc-800 bg-zinc-900/60 p-6">
        <div className="flex flex-wrap items-center justify-between gap-2">
          <span className="text-xs font-medium text-zinc-400">
            {election.editionName} · {election.type === 'Nomination' ? '1ª Etapa: Indicação' : '2ª Etapa: Final'}
          </span>
          <StatusBadge status={election.effectiveStatus} />
        </div>
        <h1 className="mt-2 text-2xl font-bold text-brand-400">{election.categoryName}</h1>
        <p className="mt-2 text-xs text-zinc-400">
          Janela: {formatLocalDateTime(election.opensAt)} até {formatLocalDateTime(election.closesAt)}
        </p>
      </div>

      {participation?.hasVoted && (
        <div className="rounded-xl border border-emerald-500/40 bg-emerald-500/10 p-5 text-sm text-emerald-200">
          <div className="flex items-center gap-2 font-semibold">
            <CheckCircle2 className="h-5 w-5 text-emerald-400" />
            Participação registrada com sucesso!
          </div>
          <p className="mt-1 text-xs text-emerald-300/80">
            Registrada em {formatLocalDateTime(participation.submittedAt)}. Por sigilo, suas escolhas não são exibidas nem podem ser alteradas.
          </p>
        </div>
      )}

      {!user && isOpen && (
        <div className="rounded-xl border border-brand-500/30 bg-brand-500/10 p-5 text-sm text-brand-200">
          Faça <Link to="/login" className="font-semibold underline">login</Link> ou{' '}
          <Link to="/register" className="font-semibold underline">crie uma conta</Link> para votar nesta categoria.
        </div>
      )}

    {user && isAdmin && isOpen && (
      <div className="rounded-xl border border-zinc-700 bg-zinc-900/80 p-5 text-sm text-zinc-300">
        Você está conectado como <strong>Administrador</strong>. Administradores organizam a premiação e não participam das votações.
      </div>
    )}

      {election.effectiveStatus === 'Published' && (
        <div className="rounded-xl border border-brand-500/30 bg-brand-500/10 p-5 text-sm">
          Os resultados desta eleição já foram publicados.{' '}
          <Link to="/results" className="font-semibold text-brand-400 underline">
            Ver resultados
          </Link>
        </div>
      )}

      {error && (
        <div className="rounded-lg border border-red-500/40 bg-red-500/10 px-4 py-3 text-sm text-red-300">
          {error}
        </div>
      )}

      <div className="grid gap-6 lg:grid-cols-3">
        <div className="space-y-3 lg:col-span-2">
          <h2 className="text-lg font-semibold text-zinc-200">
            Jogos concorrentes ({options.length})
          </h2>
          <div className="grid gap-3 sm:grid-cols-2">
            {options.map((opt) => {
              const rankIdx = selectedIds.indexOf(opt.id);
              const isSelected = rankIdx !== -1;
              return (
                <div
                  key={opt.id}
                  className={`flex items-center justify-between rounded-xl border p-4 transition ${
                    isSelected
                      ? 'border-brand-500 bg-brand-500/10'
                      : 'border-zinc-800 bg-zinc-900/50'
                  }`}
                >
                  <div>
                    <p className="font-medium text-zinc-100">{opt.gameName}</p>
                    <p className="text-xs text-zinc-400">
                      {opt.genreName} · {opt.releaseYear}
                    </p>
                  </div>
                  {canVote && (
                    <button
                      type="button"
                      disabled={isSelected || (election.type === 'Nomination' && selectedIds.length >= requiredCount)}
                      onClick={() => addSelection(opt.id)}
                      className="rounded-lg border border-zinc-700 px-3 py-1.5 text-xs font-medium text-zinc-200 hover:border-brand-500 hover:text-brand-400 disabled:opacity-40 cursor-pointer"
                    >
                      {isSelected
                        ? election.type === 'Final'
                          ? 'Selecionado'
                          : `${rankIdx + 1}º lugar`
                        : <span className="inline-flex items-center gap-1"><Plus className="h-3.5 w-3.5" /> Escolher</span>}
                    </button>
                  )}
                </div>
              );
            })}
          </div>
        </div>

        {canVote && (
          <aside className="h-fit rounded-2xl border border-zinc-800 bg-zinc-900/70 p-5 space-y-4">
            <div>
              <h2 className="text-lg font-semibold text-brand-400">Sua cédula</h2>
              <p className="mt-1 text-xs text-zinc-400">
                {election.type === 'Final'
                  ? 'Escolha 1 jogo campeão.'
                  : `Ordene exatamente ${requiredCount} jogos (1º = 5 pts … 5º = 1 pt).`}
              </p>
            </div>

            {selectedIds.length === 0 ? (
              <p className="text-xs text-zinc-500">Nenhum jogo selecionado ainda.</p>
            ) : (
              <ol className="space-y-2">
                {selectedIds.map((optId, idx) => {
                  const opt = optionMap.get(optId);
                  if (!opt) return null;
                  return (
                    <li
                      key={optId}
                      className="flex items-center justify-between gap-2 rounded-lg border border-zinc-800 bg-zinc-950 px-3 py-2 text-xs"
                    >
                      <span className="truncate">
                        {election.type === 'Nomination' && (
                          <strong className="mr-1.5 text-brand-400">{idx + 1}º</strong>
                        )}
                        {opt.gameName}
                      </span>
                      <div className="flex items-center gap-1 shrink-0">
                        {election.type === 'Nomination' && (
                          <>
                            <button type="button" onClick={() => moveSelection(idx, -1)} className="p-1 text-zinc-400 hover:text-white cursor-pointer" title="Subir">
                              <ArrowUp className="h-3.5 w-3.5" />
                            </button>
                            <button type="button" onClick={() => moveSelection(idx, 1)} className="p-1 text-zinc-400 hover:text-white cursor-pointer" title="Descer">
                              <ArrowDown className="h-3.5 w-3.5" />
                            </button>
                          </>
                        )}
                        <button type="button" onClick={() => removeSelection(optId)} className="p-1 text-red-400 hover:text-red-300 cursor-pointer" title="Remover">
                          <Trash2 className="h-3.5 w-3.5" />
                        </button>
                      </div>
                    </li>
                  );
                })}
              </ol>
            )}

            <button
              type="button"
              disabled={selectedIds.length !== requiredCount || submitting}
              onClick={handleSubmitVote}
              className="flex w-full items-center justify-center gap-2 rounded-lg bg-brand-500 py-2.5 text-sm font-semibold text-zinc-950 hover:bg-brand-400 disabled:opacity-40 cursor-pointer"
            >
              <Lock className="h-4 w-4" />
              {submitting ? 'Registrando...' : 'Confirmar voto definitivo'}
            </button>
          </aside>
        )}
      </div>
    </div>
  );
}
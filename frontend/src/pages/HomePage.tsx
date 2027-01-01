import { Calendar, CheckCircle2, Trophy, Vote } from 'lucide-react';
import { useEffect, useState } from 'react';
import { Link } from 'react-router-dom';
import { formatLocalDateTime, StatusBadge } from '../components/StatusBadge';
import { useAuth } from '../contexts/AuthContext';
import { apiRequest } from '../services/api';
import type { ElectionResponse, ParticipationHistoryItem } from '../types/api';

export function HomePage() {
  const { user, isAdmin } = useAuth();
  const [elections, setElections] = useState<ElectionResponse[]>([]);
  const [votedIds, setVotedIds] = useState<Set<string>>(new Set());
  const [loading, setLoading] = useState(true);

  useEffect(() => {
    Promise.all([
      apiRequest<ElectionResponse[]>('/api/elections'),
      user && !isAdmin
        ? apiRequest<ParticipationHistoryItem[]>('/api/elections/my-participations')
        : Promise.resolve([]),
    ])
      .then(([el, parts]) => {
        setElections(el);
        setVotedIds(new Set(parts.map((p) => p.votingRoundId)));
      })
      .finally(() => setLoading(false));
  }, [user, isAdmin]);

  const openElections = elections.filter((e) => e.effectiveStatus === 'Open');
  const otherElections = elections.filter((e) => e.effectiveStatus !== 'Open');

  return (
    <div className="space-y-10">
      <section className="rounded-2xl border border-brand-500/20 bg-gradient-to-br from-zinc-900 via-zinc-900 to-brand-950/20 p-8">
        <div className="flex items-center gap-2 text-xs font-semibold uppercase tracking-widest text-brand-400">
          <Trophy className="h-4 w-4" /> Premiação Oficial
        </div>
        <h1 className="mt-2 text-3xl font-bold tracking-tight sm:text-4xl">
          Leopoldina <span className="text-brand-400">Game Awards</span>
        </h1>
        <p className="mt-3 max-w-2xl text-sm text-zinc-400">
          Vote nos melhores jogos do ano em duas etapas: primeiro indique seus favoritos em ordem de
          preferência; depois escolha o grande campeão entre os finalistas. Seu voto é definitivo e sigiloso.
        </p>
      </section>

      {loading ? (
        <p className="text-sm text-zinc-400">Carregando eleições...</p>
      ) : (
        <>
          <section className="space-y-4">
            <h2 className="flex items-center gap-2 text-xl font-semibold text-brand-400">
              <Vote className="h-5 w-5" /> Votações abertas agora
            </h2>

            {openElections.length === 0 ? (
              <div className="rounded-xl border border-zinc-800 bg-zinc-900/40 p-6 text-sm text-zinc-400">
                Nenhuma votação aberta neste momento.
              </div>
            ) : (
              <div className="grid gap-4 sm:grid-cols-2 lg:grid-cols-3">
                {openElections.map((el) => (
                  <ElectionCard key={el.id} election={el} hasVoted={votedIds.has(el.id)} />
                ))}
              </div>
            )}
          </section>

          {otherElections.length > 0 && (
            <section className="space-y-4">
              <h2 className="flex items-center gap-2 text-xl font-semibold text-zinc-200">
                <Calendar className="h-5 w-5 text-zinc-400" /> Demais eleições
              </h2>
              <div className="grid gap-4 sm:grid-cols-2 lg:grid-cols-3">
                {otherElections.map((el) => (
                  <ElectionCard key={el.id} election={el} hasVoted={votedIds.has(el.id)} />
                ))}
              </div>
            </section>
          )}
        </>
      )}
    </div>
  );
}

function ElectionCard({ election, hasVoted }: { election: ElectionResponse; hasVoted: boolean }) {
  return (
    <Link
      to={`/elections/${election.id}`}
      className="group flex flex-col justify-between rounded-xl border border-zinc-800 bg-zinc-900/60 p-5 transition hover:border-brand-500/50 hover:bg-zinc-900"
    >
      <div>
        <div className="flex items-center justify-between gap-2">
          <span className="text-xs font-medium text-zinc-400">
            {election.editionYear} · {election.type === 'Nomination' ? 'Indicação' : 'Final'}
          </span>
          <StatusBadge status={election.effectiveStatus} />
        </div>
        <h3 className="mt-2 text-lg font-semibold text-zinc-100 group-hover:text-brand-400">
          {election.categoryName}
        </h3>
        <p className="mt-1 text-xs text-zinc-400">{election.editionName}</p>
      </div>

      <div className="mt-4 space-y-2 border-t border-zinc-800/80 pt-3 text-xs text-zinc-400">
        <div className="flex justify-between">
          <span>Abertura:</span>
          <span className="text-zinc-300">{formatLocalDateTime(election.opensAt)}</span>
        </div>
        <div className="flex justify-between">
          <span>Encerramento:</span>
          <span className="text-zinc-300">{formatLocalDateTime(election.closesAt)}</span>
        </div>
        {hasVoted && (
          <div className="flex items-center gap-1.5 pt-1 font-medium text-emerald-400">
            <CheckCircle2 className="h-3.5 w-3.5" /> Voto registrado
          </div>
        )}
      </div>
    </Link>
  );
}
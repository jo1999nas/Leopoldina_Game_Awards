import type { EffectiveRoundStatus } from '../types/api';

const STATUS_MAP: Record<EffectiveRoundStatus, { label: string; classes: string }> = {
  Scheduled: { label: 'Agendada', classes: 'border-zinc-700 bg-zinc-800/80 text-zinc-300' },
  Open: { label: 'Aberta', classes: 'border-emerald-500/40 bg-emerald-500/15 text-emerald-300' },
  Closed: { label: 'Encerrada', classes: 'border-orange-500/40 bg-orange-500/15 text-orange-300' },  Tallied: { label: 'Apurada', classes: 'border-sky-500/40 bg-sky-500/15 text-sky-300' },
  Published: { label: 'Publicada', classes: 'border-brand-400/50 bg-brand-400/20 text-brand-300' },
  Voided: { label: 'Impugnada', classes: 'border-red-500/40 bg-red-500/15 text-red-300' },
};

export function StatusBadge({ status }: { status: EffectiveRoundStatus }) {
  const cfg = STATUS_MAP[status] ?? STATUS_MAP.Scheduled;
  return (
    <span className={`inline-flex items-center rounded-full border px-2.5 py-0.5 text-xs font-medium ${cfg.classes}`}>
      {cfg.label}
    </span>
  );
}

export function formatLocalDateTime(iso: string | null): string {
  if (!iso) return 'A definir';
  return new Date(iso).toLocaleString('pt-BR', {
    dateStyle: 'short',
    timeStyle: 'short',
  });
}
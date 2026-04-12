import type { AnchorEvent } from '../types';

interface Props {
  events: AnchorEvent[];
}

const typeColors: Record<string, string> = {
  container_detected: 'bg-emerald-900/40 text-emerald-400',
  container_removed: 'bg-neutral-800 text-neutral-400',
  dns_created: 'bg-green-900/40 text-green-400',
  dns_updated: 'bg-green-900/40 text-green-400',
  dns_deleted: 'bg-yellow-900/40 text-yellow-400',
  dns_error: 'bg-red-900/40 text-red-400',
  tunnel_route_added: 'bg-emerald-900/40 text-emerald-400',
  tunnel_route_removed: 'bg-yellow-900/40 text-yellow-400',
  tunnel_error: 'bg-red-900/40 text-red-400',
  host_connected: 'bg-green-900/40 text-green-400',
  host_disconnected: 'bg-red-900/40 text-red-400',
  host_reconnected: 'bg-green-900/40 text-green-400',
  reconciliation_run: 'bg-neutral-800 text-neutral-400',
  reconciliation_fix: 'bg-yellow-900/40 text-yellow-400',
  monitor_created: 'bg-teal-900/40 text-teal-400',
  monitor_exists: 'bg-neutral-800 text-neutral-400',
  monitor_deleted: 'bg-yellow-900/40 text-yellow-400',
  monitor_error: 'bg-red-900/40 text-red-400',
};

export default function EventLog({ events }: Props) {
  if (events.length === 0) {
    return <p className="text-gray-500 text-sm">No events yet.</p>;
  }

  return (
    <div className="space-y-1">
      {events.map((evt, i) => (
        <div
          key={`${evt.timestamp}-${i}`}
          className="flex items-start gap-3 py-2 px-3 rounded text-sm hover:bg-neutral-900/50"
        >
          <span className="text-xs text-gray-500 font-mono whitespace-nowrap min-w-[140px]">
            {new Date(evt.timestamp).toLocaleString()}
          </span>
          <span className={`text-xs px-2 py-0.5 rounded whitespace-nowrap ${typeColors[evt.type] ?? 'bg-neutral-800 text-neutral-400'}`}>
            {evt.type}
          </span>
          {evt.host && (
            <span className="text-xs text-gray-500">[{evt.host}]</span>
          )}
          {evt.service && (
            <span className="text-xs font-mono text-gray-300">{evt.service}</span>
          )}
          <span className={`text-xs ${evt.success ? 'text-gray-300' : 'text-red-400'}`}>
            {evt.message}
          </span>
        </div>
      ))}
    </div>
  );
}

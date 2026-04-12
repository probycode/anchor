import { useEffect, useState } from 'react';
import { getEvents } from '../api/anchor';
import type { AnchorEvent } from '../types';
import EventLog from '../components/EventLog';

const EVENT_TYPES = [
  'container_detected', 'container_removed',
  'dns_created', 'dns_updated', 'dns_deleted', 'dns_error',
  'tunnel_route_added', 'tunnel_route_removed', 'tunnel_error',
  'host_connected', 'host_disconnected', 'host_reconnected',
  'reconciliation_run', 'reconciliation_fix',
  'monitor_created', 'monitor_exists', 'monitor_deleted', 'monitor_error',
];

export default function EventsPage() {
  const [events, setEvents] = useState<AnchorEvent[]>([]);
  const [typeFilter, setTypeFilter] = useState('');
  const [serviceFilter, setServiceFilter] = useState('');

  useEffect(() => {
    const load = () =>
      getEvents({
        type: typeFilter || undefined,
        service: serviceFilter || undefined,
      })
        .then(setEvents)
        .catch(console.error);

    load();
    const interval = setInterval(load, 5000);
    return () => clearInterval(interval);
  }, [typeFilter, serviceFilter]);

  return (
    <div className="space-y-4">
      <div className="flex items-center justify-between">
        <h1 className="text-lg font-bold">Events</h1>
        <div className="flex items-center gap-3">
          <select
            value={typeFilter}
            onChange={e => setTypeFilter(e.target.value)}
            className="bg-[#141416] border border-neutral-700 rounded px-2 py-1 text-xs text-gray-300"
          >
            <option value="">All types</option>
            {EVENT_TYPES.map(t => (
              <option key={t} value={t}>{t}</option>
            ))}
          </select>
          <input
            type="text"
            placeholder="Filter by service..."
            value={serviceFilter}
            onChange={e => setServiceFilter(e.target.value)}
            className="bg-[#141416] border border-neutral-700 rounded px-2 py-1 text-xs text-gray-300 w-40"
          />
        </div>
      </div>

      <div className="bg-[#141416] border border-neutral-800 rounded-lg p-4">
        <EventLog events={events} />
      </div>
    </div>
  );
}

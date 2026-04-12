import { useEffect, useState } from 'react';
import { useParams, Link } from 'react-router-dom';
import { getService, getEvents } from '../api/anchor';
import type { ManagedService, AnchorEvent } from '../types';
import ServiceDetail from '../components/ServiceDetail';
import EventLog from '../components/EventLog';

export default function ServicePage() {
  const { id } = useParams<{ id: string }>();
  const [service, setService] = useState<ManagedService | null>(null);
  const [events, setEvents] = useState<AnchorEvent[]>([]);
  const [error, setError] = useState<string | null>(null);

  useEffect(() => {
    if (!id) return;

    const load = () => {
      getService(id).then(setService).catch(e => setError(e.message));
      getEvents().then(evts => {
        // Filter client-side by service name once we have it
        setEvents(evts);
      }).catch(console.error);
    };

    load();
    const interval = setInterval(load, 5000);
    return () => clearInterval(interval);
  }, [id]);

  // Filter events for this service once loaded
  const serviceEvents = service
    ? events.filter(e => e.service === service.anchorName)
    : [];

  if (error) {
    return (
      <div className="text-center py-12">
        <p className="text-red-400">Service not found</p>
        <Link to="/" className="text-emerald-400 text-sm hover:underline mt-2 block">Back to dashboard</Link>
      </div>
    );
  }

  if (!service) {
    return <p className="text-gray-500">Loading...</p>;
  }

  return (
    <div className="max-w-4xl mx-auto space-y-6">
      <Link to="/" className="text-sm text-gray-400 hover:text-white">&larr; Back</Link>
      <ServiceDetail service={service} />

      <div className="bg-[#141416] border border-neutral-800 rounded-lg p-4">
        <h3 className="text-sm font-semibold text-gray-400 mb-3 uppercase tracking-wider">Recent Events</h3>
        <EventLog events={serviceEvents} />
      </div>
    </div>
  );
}

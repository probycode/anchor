import { useEffect, useState, useCallback } from 'react';
import { getServices, triggerReconcile } from '../api/anchor';
import type { ManagedService } from '../types';
import ServiceCard from '../components/ServiceCard';

export default function Dashboard() {
  const [services, setServices] = useState<ManagedService[]>([]);
  const [loading, setLoading] = useState(true);
  const [search, setSearch] = useState('');
  const [syncing, setSyncing] = useState(false);

  const loadServices = useCallback(() =>
    getServices()
      .then(setServices)
      .catch(console.error)
      .finally(() => setLoading(false)),
  []);

  useEffect(() => {
    loadServices();
    const interval = setInterval(loadServices, 5000);
    return () => clearInterval(interval);
  }, [loadServices]);

  const handleSync = async () => {
    setSyncing(true);
    try {
      await triggerReconcile();
      await loadServices();
    } catch (e) {
      console.error(e);
    } finally {
      setSyncing(false);
    }
  };

  if (loading) {
    return <p className="text-gray-500">Loading services...</p>;
  }

  const filtered = services.filter(s =>
    !search || s.anchorName.toLowerCase().includes(search.toLowerCase())
      || s.domain.toLowerCase().includes(search.toLowerCase())
      || s.host.toLowerCase().includes(search.toLowerCase())
  );

  const external = filtered.filter(s => s.access === 'external');
  const internal = filtered.filter(s => s.access === 'internal');
  const monitorOnly = filtered.filter(s => s.access === 'none');

  return (
    <div className="space-y-8">
      <div className="flex items-center gap-3">
        <input
          type="text"
          placeholder="Search..."
          value={search}
          onChange={e => setSearch(e.target.value)}
          className="bg-[#141416] border border-neutral-700 rounded-lg px-3 py-2 text-sm text-gray-200 placeholder-gray-500 w-64 focus:outline-none focus:border-neutral-600"
        />
        <span className="text-sm text-gray-500">
          {filtered.length} service{filtered.length !== 1 ? 's' : ''}
        </span>
        <button
          onClick={handleSync}
          disabled={syncing}
          className="ml-auto text-sm px-3 py-1.5 rounded-md border border-neutral-700 text-gray-400 hover:text-gray-200 hover:bg-neutral-800 transition-colors disabled:opacity-50 disabled:cursor-not-allowed"
        >
          {syncing ? 'Syncing...' : 'Sync Now'}
        </button>
      </div>

      <ServiceGroup title="External" services={external} />
      <ServiceGroup title="Internal" services={internal} />
      <ServiceGroup title="Unrouted" services={monitorOnly} />

      {services.length === 0 && (
        <div className="text-center py-12 text-gray-500">
          <p className="text-lg">No managed services found</p>
          <p className="text-sm mt-2">
            Add <code className="font-mono text-gray-400">anchor.name</code> and{' '}
            <code className="font-mono text-gray-400">anchor.access</code> labels to your containers
          </p>
        </div>
      )}

    </div>
  );
}

function ServiceGroup({ title, services }: { title: string; services: ManagedService[] }) {
  if (services.length === 0) return null;

  return (
    <div>
      <h2 className="text-sm font-semibold text-gray-400 uppercase tracking-wider mb-3">
        {title}
        <span className="ml-2 text-gray-600">{services.length}</span>
      </h2>
      <div className="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-3 xl:grid-cols-4 gap-3">
        {services.map(s => (
          <ServiceCard key={`${s.host}:${s.containerId}`} service={s} />
        ))}
      </div>
    </div>
  );
}

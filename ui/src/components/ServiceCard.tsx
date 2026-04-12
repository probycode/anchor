import { Link } from 'react-router-dom';
import type { ManagedService } from '../types';
import ServiceIcon from './ServiceIcon';

interface Props {
  service: ManagedService;
}

const stateColors: Record<string, string> = {
  synced: 'bg-green-400',
  pending: 'bg-yellow-400',
  error: 'bg-red-400',
  removing: 'bg-gray-400',
};

export default function ServiceCard({ service }: Props) {
  const isStatic = service.containerStatus === 'static';

  const uptime = service.containerStartedAt
    ? formatUptime(new Date(service.containerStartedAt))
    : null;

  const imageTag = !isStatic && service.containerImage.includes(':')
    ? service.containerImage.split(':').pop()
    : null;

  return (
    <Link
      to={`/services/${encodeURIComponent(service.containerId)}`}
      className="block bg-[#141416] border border-neutral-800 rounded-lg p-4 hover:border-emerald-600 transition-colors"
    >
      <div className="flex items-center justify-between mb-2">
        <div className="flex items-center gap-2">
          <ServiceIcon image={service.containerImage} name={service.anchorName} isStatic={isStatic} className="w-7 h-7" />
          <span className={`w-2 h-2 rounded-full ${stateColors[service.state] ?? 'bg-gray-400'}`} />
          <span className="font-semibold text-sm">{service.anchorName}</span>
        </div>
        <span className={`text-xs px-2 py-0.5 rounded ${isStatic ? 'bg-purple-900/40 text-purple-400' : 'bg-neutral-800 text-neutral-400'}`}>
          {isStatic ? 'static' : service.host}
        </span>
      </div>

      <a
        href={`https://${service.domain}`}
        target="_blank"
        rel="noopener noreferrer"
        onClick={(e) => e.stopPropagation()}
        className="text-xs font-mono text-emerald-400 hover:underline block mb-2"
      >
        {service.domain}
      </a>

      <div className="flex items-center gap-3 text-xs text-gray-500">
        {imageTag && <span className="font-mono">{imageTag}</span>}
        {isStatic && <span className="text-purple-400">device</span>}
        {uptime && <span>{uptime}</span>}
        {service.tunnelRouted && (
          <span className="text-emerald-400">tunneled</span>
        )}
        {Object.keys(service.labels).some(k => k.startsWith('anchor.monitor.')) && (
          <span className="text-teal-400">monitored</span>
        )}
      </div>
    </Link>
  );
}

function formatUptime(startedAt: Date): string {
  const diff = Date.now() - startedAt.getTime();
  const days = Math.floor(diff / 86400000);
  const hours = Math.floor((diff % 86400000) / 3600000);
  const minutes = Math.floor((diff % 3600000) / 60000);

  if (days > 0) return `${days}d ${hours}h`;
  if (hours > 0) return `${hours}h ${minutes}m`;
  return `${minutes}m`;
}

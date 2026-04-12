import type { StatusResponse } from '../types';
import { VERSION } from '../version';

interface Props {
  status: StatusResponse;
}

export default function StatusBar({ status }: Props) {
  const connectedHosts = status.hosts.filter(h => h.connected).length;

  return (
    <footer className="border-t border-neutral-800 px-6 py-2 flex items-center justify-between text-xs text-gray-500 bg-[#050506]">
      <span className="font-mono">Anchor v{VERSION}</span>
      <div className="flex items-center gap-6">
        <span>
          Hosts: <span className="text-gray-200">{connectedHosts}/{status.hosts.length}</span>
        </span>
        <span>
          DNS: <span className={status.dnsErrors > 0 ? 'text-red-400' : 'text-green-400'}>
            {status.dnsSynced}/{status.totalServices} synced
          </span>
        </span>
        <span>
          Tunnel: <span className="text-gray-200">{status.tunnelRoutes} routes</span>
          <span className="text-gray-600 ml-1">({status.tunnelName})</span>
        </span>
      </div>
    </footer>
  );
}

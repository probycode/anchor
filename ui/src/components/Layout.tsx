import { useEffect, useState } from 'react';
import { Link, NavLink, Outlet } from 'react-router-dom';
import { getStatus } from '../api/anchor';
import type { StatusResponse } from '../types';
import StatusBar from './StatusBar';

export default function Layout() {
  const [status, setStatus] = useState<StatusResponse | null>(null);

  useEffect(() => {
    const load = () => getStatus().then(setStatus).catch(console.error);
    load();
    const interval = setInterval(load, 5000);
    return () => clearInterval(interval);
  }, []);

  return (
    <div className="h-screen bg-[#09090b] text-gray-100 flex flex-col">
      <header className="border-b border-neutral-800 bg-[#0e0e10]">
        <div className="px-6 py-3 flex items-center justify-between">
          <div className="flex items-center gap-6">
            <Link to="/" className="flex items-center gap-2 hover:opacity-80">
              <span className="text-2xl">&#9875;</span>
              <span className="text-lg font-bold tracking-tight">Anchor</span>
            </Link>
            <nav className="flex items-center gap-1">
              <NavLink
                to="/"
                end
                className={({ isActive }) =>
                  `text-sm px-3 py-1.5 rounded-md transition-colors ${
                    isActive
                      ? 'bg-neutral-800 text-white'
                      : 'text-gray-400 hover:text-gray-200 hover:bg-neutral-800/50'
                  }`
                }
              >
                Dashboard
              </NavLink>
              <NavLink
                to="/events"
                className={({ isActive }) =>
                  `text-sm px-3 py-1.5 rounded-md transition-colors ${
                    isActive
                      ? 'bg-neutral-800 text-white'
                      : 'text-gray-400 hover:text-gray-200 hover:bg-neutral-800/50'
                  }`
                }
              >
                Events
              </NavLink>
              <NavLink
                to="/settings"
                className={({ isActive }) =>
                  `text-sm px-3 py-1.5 rounded-md transition-colors ${
                    isActive
                      ? 'bg-neutral-800 text-white'
                      : 'text-gray-400 hover:text-gray-200 hover:bg-neutral-800/50'
                  }`
                }
              >
                Settings
              </NavLink>
            </nav>
          </div>
          <div className="flex items-center gap-3">
            {status && (
              <>
                <span className="text-xs text-gray-500 font-mono">{status.baseDomain}</span>
                <div className="flex items-center gap-1.5">
                  {status.hosts.map(h => (
                    <span
                      key={h.name}
                      className={`inline-flex items-center gap-1.5 text-xs px-2.5 py-1 rounded-md ${
                        h.connected ? 'bg-green-900/30 text-green-400' : 'bg-red-900/30 text-red-400'
                      }`}
                    >
                      <span className={`w-1.5 h-1.5 rounded-full ${h.connected ? 'bg-green-400' : 'bg-red-400'}`} />
                      {h.name}
                    </span>
                  ))}
                </div>
              </>
            )}
          </div>
        </div>
      </header>

      <main className="flex-1 overflow-auto px-6 py-6">
        <Outlet />
      </main>

      {status && <StatusBar status={status} />}
    </div>
  );
}

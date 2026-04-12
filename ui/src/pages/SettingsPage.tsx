import { useEffect, useState } from 'react';
import { getServices, getMonitoringNotifications } from '../api/anchor';
import type { ManagedService, KumaNotification } from '../types';
import { resolveIcon, knownIcons } from '../components/ServiceIcon';
import { VERSION } from '../version';
import { getCustomIcons, setCustomIcon, removeCustomIcon } from '../lib/iconMappings';

const SIMPLE_ICONS_POPULAR = [
  'postgresql', 'mysql', 'mongodb', 'redis', 'nginx', 'grafana', 'prometheus',
  'docker', 'portainer', 'jenkins', 'gitlab', 'gitea', 'minio', 'nextcloud',
  'rabbitmq', 'kafka', 'keycloak', 'plex', 'jellyfin', 'homeassistant',
  'pihole', 'cloudflare', 'wireguard', 'tailscale', 'supabase', 'wordpress',
  'ghost', 'traefik', 'caddy', 'vault', 'elasticsearch', 'kibana',
  'sonarr', 'radarr', 'immich', 'syncthing', 'n8n', 'forgejo',
];

interface UnmappedService {
  image: string;
  name: string;
  host: string;
}

export default function SettingsPage() {
  const [unmapped, setUnmapped] = useState<UnmappedService[]>([]);
  const [customIcons, setCustomIconsState] = useState<Record<string, string>>(getCustomIcons());
  const [loading, setLoading] = useState(true);
  const [editingImage, setEditingImage] = useState<string | null>(null);
  const [iconSearch, setIconSearch] = useState('');
  const [customUrl, setCustomUrl] = useState('');
  const [notifications, setNotifications] = useState<KumaNotification[]>([]);
  const [kumaEnabled, setKumaEnabled] = useState(false);

  useEffect(() => {
    getServices()
      .then(services => {
        const custom = getCustomIcons();
        const missing = findUnmappedServices(services, custom);
        setUnmapped(missing);
      })
      .catch(console.error)
      .finally(() => setLoading(false));
  }, []);

  useEffect(() => {
    getMonitoringNotifications()
      .then(res => {
        setKumaEnabled(res.enabled);
        setNotifications(res.notifications);
      })
      .catch(console.error);
  }, []);

  function findUnmappedServices(services: ManagedService[], custom: Record<string, string>): UnmappedService[] {
    const seen = new Set<string>();
    const result: UnmappedService[] = [];

    for (const s of services) {
      if (s.containerStatus === 'static') continue;
      if (seen.has(s.containerImage)) continue;
      seen.add(s.containerImage);

      if (!resolveIcon(s.containerImage, custom)) {
        result.push({ image: s.containerImage, name: s.anchorName, host: s.host });
      }
    }
    return result;
  }

  function handlePickIcon(imageKey: string, slug: string, color: string = '808080') {
    const url = `https://cdn.simpleicons.org/${slug}/${color}`;
    const shortKey = extractImageKey(imageKey);
    setCustomIcon(shortKey, url);
    const updated = getCustomIcons();
    setCustomIconsState(updated);
    setUnmapped(prev => prev.filter(u => u.image !== imageKey));
    setEditingImage(null);
    setIconSearch('');
  }

  function handleCustomUrl(imageKey: string) {
    if (!customUrl.trim()) return;
    const shortKey = extractImageKey(imageKey);
    setCustomIcon(shortKey, customUrl.trim());
    const updated = getCustomIcons();
    setCustomIconsState(updated);
    setUnmapped(prev => prev.filter(u => u.image !== imageKey));
    setEditingImage(null);
    setCustomUrl('');
  }

  function handleRemoveCustom(key: string) {
    removeCustomIcon(key);
    const updated = getCustomIcons();
    setCustomIconsState(updated);
    // Refresh unmapped list
    getServices().then(services => {
      setUnmapped(findUnmappedServices(services, updated));
    });
  }

  function extractImageKey(image: string): string {
    // Extract meaningful part: "ghcr.io/org/myapp:latest" → "myapp"
    const withoutTag = image.split(':')[0];
    const parts = withoutTag.split('/');
    return parts[parts.length - 1].toLowerCase();
  }

  const filteredSlugs = iconSearch
    ? SIMPLE_ICONS_POPULAR.filter(s => s.includes(iconSearch.toLowerCase()))
    : SIMPLE_ICONS_POPULAR;

  return (
    <div className="space-y-8 max-w-4xl mx-auto">
      <div>
        <h1 className="text-xl font-bold mb-1">Settings</h1>
        <p className="text-sm text-gray-500">Configure Anchor dashboard preferences</p>
      </div>

      {/* Unmapped Services */}
      <section>
        <h2 className="text-sm font-semibold text-gray-400 uppercase tracking-wider mb-3">
          Missing Icons
          {unmapped.length > 0 && <span className="ml-2 text-gray-600">{unmapped.length}</span>}
        </h2>

        {loading && <p className="text-gray-500 text-sm">Loading services...</p>}

        {!loading && unmapped.length === 0 && (
          <div className="bg-[#141416] border border-neutral-800 rounded-lg p-4 text-sm text-gray-500">
            All services have icons assigned.
          </div>
        )}

        {unmapped.map(service => (
          <div key={service.image} className="bg-[#141416] border border-neutral-800 rounded-lg p-4 mb-3">
            <div className="flex items-center justify-between mb-2">
              <div className="flex items-center gap-3">
                <span className="w-8 h-8 inline-flex items-center justify-center rounded-sm bg-neutral-800 text-neutral-400 text-sm font-bold shrink-0">
                  {service.name.charAt(0).toUpperCase()}
                </span>
                <div>
                  <span className="font-semibold text-sm">{service.name}</span>
                  <span className="text-xs text-gray-500 font-mono ml-2">{service.image}</span>
                </div>
              </div>
              <button
                onClick={() => {
                  setEditingImage(editingImage === service.image ? null : service.image);
                  setIconSearch('');
                  setCustomUrl('');
                }}
                className="text-xs px-3 py-1.5 rounded-md bg-neutral-800 text-gray-300 hover:bg-neutral-700 transition-colors"
              >
                {editingImage === service.image ? 'Cancel' : 'Assign Icon'}
              </button>
            </div>

            {editingImage === service.image && (
              <div className="mt-3 pt-3 border-t border-neutral-800">
                <div className="mb-3">
                  <input
                    type="text"
                    placeholder="Search icons..."
                    value={iconSearch}
                    onChange={e => setIconSearch(e.target.value)}
                    className="bg-[#0e0e10] border border-neutral-700 rounded-md px-3 py-1.5 text-sm text-gray-200 placeholder-gray-500 w-64 focus:outline-none focus:border-neutral-600"
                  />
                </div>

                <div className="flex flex-wrap gap-2 mb-4">
                  {filteredSlugs.map(slug => (
                    <button
                      key={slug}
                      onClick={() => handlePickIcon(service.image, slug)}
                      className="flex items-center gap-1.5 px-2 py-1 rounded-md bg-neutral-800 hover:bg-neutral-700 transition-colors text-xs"
                      title={slug}
                    >
                      <img
                        src={`https://cdn.simpleicons.org/${slug}/808080`}
                        alt=""
                        className="w-4 h-4"
                        onError={e => { (e.target as HTMLImageElement).style.display = 'none'; }}
                      />
                      <span className="text-gray-300">{slug}</span>
                    </button>
                  ))}
                </div>

                <div className="flex items-center gap-2">
                  <input
                    type="text"
                    placeholder="Or paste a custom icon URL..."
                    value={customUrl}
                    onChange={e => setCustomUrl(e.target.value)}
                    className="bg-[#0e0e10] border border-neutral-700 rounded-md px-3 py-1.5 text-sm text-gray-200 placeholder-gray-500 flex-1 focus:outline-none focus:border-neutral-600"
                  />
                  <button
                    onClick={() => handleCustomUrl(service.image)}
                    disabled={!customUrl.trim()}
                    className="text-xs px-3 py-1.5 rounded-md bg-emerald-600 text-white hover:bg-emerald-500 disabled:opacity-40 disabled:cursor-not-allowed transition-colors"
                  >
                    Save
                  </button>
                </div>

                <p className="text-xs text-gray-600 mt-2">
                  Tip: Search for a Simple Icons slug, or paste any image URL (SVG, PNG, etc.)
                </p>
              </div>
            )}
          </div>
        ))}
      </section>

      {/* Custom Mappings */}
      {Object.keys(customIcons).length > 0 && (
        <section>
          <h2 className="text-sm font-semibold text-gray-400 uppercase tracking-wider mb-3">
            Custom Icon Mappings
          </h2>
          <div className="bg-[#141416] border border-neutral-800 rounded-lg divide-y divide-neutral-800">
            {Object.entries(customIcons).map(([key, url]) => (
              <div key={key} className="flex items-center justify-between px-4 py-3">
                <div className="flex items-center gap-3">
                  <img src={url} alt="" className="w-5 h-5 rounded-sm object-contain" onError={e => { (e.target as HTMLImageElement).style.display = 'none'; }} />
                  <span className="text-sm font-mono text-gray-300">{key}</span>
                  <span className="text-xs text-gray-600 truncate max-w-xs">{url}</span>
                </div>
                <button
                  onClick={() => handleRemoveCustom(key)}
                  className="text-xs px-2 py-1 rounded-md text-red-400 hover:bg-red-900/30 transition-colors"
                >
                  Remove
                </button>
              </div>
            ))}
          </div>
        </section>
      )}

      {/* Uptime Kuma Notifications */}
      {kumaEnabled && (
        <section>
          <h2 className="text-sm font-semibold text-gray-400 uppercase tracking-wider mb-3">
            Uptime Kuma Notifications
          </h2>
          <div className="bg-[#141416] border border-neutral-800 rounded-lg p-4">
            <p className="text-xs text-gray-500 mb-3">
              Use these names or IDs in <code className="text-gray-400">anchor.monitor.notifications</code> labels
            </p>
            {notifications.length === 0 ? (
              <p className="text-xs text-gray-600">No notification channels found in Uptime Kuma.</p>
            ) : (
              <div className="space-y-2">
                {notifications.map(n => (
                  <div key={n.id} className="flex items-center gap-3 text-sm">
                    <span className="font-mono text-emerald-400 min-w-[2rem] text-right">{n.id}</span>
                    <span className="text-gray-200">{n.name}</span>
                    <span className="text-xs px-1.5 py-0.5 rounded bg-neutral-800 text-neutral-400">{n.type}</span>
                  </div>
                ))}
              </div>
            )}
          </div>
        </section>
      )}

      {/* About */}
      <section>
        <h2 className="text-sm font-semibold text-gray-400 uppercase tracking-wider mb-3">
          About
        </h2>
        <div className="bg-[#141416] border border-neutral-800 rounded-lg p-4 text-sm space-y-2">
          <div className="flex justify-between">
            <span className="text-gray-500">Version</span>
            <span className="text-gray-200 font-mono">{VERSION}</span>
          </div>
          <div className="flex justify-between">
            <span className="text-gray-500">Built-in Icons</span>
            <span className="text-gray-200">{Object.keys(knownIcons).length} mappings</span>
          </div>
          <div className="flex justify-between">
            <span className="text-gray-500">Custom Icons</span>
            <span className="text-gray-200">{Object.keys(customIcons).length} mappings</span>
          </div>
          <div className="flex justify-between">
            <span className="text-gray-500">Storage</span>
            <span className="text-gray-200">Browser localStorage</span>
          </div>
        </div>
      </section>
    </div>
  );
}

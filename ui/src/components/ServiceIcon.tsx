import { getCustomIcons } from '../lib/iconMappings';

interface Props {
  image: string;
  name: string;
  isStatic?: boolean;
  className?: string;
}

export const knownIcons: Record<string, string> = {
  // Databases
  postgres: 'https://cdn.simpleicons.org/postgresql/4169E1',
  postgresql: 'https://cdn.simpleicons.org/postgresql/4169E1',
  mysql: 'https://cdn.simpleicons.org/mysql/4479A1',
  mariadb: 'https://cdn.simpleicons.org/mariadb/003545',
  mongo: 'https://cdn.simpleicons.org/mongodb/47A248',
  mongodb: 'https://cdn.simpleicons.org/mongodb/47A248',
  redis: 'https://cdn.simpleicons.org/redis/DC382D',
  valkey: 'https://cdn.simpleicons.org/redis/DC382D',
  elasticsearch: 'https://cdn.simpleicons.org/elasticsearch/005571',
  opensearch: 'https://cdn.simpleicons.org/opensearch/005EB8',
  cassandra: 'https://cdn.simpleicons.org/apachecassandra/1287B1',
  couchdb: 'https://cdn.simpleicons.org/apachecouchdb/E42528',
  influxdb: 'https://cdn.simpleicons.org/influxdb/22ADF6',
  cockroach: 'https://cdn.simpleicons.org/cockroachlabs/6933FF',
  mssql: 'https://cdn.simpleicons.org/microsoftsqlserver/CC2927',
  sqlite: 'https://cdn.simpleicons.org/sqlite/003B57',
  neo4j: 'https://cdn.simpleicons.org/neo4j/4581C3',
  adminer: 'https://cdn.simpleicons.org/adminer/34567C',

  // Reverse proxies & web servers
  nginx: 'https://cdn.simpleicons.org/nginx/009639',
  traefik: 'https://cdn.simpleicons.org/traefikproxy/24A1C1',
  caddy: 'https://cdn.simpleicons.org/caddy/1F88C0',
  haproxy: 'https://cdn.simpleicons.org/haproxy/005BBB',
  apache: 'https://cdn.simpleicons.org/apache/D22128',
  envoy: 'https://cdn.simpleicons.org/envoyproxy/AC6199',

  // Monitoring & observability
  grafana: 'https://cdn.simpleicons.org/grafana/F46800',
  prometheus: 'https://cdn.simpleicons.org/prometheus/E6522C',
  loki: 'https://cdn.simpleicons.org/grafana/F46800',
  kibana: 'https://cdn.simpleicons.org/kibana/005571',
  datadog: 'https://cdn.simpleicons.org/datadog/632CA6',
  'uptime-kuma': 'https://cdn.simpleicons.org/uptimekuma/5CDD8B',
  uptimekuma: 'https://cdn.simpleicons.org/uptimekuma/5CDD8B',
  zabbix: 'https://cdn.simpleicons.org/zabbix/CC0000',
  jaeger: 'https://cdn.simpleicons.org/jaeger/60D0E4',

  // Container & orchestration
  portainer: 'https://cdn.simpleicons.org/portainer/13BEF9',
  docker: 'https://cdn.simpleicons.org/docker/2496ED',
  kubernetes: 'https://cdn.simpleicons.org/kubernetes/326CE5',
  rancher: 'https://cdn.simpleicons.org/rancher/0075A8',
  watchtower: 'https://cdn.simpleicons.org/docker/2496ED',

  // CI/CD & Git
  jenkins: 'https://cdn.simpleicons.org/jenkins/D24939',
  gitea: 'https://cdn.simpleicons.org/gitea/609926',
  gitlab: 'https://cdn.simpleicons.org/gitlab/FC6D26',
  drone: 'https://cdn.simpleicons.org/drone/212121',
  woodpecker: 'https://cdn.simpleicons.org/woodpeckerci/4CAF50',
  'argo-cd': 'https://cdn.simpleicons.org/argo/EF7B4D',
  argocd: 'https://cdn.simpleicons.org/argo/EF7B4D',
  forgejo: 'https://cdn.simpleicons.org/forgejo/FB923C',
  gogs: 'https://cdn.simpleicons.org/gogs/00ACD7',

  // Cloud & storage
  minio: 'https://cdn.simpleicons.org/minio/C72E49',
  nextcloud: 'https://cdn.simpleicons.org/nextcloud/0082C9',
  owncloud: 'https://cdn.simpleicons.org/owncloud/1D2D44',
  seafile: 'https://cdn.simpleicons.org/seafile/F89E1D',

  // Messaging & queues
  rabbitmq: 'https://cdn.simpleicons.org/rabbitmq/FF6600',
  kafka: 'https://cdn.simpleicons.org/apachekafka/231F20',
  nats: 'https://cdn.simpleicons.org/nats/27AAE1',
  mosquitto: 'https://cdn.simpleicons.org/eclipsemosquitto/3C5280',
  emqx: 'https://cdn.simpleicons.org/eclipsemosquitto/3C5280',

  // Auth & security
  keycloak: 'https://cdn.simpleicons.org/keycloak/4D4D4D',
  authelia: 'https://cdn.simpleicons.org/authelia/1A1A2E',
  vaultwarden: 'https://cdn.simpleicons.org/bitwarden/175DDC',
  bitwarden: 'https://cdn.simpleicons.org/bitwarden/175DDC',
  vault: 'https://cdn.simpleicons.org/vault/FFEC6E',

  // Media
  plex: 'https://cdn.simpleicons.org/plex/EBAF00',
  jellyfin: 'https://cdn.simpleicons.org/jellyfin/00A4DC',
  emby: 'https://cdn.simpleicons.org/emby/52B54B',
  sonarr: 'https://cdn.simpleicons.org/sonarr/2196F3',
  radarr: 'https://cdn.simpleicons.org/radarr/FFC230',
  prowlarr: 'https://cdn.simpleicons.org/prowlarr/FFC230',
  lidarr: 'https://cdn.simpleicons.org/lidarr/1DB954',
  bazarr: 'https://cdn.simpleicons.org/bazarr/7B68EE',
  overseerr: 'https://cdn.simpleicons.org/overseerr/5A67D8',
  tautulli: 'https://cdn.simpleicons.org/tautulli/E5A00D',
  transmission: 'https://cdn.simpleicons.org/transmission/FF0000',
  qbittorrent: 'https://cdn.simpleicons.org/qbittorrent/2F67BA',
  deluge: 'https://cdn.simpleicons.org/deluge/336699',

  // Home automation
  homeassistant: 'https://cdn.simpleicons.org/homeassistant/18BCF2',
  'home-assistant': 'https://cdn.simpleicons.org/homeassistant/18BCF2',
  nodered: 'https://cdn.simpleicons.org/nodered/8F0000',
  'node-red': 'https://cdn.simpleicons.org/nodered/8F0000',
  zigbee2mqtt: 'https://cdn.simpleicons.org/zigbee/EB0443',

  // DNS & networking
  pihole: 'https://cdn.simpleicons.org/pihole/96060C',
  adguard: 'https://cdn.simpleicons.org/adguard/68BC71',
  cloudflared: 'https://cdn.simpleicons.org/cloudflare/F38020',
  cloudflare: 'https://cdn.simpleicons.org/cloudflare/F38020',
  wireguard: 'https://cdn.simpleicons.org/wireguard/88171A',
  tailscale: 'https://cdn.simpleicons.org/tailscale/242424',
  unifi: 'https://cdn.simpleicons.org/ubiquiti/0559C9',

  // Backend platforms & runtimes
  supabase: 'https://cdn.simpleicons.org/supabase/3FCF8E',
  appwrite: 'https://cdn.simpleicons.org/appwrite/FD366E',
  strapi: 'https://cdn.simpleicons.org/strapi/4945FF',
  directus: 'https://cdn.simpleicons.org/directus/6644FF',
  hasura: 'https://cdn.simpleicons.org/hasura/1EB4D4',
  firebase: 'https://cdn.simpleicons.org/firebase/FFCA28',
  node: 'https://cdn.simpleicons.org/nodedotjs/5FA04E',
  python: 'https://cdn.simpleicons.org/python/3776AB',
  dotnet: 'https://cdn.simpleicons.org/dotnet/512BD4',
  golang: 'https://cdn.simpleicons.org/go/00ADD8',
  rust: 'https://cdn.simpleicons.org/rust/000000',
  wordpress: 'https://cdn.simpleicons.org/wordpress/21759B',
  ghost: 'https://cdn.simpleicons.org/ghost/15171A',
  n8n: 'https://cdn.simpleicons.org/n8n/EA4B71',

  // Misc
  bookstack: 'https://cdn.simpleicons.org/bookstack/0288D1',
  outline: 'https://cdn.simpleicons.org/outline/000000',
  wikijs: 'https://cdn.simpleicons.org/wikidotjs/1976D2',
  freshrss: 'https://cdn.simpleicons.org/rss/FFA500',
  miniflux: 'https://cdn.simpleicons.org/rss/FFA500',
  actualbudget: 'https://cdn.simpleicons.org/actualbudget/43A047',
  paperless: 'https://cdn.simpleicons.org/paperlessngx/4CAF50',
  immich: 'https://cdn.simpleicons.org/immich/4250EF',
  photoprism: 'https://cdn.simpleicons.org/photoprism/000000',
  homepage: 'https://cdn.simpleicons.org/homepage/3178C6',
  homarr: 'https://cdn.simpleicons.org/homarr/FA5252',
  dashy: 'https://cdn.simpleicons.org/dashy/FB8C00',
  duplicati: 'https://cdn.simpleicons.org/duplicati/2CD1F9',
  restic: 'https://cdn.simpleicons.org/restic/000000',
  syncthing: 'https://cdn.simpleicons.org/syncthing/0891D1',
  changedetection: 'https://cdn.simpleicons.org/keepachangelog/E05735',
  mealie: 'https://cdn.simpleicons.org/mealie/E58325',
  linkwarden: 'https://cdn.simpleicons.org/linkfire/00C9FF',
  vscode: 'https://cdn.simpleicons.org/visualstudiocode/007ACC',
  'code-server': 'https://cdn.simpleicons.org/visualstudiocode/007ACC',
  codeserver: 'https://cdn.simpleicons.org/visualstudiocode/007ACC',
};

/** Strip registry hostname and tag, return only the path for matching.
 *  e.g. "registry.shipwreck.space/org/myapp:latest" → "org/myapp" */
function imageMatchString(image: string): string {
  let s = image.toLowerCase();
  // Strip tag
  const colonIdx = s.lastIndexOf(':');
  if (colonIdx > 0) s = s.substring(0, colonIdx);
  // Strip registry hostname (first segment containing a dot or colon)
  const slashIdx = s.indexOf('/');
  if (slashIdx > 0 && (s.substring(0, slashIdx).includes('.') || s.substring(0, slashIdx).includes(':'))) {
    s = s.substring(slashIdx + 1);
  }
  return s;
}

export function resolveIcon(image: string, customIcons?: Record<string, string>): string | null {
  const matchStr = imageMatchString(image);

  if (customIcons) {
    for (const [key, url] of Object.entries(customIcons)) {
      if (key && matchStr.includes(key)) return url;
    }
  }

  for (const [key, url] of Object.entries(knownIcons)) {
    if (matchStr.includes(key)) return url;
  }

  return null;
}

export default function ServiceIcon({ image, name, isStatic, className = 'w-5 h-5' }: Props) {
  const iconUrl = isStatic ? null : resolveIcon(image, getCustomIcons());

  if (iconUrl) {
    return (
      <img
        src={iconUrl}
        alt=""
        className={`${className} rounded-sm object-contain shrink-0`}
        onError={(e) => {
          const el = e.target as HTMLImageElement;
          el.style.display = 'none';
        }}
      />
    );
  }

  const initial = name.charAt(0).toUpperCase();
  return (
    <span className={`${className} inline-flex items-center justify-center rounded-sm bg-neutral-800 text-neutral-400 text-xs font-bold shrink-0`}>
      {isStatic ? '~' : initial}
    </span>
  );
}

export type ServiceState = 'synced' | 'pending' | 'error' | 'removing';

export interface DnsRecord {
  id: string;
  type: string;
  name: string;
  content: string;
  proxied: boolean;
  ttl: number;
}

export interface ManagedService {
  containerId: string;
  containerName: string;
  host: string;
  anchorName: string;
  domain: string;
  access: 'external' | 'internal' | 'none';
  state: ServiceState;
  dnsRecord: DnsRecord | null;
  tunnelRouted: boolean;
  containerImage: string;
  containerStatus: string;
  containerStartedAt: string | null;
  labels: Record<string, string>;
}

export interface HostStatus {
  name: string;
  connected: boolean;
  containers: number;
}

export interface StatusResponse {
  baseDomain: string;
  hosts: HostStatus[];
  totalServices: number;
  externalServices: number;
  internalServices: number;
  dnsSynced: number;
  dnsErrors: number;
  tunnelRoutes: number;
  tunnelName: string;
}

export interface KumaNotification {
  id: number;
  name: string;
  type: string;
}

export interface MonitoringNotificationsResponse {
  enabled: boolean;
  error?: string;
  notifications: KumaNotification[];
}

export interface AnchorEvent {
  timestamp: string;
  type: string;
  host: string;
  service: string;
  domain?: string;
  message: string;
  success: boolean;
}

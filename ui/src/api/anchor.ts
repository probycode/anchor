import type { StatusResponse, ManagedService, AnchorEvent, MonitoringNotificationsResponse } from '../types';

const BASE = '/api';

async function fetchJson<T>(url: string): Promise<T> {
  const res = await fetch(url);
  if (!res.ok) throw new Error(`API error: ${res.status} ${res.statusText}`);
  return res.json();
}

export async function getStatus(): Promise<StatusResponse> {
  return fetchJson<StatusResponse>(`${BASE}/status`);
}

export async function getServices(host?: string): Promise<ManagedService[]> {
  const params = host ? `?host=${encodeURIComponent(host)}` : '';
  return fetchJson<ManagedService[]>(`${BASE}/services${params}`);
}

export async function getService(id: string): Promise<ManagedService> {
  return fetchJson<ManagedService>(`${BASE}/services/${encodeURIComponent(id)}`);
}

export async function getEvents(params?: {
  host?: string;
  type?: string;
  service?: string;
  limit?: number;
}): Promise<AnchorEvent[]> {
  const searchParams = new URLSearchParams();
  if (params?.host) searchParams.set('host', params.host);
  if (params?.type) searchParams.set('type', params.type);
  if (params?.service) searchParams.set('service', params.service);
  if (params?.limit) searchParams.set('limit', params.limit.toString());
  const qs = searchParams.toString();
  return fetchJson<AnchorEvent[]>(`${BASE}/events${qs ? `?${qs}` : ''}`);
}

export async function getMonitoringNotifications(): Promise<MonitoringNotificationsResponse> {
  return fetchJson<MonitoringNotificationsResponse>(`${BASE}/monitoring/notifications`);
}

export async function triggerReconcile(): Promise<void> {
  const res = await fetch(`${BASE}/reconcile`, { method: 'POST' });
  if (!res.ok) throw new Error(`API error: ${res.status} ${res.statusText}`);
}

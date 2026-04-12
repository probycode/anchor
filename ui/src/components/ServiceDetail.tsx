import type { ManagedService } from '../types';
import ServiceIcon from './ServiceIcon';

interface Props {
  service: ManagedService;
}

const stateLabels: Record<string, { text: string; color: string }> = {
  synced: { text: 'Synced', color: 'text-green-400' },
  pending: { text: 'Pending', color: 'text-yellow-400' },
  error: { text: 'Error', color: 'text-red-400' },
  removing: { text: 'Removing', color: 'text-gray-400' },
};

export default function ServiceDetail({ service }: Props) {
  const stateInfo = stateLabels[service.state] ?? { text: service.state, color: 'text-gray-400' };

  return (
    <div className="space-y-6">
      <div className="flex items-center justify-between">
        <div className="flex items-center gap-3">
          <ServiceIcon
            image={service.containerImage}
            name={service.anchorName}
            isStatic={service.containerStatus === 'static'}
            className="w-8 h-8"
          />
          <div>
          <h1 className="text-2xl font-bold">{service.anchorName}</h1>
          <a
            href={`https://${service.domain}`}
            target="_blank"
            rel="noopener noreferrer"
            className="text-sm font-mono text-emerald-400 hover:underline"
          >
            {service.domain} &#8599;
          </a>
          </div>
        </div>
        <span className={`text-sm font-semibold ${stateInfo.color}`}>{stateInfo.text}</span>
      </div>

      <div className="grid grid-cols-1 md:grid-cols-2 gap-4">
        <Section title={service.containerStatus === 'static' ? 'Device' : 'Host'}>
          {service.containerStatus === 'static' ? (
            <>
              <Row label="Type" value="Static device" />
              <Row label="Name" value={service.containerName} />
            </>
          ) : (
            <>
              <Row label="Docker Host" value={service.host} />
              <Row label="Container" value={service.containerName} mono />
              <Row label="Container ID" value={service.containerId.substring(0, 12)} mono />
              <Row label="Image" value={service.containerImage} mono />
              <Row label="Status" value={service.containerStatus} />
              {service.containerStartedAt && (
                <Row label="Started" value={new Date(service.containerStartedAt).toLocaleString()} />
              )}
            </>
          )}
        </Section>

        <Section title="DNS">
          <Row label="Access" value={service.access} />
          {service.dnsRecord && (
            <>
              <Row label="Record Type" value={service.dnsRecord.type} />
              <Row label="Target" value={service.dnsRecord.content} mono />
              <Row label="Proxied" value={service.dnsRecord.proxied ? 'Yes' : 'No'} />
            </>
          )}
          <Row label="Tunnel Routed" value={service.tunnelRouted ? 'Yes' : 'No'} />
        </Section>
      </div>

      {Object.keys(service.labels).some(k => k.startsWith('anchor.monitor.')) && (
        <Section title="Monitoring">
          <Row label="Type" value={service.labels['anchor.monitor.type'] ?? 'http'} />
          <Row label="URL" value={service.labels['anchor.monitor.url'] ?? `https://${service.domain}`} mono />
          {service.labels['anchor.monitor.interval'] && (
            <Row label="Interval" value={`${service.labels['anchor.monitor.interval']}s`} />
          )}
          {service.labels['anchor.monitor.retries'] && (
            <Row label="Retries" value={service.labels['anchor.monitor.retries']} />
          )}
          {service.labels['anchor.monitor.notifications'] && (
            <Row label="Notifications" value={`IDs: ${service.labels['anchor.monitor.notifications']}`} />
          )}
        </Section>
      )}

      <Section title="Labels">
        <div className="space-y-1">
          {Object.entries(service.labels).map(([key, value]) => (
            <div key={key} className="flex gap-2 text-sm">
              <span className="font-mono text-gray-400">{key}:</span>
              <span className="font-mono text-gray-200">{value}</span>
            </div>
          ))}
        </div>
      </Section>
    </div>
  );
}

function Section({ title, children }: { title: string; children: React.ReactNode }) {
  return (
    <div className="bg-[#141416] border border-neutral-800 rounded-lg p-4">
      <h3 className="text-sm font-semibold text-gray-400 mb-3 uppercase tracking-wider">{title}</h3>
      <div className="space-y-2">{children}</div>
    </div>
  );
}

function Row({ label, value, mono }: { label: string; value: string; mono?: boolean }) {
  return (
    <div className="flex justify-between gap-4 text-sm">
      <span className="text-gray-500 shrink-0">{label}</span>
      <span className={`text-right break-all ${mono ? 'font-mono text-gray-200' : 'text-gray-200'}`}>{value}</span>
    </div>
  );
}

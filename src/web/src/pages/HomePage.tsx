import { useEffect, useState } from 'react';
import { getApiBaseUrl } from '../config/env';

type HealthState =
  | { status: 'loading' }
  | { status: 'ok'; body: string }
  | { status: 'error'; message: string };

export function HomePage() {
  const [health, setHealth] = useState<HealthState>({ status: 'loading' });

  useEffect(() => {
    const base = getApiBaseUrl();
    const controller = new AbortController();
    fetch(`${base}/health`, { signal: controller.signal })
      .then(async (res) => {
        const body = await res.text();
        if (!res.ok) {
          setHealth({ status: 'error', message: `${res.status} ${body}` });
          return;
        }
        setHealth({ status: 'ok', body });
      })
      .catch((err: unknown) => {
        const message = err instanceof Error ? err.message : 'Request failed';
        setHealth({ status: 'error', message });
      });
    return () => controller.abort();
  }, []);

  return (
    <section className="page">
      <h1>Volunteer Broker</h1>
      <p className="lede">
        Connect organisations that need help with volunteers who offer skills and time.
      </p>
      <div className="panel">
        <h2>API health</h2>
        <p className="muted">
          Endpoints use <code>{getApiBaseUrl()}</code> (see{' '}
          <code>.env.development</code>).
        </p>
        {health.status === 'loading' ? <p>Checking /health …</p> : null}
        {health.status === 'ok' ? (
          <p>
            <span className="badge ok">Healthy</span> {health.body}
          </p>
        ) : null}
        {health.status === 'error' ? (
          <p>
            <span className="badge err">Unreachable</span> {health.message}
          </p>
        ) : null}
      </div>
    </section>
  );
}

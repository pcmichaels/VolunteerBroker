/** Base URL for the Volunteer Broker API (no trailing slash). */
export function getApiBaseUrl(): string {
  const raw = import.meta.env.VITE_API_BASE_URL;
  if (typeof raw === 'string' && raw.length > 0) {
    return raw.replace(/\/$/, '');
  }
  return 'http://localhost:5085';
}

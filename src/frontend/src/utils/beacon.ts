export function initCloudflareBeacon(
  token: string | undefined,
  isProd: boolean = import.meta.env.PROD,
): HTMLScriptElement | null {
  if (!isProd || !token) return null;
  const beacon = document.createElement('script');
  beacon.defer = true;
  beacon.src = 'https://static.cloudflareinsights.com/beacon.min.js';
  beacon.dataset.cfBeacon = JSON.stringify({ token });
  document.head.appendChild(beacon);
  return beacon;
}

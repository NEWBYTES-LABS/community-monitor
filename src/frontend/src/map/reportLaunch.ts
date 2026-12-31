export const NEW_REPORT_EVENT = 'community-monitor:new-report';
const NEW_REPORT_KEY = 'community-monitor:new-report';

export function requestNewReport() {
  sessionStorage.setItem(NEW_REPORT_KEY, '1');
  window.dispatchEvent(new Event(NEW_REPORT_EVENT));
}

export function consumeNewReportRequest() {
  if (sessionStorage.getItem(NEW_REPORT_KEY) !== '1') return false;
  sessionStorage.removeItem(NEW_REPORT_KEY);
  return true;
}

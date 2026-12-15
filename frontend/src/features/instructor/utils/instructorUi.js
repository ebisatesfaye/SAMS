export function getLocalTodayDate() {
  return new Date().toLocaleDateString('en-CA');
}

export function statusBadgeStyle(status) {
  if (status === 'Present') {
    return { background: 'var(--success-bg)', color: 'var(--success)' };
  }
  if (status === 'Absent') {
    return { background: 'var(--danger-bg)', color: 'var(--danger)' };
  }
  return { background: 'var(--warning-bg)', color: 'var(--warning)' };
}

export function getRateColor(rate) {
  const num = Number(rate ?? 0);
  if (num >= 75) return '#16a34a';
  if (num >= 50) return '#d97706';
  return '#dc2626';
}

export function getStandingBadge(rate, markedSessions) {
  if (!markedSessions) {
    return { label: 'No Sessions', background: '#f1f5f9', color: '#475569' };
  }
  const num = Number(rate ?? 0);
  if (num >= 75) return { label: 'Good', background: 'var(--success-bg)', color: 'var(--success)' };
  if (num >= 50) return { label: 'Warning', background: 'var(--warning-bg)', color: 'var(--warning)' };
  return { label: 'At Risk', background: 'var(--danger-bg)', color: 'var(--danger)' };
}

export function downloadCsvFile(filename, headers, rows) {
  const escapeCell = (val) => {
    const str = String(val ?? '');
    return /[",\n]/.test(str) ? `"${str.replaceAll('"', '""')}"` : str;
  };
  const csv = [headers.map(escapeCell).join(','), ...rows.map((r) => r.map(escapeCell).join(','))].join('\n');
  const blob = new Blob([csv], { type: 'text/csv;charset=utf-8;' });
  const url = URL.createObjectURL(blob);
  const a = document.createElement('a');
  a.href = url;
  a.download = filename;
  a.click();
  URL.revokeObjectURL(url);
}

import PageHeader from './PageHeader';

export default function ModulePlaceholderPage({
  title,
  subtitle,
  tables = [],
}) {
  return (
    <section style={{ display: 'flex', flexDirection: 'column', gap: '1rem' }}>
      <PageHeader
        title={title}
        subtitle={subtitle}
        action={<span className="badge">Module Ready</span>}
      />
      <div className="card">
        <p style={{ marginTop: 0 }}>
          This module is configured in the SAMS platform and ready for operational workflows.
        </p>
        {tables.length > 0 && (
          <>
            <p style={{ marginBottom: '0.5rem' }}>
              <strong>Managed Records:</strong>
            </p>
            <ul style={{ margin: 0, paddingLeft: '1.25rem', color: 'var(--text-secondary)' }}>
              {tables.map((table) => (
                <li key={table}>{table}</li>
              ))}
            </ul>
          </>
        )}
      </div>
    </section>
  );
}

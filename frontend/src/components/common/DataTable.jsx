export default function DataTable({
  columns,
  rows,
  keyField = 'id',
  emptyMessage = 'No records available.',
  highlightedIds = [],
}) {
  const highlightedSet = new Set(highlightedIds.map(String));

  return (
    <div className="table-wrapper">
      <table className="data-table">
        <thead>
          <tr>
            {columns.map((column) => (
              <th key={column.key}>{column.header}</th>
            ))}
          </tr>
        </thead>
        <tbody>
          {rows.length === 0 ? (
            <tr>
              <td colSpan={columns.length} style={{ textAlign: 'center', color: 'var(--text-secondary)' }}>
                {emptyMessage}
              </td>
            </tr>
          ) : (
            rows.map((row, index) => {
              const rowKey = row[keyField] ?? index;
              const isHighlighted = row[keyField] !== undefined && highlightedSet.has(String(row[keyField]));
              return (
                <tr
                  key={rowKey}
                  data-row-id={row[keyField]}
                  className={isHighlighted ? 'row-highlight' : undefined}
                >
                  {columns.map((column) => (
                    <td key={column.key}>
                      {column.render ? column.render(row) : row[column.key]}
                    </td>
                  ))}
                </tr>
              );
            })
          )}
        </tbody>
      </table>
    </div>
  );
}


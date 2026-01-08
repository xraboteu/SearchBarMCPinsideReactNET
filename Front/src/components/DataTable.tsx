import { UiPlan } from '../types';
import './DataTable.css';

interface DataTableProps {
  plan: UiPlan;
}

export default function DataTable({ plan }: DataTableProps) {
  const columns = plan.view.columns || [];
  const data = plan.data || [];

  if (data.length === 0) {
    return <div className="empty-state">Aucune donnée disponible</div>;
  }

  // Si pas de colonnes définies, utiliser les indices
  const displayColumns = columns.length > 0 
    ? columns 
    : data[0]?.map((_, i) => `Colonne ${i + 1}`) || [];

  return (
    <div className="data-table-container">
      <table className="data-table">
        <thead>
          <tr>
            {displayColumns.map((col, i) => (
              <th key={i}>{col}</th>
            ))}
          </tr>
        </thead>
        <tbody>
          {data.map((row, rowIndex) => (
            <tr key={rowIndex}>
              {row.map((cell, cellIndex) => (
                <td key={cellIndex}>{cell ?? '-'}</td>
              ))}
            </tr>
          ))}
        </tbody>
      </table>
    </div>
  );
}

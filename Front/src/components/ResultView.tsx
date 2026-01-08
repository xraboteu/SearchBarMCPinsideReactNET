import { UiPlan } from '../types';
import DataTable from './DataTable';
import DataChart from './DataChart';
import './ResultView.css';

interface ResultViewProps {
  plan: UiPlan;
}

export default function ResultView({ plan }: ResultViewProps) {
  return (
    <div className="result-view">
      <div className="result-header">
        <h2>{plan.title}</h2>
        <span className="trace-id">Trace: {plan.traceId}</span>
      </div>

      <div className="result-content">
        {plan.kind === 'table' ? (
          <DataTable plan={plan} />
        ) : (
          <DataChart plan={plan} />
        )}
      </div>
    </div>
  );
}

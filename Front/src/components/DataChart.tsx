import { LineChart, Line, XAxis, YAxis, CartesianGrid, Tooltip, Legend, ResponsiveContainer } from 'recharts';
import { UiPlan } from '../types';
import './DataChart.css';

interface DataChartProps {
  plan: UiPlan;
}

export default function DataChart({ plan }: DataChartProps) {
  const xAxis = plan.view.xAxis || '';
  const yAxis = plan.view.yAxis || '';
  const data = plan.data || [];

  if (data.length === 0) {
    return <div className="empty-state">Aucune donnée disponible</div>;
  }

  // Trouver les indices des colonnes
  const columns = plan.view.columns || [];
  const xIndex = columns.indexOf(xAxis);
  const yIndex = columns.indexOf(yAxis);

  // Transformer les données pour Recharts
  const chartData = data.map((row) => {
    const xValue = xIndex >= 0 && row[xIndex] !== null ? row[xIndex] : '';
    const yValue = yIndex >= 0 && row[yIndex] !== null ? Number(row[yIndex]) : 0;
    return {
      [xAxis || 'x']: xValue,
      [yAxis || 'y']: yValue,
    };
  });

  return (
    <div className="data-chart-container">
      <ResponsiveContainer width="100%" height={400}>
        <LineChart data={chartData} margin={{ top: 5, right: 30, left: 20, bottom: 5 }}>
          <CartesianGrid strokeDasharray="3 3" />
          <XAxis 
            dataKey={xAxis || 'x'} 
            label={{ value: xAxis, position: 'insideBottom', offset: -5 }}
          />
          <YAxis 
            label={{ value: yAxis, angle: -90, position: 'insideLeft' }}
          />
          <Tooltip />
          <Legend />
          <Line 
            type="monotone" 
            dataKey={yAxis || 'y'} 
            stroke="#667eea" 
            strokeWidth={2}
            dot={{ r: 4 }}
            activeDot={{ r: 6 }}
          />
        </LineChart>
      </ResponsiveContainer>
    </div>
  );
}

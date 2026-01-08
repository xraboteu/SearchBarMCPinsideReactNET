export interface UiPlan {
  kind: 'table' | 'chart';
  title: string;
  view: ViewSpec;
  data: (string | number | null)[][];
  traceId: string;
}

export interface ViewSpec {
  columns?: string[];
  xAxis?: string;
  yAxis?: string;
}

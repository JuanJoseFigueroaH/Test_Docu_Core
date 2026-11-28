export interface SearchRecordsQuery {
  recordTypeId: string;
  filters?: SearchFilter[] | null;
  sort?: SearchSort | null;
  page?: number;
  pageSize?: number;
}

export interface SearchFilter {
  fieldKey: string;
  operator: string;
  value?: unknown;
  valueTo?: unknown;
}

export interface SearchSort {
  fieldKey: string;
  direction?: string;
}

export type SearchOperator = 'eq' | 'ne' | 'gt' | 'gte' | 'lt' | 'lte' | 'contains' | 'in' | 'between';

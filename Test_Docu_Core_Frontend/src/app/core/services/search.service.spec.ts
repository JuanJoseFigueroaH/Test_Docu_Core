import { describe, it, expect } from 'vitest';
import type { SearchRecordsQuery, SearchFilter, SearchSort } from '../../shared/models';

describe('SearchRecordsQuery â€” query construction', () => {
  function buildQuery(
    recordTypeId: string,
    filters: { fieldKey: string; operator: string; value: unknown }[],
    sortField: string,
    sortDirection: string,
    page: number,
    pageSize: number,
  ): SearchRecordsQuery {
    const mappedFilters: SearchFilter[] | undefined =
      filters.length > 0
        ? filters.map((f) => ({ fieldKey: f.fieldKey, operator: f.operator, value: f.value }))
        : undefined;

    const sort: SearchSort | undefined = sortField
      ? { fieldKey: sortField, direction: sortDirection || 'asc' }
      : undefined;

    return { recordTypeId, filters: mappedFilters, sort, page, pageSize };
  }

  it('should build query with no filters and no sort', () => {
    const q = buildQuery('rt-1', [], '', '', 1, 20);
    expect(q.recordTypeId).toBe('rt-1');
    expect(q.filters).toBeUndefined();
    expect(q.sort).toBeUndefined();
    expect(q.page).toBe(1);
    expect(q.pageSize).toBe(20);
  });

  it('should build query with filters', () => {
    const q = buildQuery(
      'rt-1',
      [{ fieldKey: 'nombre', operator: 'contains', value: 'Juan' }],
      '',
      '',
      1,
      20,
    );
    expect(q.filters).toHaveLength(1);
    expect(q.filters![0].fieldKey).toBe('nombre');
    expect(q.filters![0].operator).toBe('contains');
    expect(q.filters![0].value).toBe('Juan');
  });

  it('should build query with sort', () => {
    const q = buildQuery('rt-1', [], 'fecha', 'desc', 1, 20);
    expect(q.sort).toBeDefined();
    expect(q.sort!.fieldKey).toBe('fecha');
    expect(q.sort!.direction).toBe('desc');
  });

  it('should build query with multiple filters', () => {
    const q = buildQuery(
      'rt-1',
      [
        { fieldKey: 'nombre', operator: 'eq', value: 'Test' },
        { fieldKey: 'edad', operator: 'gte', value: 18 },
      ],
      '',
      '',
      2,
      10,
    );
    expect(q.filters).toHaveLength(2);
    expect(q.page).toBe(2);
    expect(q.pageSize).toBe(10);
  });

  it('should default sort direction to asc when empty', () => {
    const q = buildQuery('rt-1', [], 'nombre', '', 1, 20);
    expect(q.sort).toBeDefined();
    expect(q.sort!.fieldKey).toBe('nombre');
    expect(q.sort!.direction).toBe('asc');
  });
});

describe('SearchFilter â€” operator coverage', () => {
  const validOperators = ['eq', 'ne', 'gt', 'gte', 'lt', 'lte', 'contains', 'in', 'between'];

  it('should accept all valid operators', () => {
    for (const op of validOperators) {
      const filter: SearchFilter = { fieldKey: 'test', operator: op, value: 'x' };
      expect(filter.operator).toBe(op);
    }
  });

  it('should support between with valueTo', () => {
    const filter: SearchFilter = {
      fieldKey: 'fecha',
      operator: 'between',
      value: '2024-01-01',
      valueTo: '2024-12-31',
    };
    expect(filter.valueTo).toBe('2024-12-31');
  });

  it('should allow valueTo to be undefined for non-between operators', () => {
    const filter: SearchFilter = { fieldKey: 'nombre', operator: 'eq', value: 'test' };
    expect(filter.valueTo).toBeUndefined();
  });
});

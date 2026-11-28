import { describe, it, expect } from 'vitest';
import type { FieldDefinitionDto, RecordFieldValueDto } from '../../models';
import type { FieldValueInput } from '../../models';

describe('Field value mapping â€” record create payload', () => {
  function mapFieldValue(
    field: FieldDefinitionDto,
    rawValue: unknown,
  ): FieldValueInput {
    const fv: FieldValueInput = { fieldKey: field.fieldKey };
    switch (field.dataType) {
      case 'Text':
        fv.textValue = rawValue != null && rawValue !== '' ? String(rawValue) : null;
        break;
      case 'Number':
        fv.numberValue = rawValue != null && rawValue !== '' ? Number(rawValue) : null;
        break;
      case 'Date':
        fv.dateValue =
          rawValue instanceof Date
            ? rawValue.toISOString().split('T')[0]
            : rawValue
              ? String(rawValue)
              : null;
        break;
      case 'Boolean':
        fv.textValue = rawValue != null ? String(rawValue) : null;
        break;
      case 'List':
        fv.optionId = rawValue ? String(rawValue) : null;
        break;
    }
    return fv;
  }

  function makeField(key: string, dataType: string): FieldDefinitionDto {
    return {
      id: `f-${key}`,
      fieldKey: key,
      name: key,
      label: key,
      dataType,
      isRequired: false,
      displayOrder: 1,
      defaultValue: null,
      validationPattern: null,
      isDeleted: false,
      options: [],
    };
  }

  it('should map text value', () => {
    const result = mapFieldValue(makeField('nombre', 'Text'), 'Juan');
    expect(result.fieldKey).toBe('nombre');
    expect(result.textValue).toBe('Juan');
  });

  it('should map empty text as null', () => {
    const result = mapFieldValue(makeField('nombre', 'Text'), '');
    expect(result.textValue).toBeNull();
  });

  it('should map number value', () => {
    const result = mapFieldValue(makeField('edad', 'Number'), 25);
    expect(result.numberValue).toBe(25);
  });

  it('should map empty number as null', () => {
    const result = mapFieldValue(makeField('edad', 'Number'), '');
    expect(result.numberValue).toBeNull();
  });

  it('should map Date object to ISO date string', () => {
    const d = new Date('2024-06-15T00:00:00Z');
    const result = mapFieldValue(makeField('fecha', 'Date'), d);
    expect(result.dateValue).toBe('2024-06-15');
  });

  it('should map null date as null', () => {
    const result = mapFieldValue(makeField('fecha', 'Date'), null);
    expect(result.dateValue).toBeNull();
  });

  it('should map boolean true', () => {
    const result = mapFieldValue(makeField('activo', 'Boolean'), true);
    expect(result.textValue).toBe('true');
  });

  it('should map boolean false', () => {
    const result = mapFieldValue(makeField('activo', 'Boolean'), false);
    expect(result.textValue).toBe('false');
  });

  it('should map list option ID', () => {
    const result = mapFieldValue(makeField('depto', 'List'), 'guid-123');
    expect(result.optionId).toBe('guid-123');
  });

  it('should map null list value as null optionId', () => {
    const result = mapFieldValue(makeField('depto', 'List'), null);
    expect(result.optionId).toBeNull();
  });
});

describe('Field value display â€” record detail rendering', () => {
  function displayValue(fv: Partial<RecordFieldValueDto>): string {
    if (fv.optionValue) return fv.optionValue;
    if (fv.textValue != null) return fv.textValue;
    if (fv.numberValue != null) return String(fv.numberValue);
    if (fv.dateValue != null) return new Date(fv.dateValue).toLocaleDateString();
    return 'â€”';
  }

  it('should display option value when present', () => {
    expect(displayValue({ optionValue: 'HR', textValue: null })).toBe('HR');
  });

  it('should display text value', () => {
    expect(displayValue({ textValue: 'Hello' })).toBe('Hello');
  });

  it('should display number value', () => {
    expect(displayValue({ numberValue: 42 })).toBe('42');
  });

  it('should display dash for empty field', () => {
    expect(displayValue({})).toBe('â€”');
  });

  it('should prioritize optionValue over textValue', () => {
    expect(displayValue({ optionValue: 'Selected', textValue: 'raw' })).toBe('Selected');
  });
});

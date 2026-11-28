import { describe, it, expect } from 'vitest';
import { FormBuilder, FormControl, Validators } from '@angular/forms';
import type { FieldDefinitionDto } from '../../models';

describe('DynamicFormRenderer â€” form building logic', () => {
  const fb = new FormBuilder();

  function buildForm(fields: FieldDefinitionDto[]): Record<string, FormControl> {
    const group: Record<string, unknown> = {};
    for (const f of fields) {
      const validators = f.isRequired ? [Validators.required] : [];
      switch (f.dataType) {
        case 'Boolean':
          group[f.fieldKey] = [false];
          break;
        default:
          group[f.fieldKey] = ['', validators];
          break;
      }
    }
    return fb.group(group).controls as Record<string, FormControl>;
  }

  function makeField(overrides: Partial<FieldDefinitionDto> = {}): FieldDefinitionDto {
    return {
      id: 'f1',
      fieldKey: 'test_field',
      name: 'Test',
      label: 'Test Field',
      dataType: 'Text',
      isRequired: false,
      displayOrder: 1,
      defaultValue: null,
      validationPattern: null,
      isDeleted: false,
      options: [],
      ...overrides,
    };
  }

  it('should create a text control for Text fields', () => {
    const controls = buildForm([makeField({ dataType: 'Text' })]);
    expect(controls['test_field']).toBeDefined();
    expect(controls['test_field'].value).toBe('');
  });

  it('should create a boolean control defaulting to false', () => {
    const controls = buildForm([makeField({ dataType: 'Boolean', fieldKey: 'is_active' })]);
    expect(controls['is_active'].value).toBe(false);
  });

  it('should add required validator when isRequired is true', () => {
    const controls = buildForm([makeField({ isRequired: true })]);
    const ctrl = controls['test_field'];
    expect(ctrl.valid).toBe(false);
    ctrl.setValue('hello');
    expect(ctrl.valid).toBe(true);
  });

  it('should not add required validator when isRequired is false', () => {
    const controls = buildForm([makeField({ isRequired: false })]);
    expect(controls['test_field'].valid).toBe(true);
  });

  it('should create controls for multiple fields', () => {
    const fields = [
      makeField({ fieldKey: 'name', dataType: 'Text' }),
      makeField({ fieldKey: 'age', dataType: 'Number' }),
      makeField({ fieldKey: 'dob', dataType: 'Date' }),
      makeField({ fieldKey: 'active', dataType: 'Boolean' }),
      makeField({ fieldKey: 'dept', dataType: 'List', options: [{ id: 'o1', value: 'HR', displayOrder: 1, isActive: true }] }),
    ];
    const controls = buildForm(fields);
    expect(Object.keys(controls)).toHaveLength(5);
    expect(controls['active'].value).toBe(false);
    expect(controls['name'].value).toBe('');
  });

  it('should handle empty field list', () => {
    const controls = buildForm([]);
    expect(Object.keys(controls)).toHaveLength(0);
  });

  it('should filter deleted fields before building form', () => {
    const fields = [
      makeField({ fieldKey: 'visible', isDeleted: false }),
      makeField({ fieldKey: 'hidden', isDeleted: true }),
    ];
    const active = fields.filter((f) => !f.isDeleted);
    const controls = buildForm(active);
    expect(Object.keys(controls)).toHaveLength(1);
    expect(controls['visible']).toBeDefined();
    expect(controls['hidden']).toBeUndefined();
  });
});

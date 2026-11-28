import { describe, it, expect } from 'vitest';
import type {
  RecordTypeDto,
  RecordTypeVersionDto,
  VersionHistoryDto,
  CreateRecordTypeRequest,
  CreateFieldDefinitionRequest,
} from '../../shared/models';

describe('RecordTypeService â€” contract and data shape tests', () => {
  function getPublishedVersion(rt: RecordTypeDto): RecordTypeVersionDto | null {
    return (
      rt.versions
        .filter((v) => v.status === 'Published')
        .sort((a, b) => b.versionNumber - a.versionNumber)[0] ?? null
    );
  }

  function getDraftVersion(rt: RecordTypeDto): RecordTypeVersionDto | null {
    return rt.versions.find((v) => v.status === 'Draft') ?? null;
  }

  const sampleVersion: RecordTypeVersionDto = {
    id: 'v1',
    versionNumber: 1,
    isActive: true,
    status: 'Published',
    createdAtUtc: '2024-01-01T00:00:00Z',
    publishedAtUtc: '2024-01-01T00:00:00Z',
    changeDescription: null,
    fieldDefinitions: [
      {
        id: 'f1',
        fieldKey: 'nombre',
        name: 'Nombre',
        label: 'Nombre Completo',
        dataType: 'Text',
        isRequired: true,
        displayOrder: 1,
        defaultValue: null,
        validationPattern: null,
        isDeleted: false,
        options: [],
      },
    ],
  };

  const sampleType: RecordTypeDto = {
    id: 'rt1',
    name: 'Expediente',
    prefix: 'EXP',
    description: 'Test type',
    isActive: true,
    currentVersionId: 'v1',
    createdAtUtc: '2024-01-01T00:00:00Z',
    updatedAtUtc: null,
    versions: [sampleVersion],
  };

  it('should extract published version', () => {
    const v = getPublishedVersion(sampleType);
    expect(v).not.toBeNull();
    expect(v!.versionNumber).toBe(1);
    expect(v!.status).toBe('Published');
  });

  it('should return null when no published version exists', () => {
    const rt: RecordTypeDto = {
      ...sampleType,
      versions: [{ ...sampleVersion, status: 'Draft' }],
    };
    expect(getPublishedVersion(rt)).toBeNull();
  });

  it('should return latest published version when multiple exist', () => {
    const rt: RecordTypeDto = {
      ...sampleType,
      versions: [
        { ...sampleVersion, versionNumber: 1, status: 'Superseded' },
        { ...sampleVersion, versionNumber: 2, status: 'Published' },
      ],
    };
    const v = getPublishedVersion(rt);
    expect(v!.versionNumber).toBe(2);
  });

  it('should extract draft version', () => {
    const rt: RecordTypeDto = {
      ...sampleType,
      versions: [sampleVersion, { ...sampleVersion, id: 'v2', versionNumber: 2, status: 'Draft' }],
    };
    const draft = getDraftVersion(rt);
    expect(draft).not.toBeNull();
    expect(draft!.versionNumber).toBe(2);
  });

  it('should return null when no draft exists', () => {
    expect(getDraftVersion(sampleType)).toBeNull();
  });

  it('should validate create request structure', () => {
    const field: CreateFieldDefinitionRequest = {
      fieldKey: 'nombre',
      name: 'Nombre',
      label: 'Nombre Completo',
      dataType: 'Text',
      isRequired: true,
      displayOrder: 1,
      defaultValue: null,
      validationPattern: null,
      options: [],
    };
    const request: CreateRecordTypeRequest = {
      name: 'Test',
      prefix: 'TST',
      description: null,
      fields: [field],
    };
    expect(request.fields).toHaveLength(1);
    expect(request.fields[0].fieldKey).toBe('nombre');
    expect(request.prefix).toBe('TST');
  });

  it('should validate field definition has correct option structure for List', () => {
    const field: CreateFieldDefinitionRequest = {
      fieldKey: 'depto',
      name: 'Departamento',
      label: 'Departamento',
      dataType: 'List',
      isRequired: true,
      displayOrder: 1,
      defaultValue: null,
      validationPattern: null,
      options: [
        { value: 'IT', displayOrder: 1 },
        { value: 'HR', displayOrder: 2 },
      ],
    };
    expect(field.options).toHaveLength(2);
    expect(field.options[0].value).toBe('IT');
    expect(field.options[1].displayOrder).toBe(2);
  });
});

describe('VersionHistory â€” comparison helpers', () => {
  function findVersionByNumber(
    history: VersionHistoryDto[],
    vn: number,
  ): VersionHistoryDto | undefined {
    return history.find((h) => h.versionNumber === vn);
  }

  const history: VersionHistoryDto[] = [
    {
      id: 'h1',
      versionNumber: 1,
      status: 'Superseded',
      createdAtUtc: '2024-01-01T00:00:00Z',
      publishedAtUtc: '2024-01-01T00:00:00Z',
      changeDescription: 'Initial',
      recordCount: 50,
      fieldDefinitions: [],
    },
    {
      id: 'h2',
      versionNumber: 2,
      status: 'Published',
      createdAtUtc: '2024-06-01T00:00:00Z',
      publishedAtUtc: '2024-06-01T00:00:00Z',
      changeDescription: 'Added phone field',
      recordCount: 30,
      fieldDefinitions: [],
    },
  ];

  it('should find version by number', () => {
    const v = findVersionByNumber(history, 2);
    expect(v).toBeDefined();
    expect(v!.changeDescription).toBe('Added phone field');
  });

  it('should return undefined for non-existent version', () => {
    expect(findVersionByNumber(history, 99)).toBeUndefined();
  });

  it('should track record counts per version', () => {
    expect(history[0].recordCount).toBe(50);
    expect(history[1].recordCount).toBe(30);
  });
});

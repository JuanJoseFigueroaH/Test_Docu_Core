import { describe, it, expect } from 'vitest';

describe('Role guard logic', () => {
  function hasRole(currentRole: string | null, ...allowedRoles: string[]): boolean {
    return currentRole !== null && allowedRoles.includes(currentRole);
  }

  it('should allow Admin when Admin is required', () => {
    expect(hasRole('Admin', 'Admin')).toBe(true);
  });

  it('should allow Editor when Admin or Editor is required', () => {
    expect(hasRole('Editor', 'Admin', 'Editor')).toBe(true);
  });

  it('should deny Reader when Admin is required', () => {
    expect(hasRole('Reader', 'Admin')).toBe(false);
  });

  it('should deny null role', () => {
    expect(hasRole(null, 'Admin')).toBe(false);
  });

  it('should allow any matching role from multiple', () => {
    expect(hasRole('Reader', 'Admin', 'Editor', 'Reader')).toBe(true);
  });
});

describe('Unsaved changes guard logic', () => {
  interface HasUnsavedChanges {
    hasUnsavedChanges(): boolean;
  }

  function canDeactivate(component: HasUnsavedChanges): boolean {
    return !component.hasUnsavedChanges();
  }

  it('should allow deactivation when no unsaved changes', () => {
    const comp = { hasUnsavedChanges: () => false };
    expect(canDeactivate(comp)).toBe(true);
  });

  it('should block deactivation when unsaved changes exist', () => {
    const comp = { hasUnsavedChanges: () => true };
    expect(canDeactivate(comp)).toBe(false);
  });
});

describe('Document upload validation', () => {
  const MAX_PDF_SIZE = 20 * 1024 * 1024;

  function validateUpload(fileName: string, fileSize: number): string | null {
    if (!fileName.toLowerCase().endsWith('.pdf')) {
      return 'Solo se permiten archivos PDF.';
    }
    if (fileSize > MAX_PDF_SIZE) {
      return `El archivo excede el Tamaño máximo de 20 MiB.`;
    }
    return null;
  }

  it('should accept valid PDF under size limit', () => {
    expect(validateUpload('document.pdf', 1024)).toBeNull();
  });

  it('should reject non-PDF file', () => {
    expect(validateUpload('image.png', 1024)).toBe('Solo se permiten archivos PDF.');
  });

  it('should reject PDF exceeding 20 MiB', () => {
    expect(validateUpload('large.pdf', 21 * 1024 * 1024)).toContain('excede');
  });

  it('should accept PDF exactly at 20 MiB', () => {
    expect(validateUpload('exact.pdf', MAX_PDF_SIZE)).toBeNull();
  });

  it('should be case-insensitive for extension', () => {
    expect(validateUpload('DOC.PDF', 500)).toBeNull();
  });

  it('should reject .pdf.exe disguised file', () => {
    expect(validateUpload('malware.pdf.exe', 500)).toBe('Solo se permiten archivos PDF.');
  });
});

describe('Record type client-side filtering', () => {
  interface TypeSummary {
    name: string;
    prefix: string;
  }

  function filterTypes(types: TypeSummary[], term: string): TypeSummary[] {
    const lower = term.toLowerCase();
    if (!lower) return types;
    return types.filter(
      (t) => t.name.toLowerCase().includes(lower) || t.prefix.toLowerCase().includes(lower),
    );
  }

  const types: TypeSummary[] = [
    { name: 'Expediente Personal', prefix: 'EXP' },
    { name: 'Contrato', prefix: 'CTR' },
    { name: 'Factura', prefix: 'FAC' },
  ];

  it('should return all types for empty search', () => {
    expect(filterTypes(types, '')).toHaveLength(3);
  });

  it('should filter by name', () => {
    expect(filterTypes(types, 'contrato')).toHaveLength(1);
    expect(filterTypes(types, 'contrato')[0].prefix).toBe('CTR');
  });

  it('should filter by prefix', () => {
    expect(filterTypes(types, 'fac')).toHaveLength(1);
    expect(filterTypes(types, 'fac')[0].name).toBe('Factura');
  });

  it('should be case-insensitive', () => {
    expect(filterTypes(types, 'EXP')).toHaveLength(1);
  });

  it('should return empty for no match', () => {
    expect(filterTypes(types, 'xyz')).toHaveLength(0);
  });
});

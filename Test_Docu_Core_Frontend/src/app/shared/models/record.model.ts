export interface RecordDto {
  id: string;
  code: string;
  sequenceNumber: number;
  title: string;
  status: string;
  recordType: RecordTypeInfoDto;
  version: RecordVersionInfoDto;
  createdAtUtc: string;
  updatedAtUtc: string | null;
  fieldValues: RecordFieldValueDto[];
  documents: RecordDocumentDto[];
}

export interface RecordSummaryDto {
  id: string;
  code: string;
  sequenceNumber: number;
  title: string;
  status: string;
  recordTypeName: string;
  prefix: string;
  createdAtUtc: string;
}

export interface RecordTypeInfoDto {
  id: string;
  name: string;
  prefix: string;
}

export interface RecordVersionInfoDto {
  id: string;
  versionNumber: number;
}

export interface RecordFieldValueDto {
  fieldDefinitionId: string;
  fieldKey: string;
  fieldLabel: string;
  dataType: string;
  textValue: string | null;
  numberValue: number | null;
  dateValue: string | null;
  optionId: string | null;
  optionValue: string | null;
}

export interface RecordDocumentDto {
  id: string;
  recordId: string;
  fileName: string;
  contentType: string;
  fileSizeBytes: number;
  sha256Hash: string | null;
  status: string;
  storageStatus: string;
  description: string | null;
  createdAtUtc: string;
}

export interface CreateRecordRequest {
  recordTypeId: string;
  title: string;
  fieldValues: FieldValueInput[];
  idempotencyKey?: string | null;
}

export interface FieldValueInput {
  fieldKey: string;
  textValue?: string | null;
  numberValue?: number | null;
  dateValue?: string | null;
  optionId?: string | null;
}

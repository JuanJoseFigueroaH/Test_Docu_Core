export interface RecordTypeDto {
  id: string;
  name: string;
  prefix: string;
  description: string | null;
  isActive: boolean;
  currentVersionId: string | null;
  createdAtUtc: string;
  updatedAtUtc: string | null;
  versions: RecordTypeVersionDto[];
}

export type RecordTypeDetailDto = RecordTypeDto;

export interface RecordTypeVersionDto {
  id: string;
  versionNumber: number;
  isActive: boolean;
  status: string;
  createdAtUtc: string;
  publishedAtUtc: string | null;
  changeDescription: string | null;
  fieldDefinitions: FieldDefinitionDto[];
}

export interface FieldDefinitionDto {
  id: string;
  fieldKey: string;
  name: string;
  label: string;
  dataType: string;
  isRequired: boolean;
  displayOrder: number;
  defaultValue: string | null;
  validationPattern: string | null;
  isDeleted: boolean;
  options: FieldOptionDto[];
}

export interface FieldOptionDto {
  id: string;
  value: string;
  displayOrder: number;
  isActive: boolean;
}

export interface CreateRecordTypeRequest {
  name: string;
  prefix: string;
  description: string | null;
  fields: CreateFieldDefinitionRequest[];
}

export interface CreateFieldDefinitionRequest {
  fieldKey: string;
  name: string;
  label: string;
  dataType: string;
  isRequired: boolean;
  displayOrder: number;
  defaultValue: string | null;
  validationPattern: string | null;
  options: CreateFieldOptionRequest[];
}

export interface CreateFieldOptionRequest {
  value: string;
  displayOrder: number;
}

export interface CreateRecordTypeVersionRequest {
  fields: CreateFieldDefinitionRequest[];
  changeDescription: string | null;
}

export interface VersionHistoryDto {
  id: string;
  versionNumber: number;
  status: string;
  createdAtUtc: string;
  publishedAtUtc: string | null;
  changeDescription: string | null;
  recordCount: number;
  fieldDefinitions: FieldDefinitionDto[];
}

export interface VersionComparisonDto {
  fromVersion: number;
  toVersion: number;
  hasBreakingChanges: boolean;
  changes: VersionChangeDto[];
  impact: VersionImpactSummaryDto;
}

export interface VersionChangeDto {
  fieldKey: string;
  changeType: string;
  isBreaking: boolean;
  description: string;
  fromValue: string | null;
  toValue: string | null;
}

export interface VersionImpactSummaryDto {
  totalRecordsOnCurrentVersion: number;
  totalRecordsAcrossAllVersions: number;
  versionsWithRecords: number;
  recommendation: string;
}

export interface VersionPreviewDto {
  comparison: VersionComparisonDto;
  impact: VersionImpactSummaryDto;
  affectedVersions: VersionHistoryDto[];
}

export interface PublishVersionResultDto {
  recordTypeId: string;
  publishedVersionNumber: number;
  supersededVersionNumber: number | null;
  publishedAtUtc: string;
  version: RecordTypeVersionDto;
}

export type FieldType = 'Text' | 'Number' | 'Date' | 'Boolean' | 'List';
export type VersionStatus = 'Draft' | 'Published' | 'Superseded';

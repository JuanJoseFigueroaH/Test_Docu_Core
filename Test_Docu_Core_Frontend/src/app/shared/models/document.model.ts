export interface DocumentDto {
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

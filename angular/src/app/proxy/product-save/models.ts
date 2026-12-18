
export interface SaveAndAddProductInputDto {
  barcode: string;
  quantity?: number | null;
  unit?: string | null;
  expirationDate?: string | null;
}

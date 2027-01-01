import { PaymentType } from '../../api/generated/client';

/** Reads the values of `SortingFields` from a form. */
export function readSorting(getValue: (field: string) => string) {
  return {
    shopName: getValue('shopName') || undefined,
    type: PaymentType[getValue('type') as keyof typeof PaymentType],
    // Only spending has this field, so it is undefined for the other types.
    categoryId: getValue('category') || undefined,
  };
}

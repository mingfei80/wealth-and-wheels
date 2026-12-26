const LOCALE = 'en-GB';

const dateFormat = new Intl.DateTimeFormat(LOCALE, { dateStyle: 'medium', timeZone: 'UTC' });
const quantityFormat = new Intl.NumberFormat(LOCALE, { maximumFractionDigits: 10 });

/** "2025-01-02" becomes "2 Jan 2025". */
export function formatDate(date: string): string {
  return dateFormat.format(new Date(date));
}

export function formatQuantity(quantity: number): string {
  return quantityFormat.format(quantity);
}

/** Rounded to pence or cents. */
export function formatMoney(amount: number, currency: string): string {
  return new Intl.NumberFormat(LOCALE, { style: 'currency', currency }).format(amount);
}

/** Share prices can be small fractions, so they keep all their decimals. */
export function formatPrice(price: number, currency: string): string {
  return new Intl.NumberFormat(LOCALE, {
    style: 'currency',
    currency,
    maximumFractionDigits: 10,
  }).format(price);
}

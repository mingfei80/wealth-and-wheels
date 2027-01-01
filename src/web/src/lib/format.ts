const LOCALE = 'en-GB';

const dateFormat = new Intl.DateTimeFormat(LOCALE, { dateStyle: 'medium', timeZone: 'UTC' });
const monthFormat = new Intl.DateTimeFormat(LOCALE, { month: 'long', timeZone: 'UTC' });
const quantityFormat = new Intl.NumberFormat(LOCALE, { maximumFractionDigits: 10 });
const partFormat = new Intl.NumberFormat(LOCALE, { maximumFractionDigits: 4 });
const poundsFormat = new Intl.NumberFormat(LOCALE, { maximumFractionDigits: 0 });
const percentFormat = new Intl.NumberFormat(LOCALE, {
  minimumFractionDigits: 1,
  maximumFractionDigits: 1,
  signDisplay: 'exceptZero',
});

/** "January" to "December". */
export const MONTH_NAMES = Array.from({ length: 12 }, (_, index) =>
  monthFormat.format(Date.UTC(2000, index)),
);

/** "2025-01-02" becomes "2 Jan 2025". */
export function formatDate(date: string): string {
  return dateFormat.format(new Date(date));
}

export function formatQuantity(quantity: number): string {
  return quantityFormat.format(quantity);
}

/** "1 day" or "5 days". */
export function formatCount(count: number, unit: string): string {
  return `${formatQuantity(count)} ${unit}${count === 1 ? '' : 's'}`;
}

/** "5 shares". For a part of them "1.6667 of 5 shares", because the part can have endless decimals. */
export function formatShares(quantity: number, fullQuantity = quantity): string {
  const part = quantity === fullQuantity ? '' : `${partFormat.format(quantity)} of `;
  return part + formatCount(fullQuantity, 'share');
}

/** "A · B". Leaves out the parts that are empty or false. */
export function joinTexts(...texts: (string | false)[]): string {
  return texts.filter(Boolean).join(' · ');
}

/** Rounded to pence or cents. Empty when there is no amount. */
export function formatMoney(amount: number | null | undefined, currency = 'GBP'): string {
  return amount == null
    ? ''
    : new Intl.NumberFormat(LOCALE, { style: 'currency', currency }).format(amount);
}

/** Whole pounds without the sign, for a wide table. Empty for zero. */
export function formatPounds(amount: number | undefined): string {
  return amount ? poundsFormat.format(amount) : '';
}

/** With a plus or minus sign: "+£12.50". */
export function formatProfit(amount: number, currency: string): string {
  return new Intl.NumberFormat(LOCALE, {
    style: 'currency',
    currency,
    signDisplay: 'exceptZero',
  }).format(amount);
}

/** 12.34 becomes "+12.3%". Empty when there is no percent, because nothing was paid. */
export function formatPercent(percent: number | null | undefined): string {
  return percent == null ? '' : `${percentFormat.format(percent)}%`;
}

/** Share prices can be small fractions, so they keep all their decimals. */
export function formatPrice(price: number, currency: string): string {
  return new Intl.NumberFormat(LOCALE, {
    style: 'currency',
    currency,
    maximumFractionDigits: 10,
  }).format(price);
}

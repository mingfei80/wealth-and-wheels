/** The day of a moment on this computer, in the API's format: "2025-01-02". */
export function toIsoDate(moment: Date): string {
  const localTime = moment.getTime() - moment.getTimezoneOffset() * 60_000;
  return new Date(localTime).toISOString().slice(0, 10);
}

/** "2025-01-31" becomes "2025-02-01". */
export function getNextDay(date: string): string {
  const nextDay = new Date(date);
  nextDay.setUTCDate(nextDay.getUTCDate() + 1);
  return nextDay.toISOString().slice(0, 10);
}

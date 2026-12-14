const pounds = new Intl.NumberFormat("en-GB", { style: "currency", currency: "GBP" });
const roundPounds = new Intl.NumberFormat("en-GB", { style: "currency", currency: "GBP", notation: "compact", maximumFractionDigits: 1 });
const whole = new Intl.NumberFormat("en-GB");

const dateStyle = (options) => new Intl.DateTimeFormat("en-GB", { ...options, timeZone: "UTC" });
const monthAndYear = dateStyle({ month: "long", year: "numeric" });
const shortMonth = dateStyle({ month: "short" });
const shortDay = dateStyle({ day: "numeric", month: "short", year: "numeric" });

const asDate = (isoDate) => new Date(`${isoDate}T00:00:00Z`);
const withMinusSign = (text) => text.replace("-", "−");

export const money = (amount) => withMinusSign(pounds.format(amount));
export const shortMoney = (amount) => withMinusSign(roundPounds.format(amount));
export const signedMoney = (amount) => (amount > 0 ? `+${money(amount)}` : money(amount));
export const inCurrency = (amount, currency) =>
  withMinusSign(new Intl.NumberFormat("en-GB", { style: "currency", currency }).format(amount));
export const count = (number) => whole.format(number);
export const monthName = (isoDate) => monthAndYear.format(asDate(isoDate));
export const monthLabel = (isoDate) => shortMonth.format(asDate(isoDate));
export const day = (isoDate) => shortDay.format(asDate(isoDate));

const smallNumbers = ["Nothing", "One", "Two", "Three", "Four", "Five", "Six", "Seven", "Eight", "Nine"];
export const numberWord = (number) => smallNumbers[number] ?? count(number);
export const plural = (number, one, many) => (number === 1 ? one : many);

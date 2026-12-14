import { find, make } from "./element.js";
import { money, monthName } from "./words.js";

const columns = [
  ["Opening cash", "opening"],
  ["Income", "income"],
  ["Spending", "spending"],
  ["Closing cash", "closing"],
];

export function fillMonthsTable(months) {
  const headings = ["Month", ...columns.map(([name]) => name)].map((text) => make("th", { scope: "col", text }));
  const rows = months.map((month) => make("tr", {},
    make("th", { scope: "row", text: monthName(month.month) }),
    ...columns.map(([, figure]) => make("td", { text: money(month.cash.total[figure]) }))));
  find("#months-table").replaceChildren(make("thead", {}, make("tr", {}, ...headings)), make("tbody", {}, ...rows));
}

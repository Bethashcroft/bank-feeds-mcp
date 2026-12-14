import { find, listItems, make } from "./element.js";
import { money, monthName, numberWord, plural } from "./words.js";
import { fillSum } from "./sum.js";

const titles = {
  "cash falling": "Cash is falling",
  "late payment": "A payment is late",
  "new large supplier": "A new large supplier",
};

export function showMonth(month, showPayments) {
  const signals = month.signals.signals;
  const cash = month.cash.total;
  find("#month-title").textContent = heading(signals.length, monthName(month.month));
  fillSum(find("#month-sum"), [
    ["", "Opening cash", money(cash.opening)],
    ["+", "Income", money(cash.income)],
    ["−", "Spending", money(cash.spending)],
    ["=", "Closing cash", money(cash.closing)],
  ]);
  find("#signals").replaceChildren(...signals.map((signal) => signalItem(signal, showPayments)));
  showNotes(month.signals.warnings);
}

const heading = (number, month) =>
  number === 0 ? `Nothing flagged in ${month}` : `${numberWord(number)} ${plural(number, "thing", "things")} worth a closer look in ${month}`;

function signalItem(signal, showPayments) {
  const button = signal.counterparty
    ? make("button", { type: "button", text: "See all their payments", "aria-label": `See all their payments: ${signal.counterparty}` })
    : make("button", { type: "button", text: "See this month’s payments" });
  button.addEventListener("click", () => showPayments(signal.counterparty));
  return make("li", {},
    make("h3", { text: titles[signal.kind] ?? signal.kind }),
    make("p", { text: signal.summary }),
    button);
}

function showNotes(notes) {
  const section = find("#month-notes");
  section.hidden = notes.length === 0;
  section.querySelector("ul").replaceChildren(...listItems(notes));
}

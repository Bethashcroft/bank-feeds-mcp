import { find, listItems, make } from "./element.js";
import { count, day, inCurrency, monthName, plural, signedMoney } from "./words.js";

const SHOWN_AT_FIRST = 10;

export function listPayments(months) {
  const form = find("#filters");
  const name = find("#name");
  let month = months.at(-1);
  let showsAll = false;

  const everyMonth = () => form.elements.scope.value === "year";
  const draw = () => fill(everyMonth() ? months : [month], name.value.trim(), showsAll);
  const startAgain = () => { showsAll = false; draw(); };
  const search = (text, scope) => {
    name.value = text;
    form.elements.scope.value = scope;
    startAgain();
  };

  form.addEventListener("input", startAgain);
  form.addEventListener("submit", (event) => event.preventDefault());
  find("#show-all").addEventListener("click", () => {
    showsAll = true;
    draw();
    find("#payments").rows[SHOWN_AT_FIRST]?.focus();
  });

  return {
    choose(chosen) {
      month = chosen;
      find("#this-month").textContent = monthName(chosen.month);
      search("", "month");
    },
    showOnly(counterparty) {
      search(counterparty ?? "", counterparty ? "year" : "month");
      const title = find("#payments-title");
      title.focus({ preventScroll: true });
      title.scrollIntoView();
    },
  };
}

function fill(months, text, showsAll) {
  const answers = months.map((month) => month.transactions).filter((answer) => answer !== null);
  const found = inOrder(answers).filter((payment) => mentions(payment, text));
  const shown = showsAll ? found : found.slice(0, SHOWN_AT_FIRST);
  find("#payments").replaceChildren(...shown.map(paymentRow));
  find("#payments-found").textContent = describe(found.length, text, months.length > 1, answers.some(isCutShort));
  find("#payments-notes").replaceChildren(...listItems([...new Set(answers.flatMap((answer) => answer.warnings))]));
  const button = find("#show-all");
  button.hidden = shown.length === found.length;
  button.textContent = `Show all ${count(found.length)}`;
}

const isTransfer = (payment) => payment.kind === "internal transfer";

function inOrder(answers) {
  const payments = answers.flatMap((answer) => answer.transactions);
  if (answers.length > 1) return payments.sort((one, other) => other.date.localeCompare(one.date));
  return payments.sort((one, other) => isTransfer(one) - isTransfer(other));
}

const isCutShort = (answer) => answer.found > answer.transactions.length;

const mentions = ({ name, description }, text) =>
  [name, description].some((words) => words.toLowerCase().includes(text.toLowerCase()));

function describe(found, text, isWholeYear, someAreCutShort) {
  const caution = someAreCutShort ? "Only the biggest payments of each month are listed. " : "";
  const about = text ? ` matching “${text}”` : "";
  if (found === 0) return `${caution}No payments${about}.`;
  const order = isWholeYear ? "newest first" : "biggest first, with transfers between the bakery’s own accounts last";
  return `${caution}${count(found)} ${plural(found, "payment", "payments")}${about}, ${order}.`;
}

function paymentRow(payment) {
  const amount = make("td", { className: `amount ${isTransfer(payment) ? "transfer" : payment.kind}`, text: signedMoney(payment.amountInPounds) });
  if (payment.currency !== "GBP") amount.append(make("small", { text: inCurrency(payment.amount, payment.currency) }));
  if (isTransfer(payment)) amount.append(make("small", { text: "between own accounts" }));
  return make("tr", { tabindex: "-1" },
    make("td", { className: "date", text: day(payment.date) }),
    make("td", {}, payment.name, make("small", { text: `${payment.description}, in ${payment.account}` })),
    amount);
}

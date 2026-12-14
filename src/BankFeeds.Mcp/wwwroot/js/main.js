import { find } from "./element.js";
import { drawChart } from "./chart.js";
import { fillMonthsTable } from "./months-table.js";
import { showMonth } from "./month.js";
import { listPayments } from "./payments.js";
import { showChecks } from "./checks.js";
import { showDefinitions } from "./definitions.js";

const NOTHING_TO_SHOW = "No cash flow to show: nothing is loaded for a full month in which every account was open.";

async function readFigures() {
  const response = await fetch("figures.json");
  if (!response.ok) throw new Error(`The figures answered with ${response.status}.`);
  return response.json();
}

const say = (text) => { find("#message").textContent = text; };

function showMonths(months, latestMonth) {
  find("#by-month").hidden = false;
  const payments = listPayments(months);
  const markChosen = drawChart(months, choose);

  function choose(index) {
    markChosen(index);
    showMonth(months[index], payments.showOnly);
    payments.choose(months[index]);
  }

  fillMonthsTable(months);
  const latest = months.findIndex((month) => month.month === latestMonth);
  choose(latest === -1 ? months.length - 1 : latest);
}

function showAllMonths(dataQuality, definitions) {
  find("#all-months").hidden = false;
  showChecks(dataQuality);
  showDefinitions(definitions);
}

try {
  const { months, dataQuality, definitions } = await readFigures();
  say(months.length === 0 ? NOTHING_TO_SHOW : "");
  if (months.length > 0) showMonths(months, definitions.dates?.thisMonth.from);
  showAllMonths(dataQuality, definitions.definitions);
} catch (error) {
  console.error(error);
  say("The figures couldn’t be loaded. Try again in a minute.");
}

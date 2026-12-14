import { find, make, makeSvg } from "./element.js";
import { money, monthLabel, monthName, shortMoney } from "./words.js";
import { scaleFor } from "./scale.js";

const margin = { top: 40, bottom: 46 };
const LABEL_LINE = 24;
const LABEL_HALF_WIDTH = 48;

const closingCash = (month) => month.cash.total.closing;

export function drawChart(months, choose) {
  const chart = find("#chart");
  const svg = chart.querySelector("svg");
  const buttons = months.map((month, index) => monthButton(month, () => choose(index)));
  const row = chart.querySelector(".months");
  row.style.setProperty("--count", months.length);
  row.replaceChildren(...buttons);

  let chosen = months.length - 1;
  let pointedAt = null;
  const draw = () => {
    if (row.clientWidth === 0) return;
    svg.replaceChildren(...marks(months, pointedAt ?? chosen, chart.clientWidth, chart.clientHeight, row.offsetLeft));
  };

  buttons.forEach((button, index) => {
    const point = () => { pointedAt = index; draw(); };
    const leave = () => { pointedAt = null; draw(); };
    button.addEventListener("pointerenter", point);
    button.addEventListener("pointerleave", leave);
    button.addEventListener("focus", point);
    button.addEventListener("blur", leave);
  });
  new ResizeObserver(draw).observe(chart);

  return (index) => {
    chosen = index;
    buttons.forEach((button, position) => button.setAttribute("aria-pressed", position === index));
    draw();
  };
}

function monthButton(month, onClick) {
  const things = month.signals.signals.length;
  const label = `${monthName(month.month)}: ${money(closingCash(month))}${things ? `, ${things} worth a closer look` : ""}`;
  const button = make("button", { type: "button", "aria-label": label },
    make("span", { className: "name", text: monthLabel(month.month) }),
    make("span", { className: "letter", text: monthLabel(month.month)[0] }),
    make("span", { className: "year", text: month.month.slice(5, 7) === "01" ? month.month.slice(0, 4) : "" }));
  button.addEventListener("click", onClick);
  return button;
}

function marks(months, shown, width, height, left) {
  const { lines, toY } = scaleFor(months.map(closingCash), height, margin);
  const band = (width - left) / months.length;
  const points = months.map((month, index) => ({ month, x: left + band * (index + 0.5), y: toY(closingCash(month)) }));
  return [
    makeSvg("rect", { class: "chosen", x: points[shown].x - band / 2, y: 0, width: band, height }),
    ...lines.flatMap((value) => gridLine(value, toY(value), left, width)),
    makeSvg("path", { class: "area", d: `${linePath(points)} L${points.at(-1).x},${toY(0)} L${points[0].x},${toY(0)} Z` }),
    makeSvg("path", { class: "line", d: linePath(points) }),
    ...points.flatMap(pointMarks),
    valueLabel(points[shown], width),
  ];
}

const linePath = (points) => points.map(({ x, y }, index) => `${index ? "L" : "M"}${x},${y}`).join(" ");

const gridLine = (value, y, left, width) => [
  makeSvg("line", { class: value === 0 ? "zero" : "grid", x1: left, x2: width, y1: y, y2: y }),
  makeSvg("text", { class: "tick", x: left - 8, y: y + 4, "text-anchor": "end", text: shortMoney(value) }),
];

function pointMarks({ month, x, y }) {
  const things = month.signals.signals.length;
  if (things === 0) return [makeSvg("circle", { class: "point", cx: x, cy: y, r: 4.5 })];
  return [
    makeSvg("circle", { class: "point flagged", cx: x, cy: y, r: 11 }),
    makeSvg("text", { class: "flag-count", x, y: y + 4.5, "text-anchor": "middle", text: things }),
  ];
}

function valueLabel({ month, x }, width) {
  const inside = Math.min(Math.max(x, LABEL_HALF_WIDTH), width - LABEL_HALF_WIDTH);
  return makeSvg("text", { class: "value", x: inside, y: LABEL_LINE, "text-anchor": "middle", text: money(closingCash(month)) });
}

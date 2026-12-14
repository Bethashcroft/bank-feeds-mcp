const MOST_LINES = 5;
const ROUND_STEPS = [1, 2, 2.5, 5, 10];

function roundStep(range) {
  const roughStep = range / MOST_LINES;
  const size = 10 ** Math.floor(Math.log10(roughStep));
  return ROUND_STEPS.map((step) => step * size).find((step) => step >= roughStep);
}

export function scaleFor(values, height, margin) {
  const lowest = Math.min(0, ...values);
  const highest = Math.max(0, ...values);
  const step = roundStep(highest - lowest || 1);
  const bottom = Math.floor(lowest / step) * step;
  const top = Math.ceil(highest / step) * step;
  const lines = Array.from({ length: Math.round((top - bottom) / step) + 1 }, (_, index) => bottom + index * step);
  const toY = (value) => margin.top + ((top - value) / (top - bottom)) * (height - margin.top - margin.bottom);
  return { lines, toY };
}

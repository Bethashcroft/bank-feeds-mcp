export const find = (selector) => document.querySelector(selector);

export function make(tag, { text, className, ...attributes } = {}, ...children) {
  const element = document.createElement(tag);
  if (className) element.className = className;
  if (text !== undefined) element.textContent = text;
  for (const [name, value] of Object.entries(attributes)) element.setAttribute(name, value);
  element.append(...children);
  return element;
}

export function makeSvg(tag, { text, ...attributes } = {}) {
  const element = document.createElementNS("http://www.w3.org/2000/svg", tag);
  if (text !== undefined) element.textContent = text;
  for (const [name, value] of Object.entries(attributes)) element.setAttribute(name, value);
  return element;
}

export const listItems = (texts) => texts.map((text) => make("li", { text }));

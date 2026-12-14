import { make } from "./element.js";

export function fillSum(list, parts) {
  list.replaceChildren(...parts.map(([sign, name, value]) => make("div", {},
    make("dt", { text: name }),
    make("dd", {}, make("span", { className: "sign", text: sign }), value))));
}

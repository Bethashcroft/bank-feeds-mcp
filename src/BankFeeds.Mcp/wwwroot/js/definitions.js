import { find, make } from "./element.js";

export function showDefinitions(definitions) {
  find("#words").replaceChildren(...definitions.map(({ term, meaning }) =>
    make("div", {}, make("dt", { text: term }), make("dd", { text: meaning }))));
}

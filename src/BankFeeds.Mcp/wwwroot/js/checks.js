import { find, listItems, make } from "./element.js";
import { count } from "./words.js";
import { fillSum } from "./sum.js";

export function showChecks({ statements, warnings }) {
  fillSum(find("#rows-sum"), [
    ["", "Loaded", count(statements.rowsLoaded)],
    ["+", "Already there", count(statements.rowsDuplicate)],
    ["+", "Held back", count(statements.rowsHeldBack)],
    ["=", "Rows read", count(statements.rowsRead)],
  ]);
  find("#held-back").replaceChildren(...statements.heldBackRows.map(heldBackItem));
  const unreadable = statements.unreadableFiles.map(({ file, reason }) => `${file} could not be read. ${reason}`);
  find("#checks-notes").replaceChildren(...listItems([...unreadable, ...warnings]));
}

const heldBackItem = ({ rawLine, reason, file, lineNumber }) => make("li", {},
  make("code", { text: rawLine }),
  make("p", { text: reason }),
  make("small", { text: `${file}, line ${lineNumber}` }));

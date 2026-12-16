/**
 * The words a method flow's decisions and branches are labeled with, beside the code as written.
 * The same words as the C# adapter's, so flows read alike whatever the language.
 */
export const flowLabels = {
  /** The branch taken when no condition before it holds. */
  else: "else",
  /** The branch of a switch's `default`. */
  default: "default",
  /** Starts the label of a switch's case. */
  casePrefix: "case ",
  /** Joins the labels of cases that share their code. */
  labelSeparator: ", ",
  /** A try block's text, and the label of its normal path. */
  try: "try",
  /** Starts the label of a catch. */
  catch: "catch",
  /** The label of a try block's finally. */
  finally: "finally",
  /** The text of a `for` loop with no condition. */
  forever: "forever",
  /** Joins a `for…of` loop's variable and what it goes through. */
  ofSeparator: " of ",
  /** Joins a `for…in` loop's variable and what it goes through. */
  inSeparator: " in ",
  /** An exit through `return`. */
  return: "return",
  /** An exit through `throw`. */
  throw: "throw",
  /** An exit through `break`. */
  break: "break",
  /** Ends the condition of a `?.`: the rest runs when the value isn't null. */
  notNullSuffix: " != null",
  /** Ends the condition of a `??` or `??=`: the rest runs when the value is null. */
  nullSuffix: " == null",
} as const;

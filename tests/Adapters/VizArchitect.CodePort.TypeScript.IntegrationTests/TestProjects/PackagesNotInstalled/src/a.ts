import leftPad from "left-pad";

export function padded(text: string): string {
  return leftPad(text, 10);
}

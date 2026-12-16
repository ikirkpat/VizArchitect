import { label } from "@sample/ui";
import { add } from "../../../libs/util/src/math";
import { format } from "../../../shared/src/format";

export function start(): string {
  return format(label(add(1, 2)));
}

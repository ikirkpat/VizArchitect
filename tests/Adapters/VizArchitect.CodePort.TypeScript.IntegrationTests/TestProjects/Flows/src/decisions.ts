import { load, save, Store } from "./store";

export function ifChain(n: number): void {
  if (n > 1) {
    save("big");
  } else if (n > 0) {
    save("small");
  } else {
    load();
  }
}

export function switches(kind: string): void {
  switch (kind) {
    case "a":
      save("a");
      break;
    case "b":
    case "c":
      load();
      break;
    default:
      save("other");
  }
}

export function conditional(flag: boolean): string {
  return flag ? save("yes") : load();
}

export function optional(store: Store | undefined): void {
  store?.save("x");
}

export function coalesce(name: string | undefined, cache: { value?: string }): string {
  cache.value ??= load();
  return name ?? load();
}

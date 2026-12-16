import { load, save } from "./store";

export function loops(items: string[], map: Record<string, string>): void {
  for (let i = 0; i < items.length; i++) {
    save(items[i]);
  }

  for (const item of items) {
    save(item);
  }

  for (const key in map) {
    save(key);
  }

  while (items.length > 0) {
    load();
  }

  do {
    load();
  } while (items.length > 5);
}

export function tryBlock(): void {
  try {
    load();
  } catch (error) {
    save("failed");
  } finally {
    save("done");
  }
}

export function exits(n: number): string {
  for (const x of [1, 2]) {
    if (x > n) {
      break;
    }
  }

  if (n < 0) {
    throw new Error("negative");
  }

  return load();
}

export function innerFunctions(): void {
  const arrow = () => save("arrow");
  const expression = function () {
    load();
  };
  function nested(): void {
    save("nested");
  }

  arrow();
  expression();
  nested();
}

export function usesHelperTwice(): void {
  helper();
  helper();
}

function helper(): void {
  save("helper");
}

export function andOutsideJsx(a: boolean): void {
  a && save("a");
}

export function arrayLoops(items: string[]): void {
  items.forEach(item => save(item));
}

import { load, save } from "./store";

export const useStudents = () => {
  return load();
};

export const plainConstant = 5;

export class Counter {
  count = 0;

  constructor() {
    save("init");
  }

  increment(): void {
    this.count++;
    save("inc");
  }

  get double(): number {
    return this.count * 2;
  }
}

export interface Shape {
  area(): number;
}

export class Square implements Shape {
  area(): number {
    return 4;
  }
}

export class Circle implements Shape {
  area(): number {
    return 3;
  }
}

export function measure(shape: Shape): number {
  return shape.area();
}

export class Student {
  private secretNote = "";
  #grade = 0;
  static count = 0;
  name: string;

  constructor(name: string) {
    this.name = name;
  }

  get grade(): number {
    return this.#grade;
  }

  set grade(value: number) {
    this.#grade = value;
  }

  enroll(courseId: string, term: number): boolean {
    return this.check(courseId);
  }

  protected check(courseId: string): boolean {
    return courseId.length > 0;
  }

  static create(name: string): Student {
    return new Student(name);
  }
}

export abstract class Person {
  abstract describe(): string;
}

export interface Named {
  name: string;
}

export interface Teacher extends Named {
  subject: string;
  teach(lesson: string): void;
}

export enum Term {
  Fall,
  Spring,
}

export type Address = {
  street: string;
  city: string;
  format(): string;
};

export type Id = string | number;

export namespace Shapes {
  export const sides = 4;

  export function area(width: number, height: number): number {
    return width * height;
  }

  export interface Square {
    side: number;
  }

  function hidden(): void {
  }
}

class NotExported {
  run(): void {
  }
}

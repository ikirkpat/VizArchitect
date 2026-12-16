export interface Named {
  name: string;
}

export interface Labeled extends Named {
  label: string;
}

export class Base {
}

export class Circle extends Base implements Labeled {
  name = "";
  label = "";
}

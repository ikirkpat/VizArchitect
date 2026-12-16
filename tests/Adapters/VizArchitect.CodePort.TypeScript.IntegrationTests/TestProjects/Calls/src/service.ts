import { fetchStudents } from "./api";
import { maxItems, Store } from "./store";

export function loadStudents(): number {
  const store = new Store();
  store.name = "students";
  const students = fetchStudents();
  return students.length + maxItems;
}

export function saveAll(): void {
  persist("a");
}

function persist(item: string): void {
  const store = new Store();
  store.save(item);
}

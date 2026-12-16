import { listStudents, pageSize } from "../students";

export function StudentList() {
  const students = listStudents(pageSize);
  return <ul>{students.length}</ul>;
}

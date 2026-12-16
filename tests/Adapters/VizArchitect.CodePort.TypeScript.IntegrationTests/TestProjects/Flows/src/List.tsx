export function Row(props: { item: string }) {
  return <li>{props.item}</li>;
}

export function Spinner() {
  return <span />;
}

export function Fallback() {
  return <span />;
}

export function List(props: { items: string[]; loading: boolean; error: string }) {
  return (
    <ul>
      {props.loading && <Spinner />}
      {props.error || <Fallback />}
      {props.items.map(item => <Row item={item} />)}
    </ul>
  );
}

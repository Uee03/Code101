export function Row({ title, onOpen }: { title: string; onOpen: () => void }) {
  return (
    <div className="row" onClick={onOpen}>
      {title}
      <img src="/chevron.svg" />
    </div>
  );
}

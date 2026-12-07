export default function AdminGenresLoading() {
  return (
    <div className="mx-auto max-w-2xl space-y-6" role="status">
      <p className="sr-only">Loading genres…</p>
      <div className="card h-64 animate-pulse p-6" aria-hidden="true" />
    </div>
  );
}

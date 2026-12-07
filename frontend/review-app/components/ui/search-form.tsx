"use client";

import { useItemSearch } from "@/components/ui/item-search-provider";

export default function SearchForm() {
  const { term, changeTerm, submitTerm } = useItemSearch();

  return (
    <form
      role="search"
      className="flex flex-col gap-3 sm:flex-row"
      onSubmit={(event) => {
        event.preventDefault();
        submitTerm();
      }}
    >
      <input
        type="search"
        aria-label="Search items and people"
        placeholder="Search films, games, books, people…"
        value={term}
        onChange={(event) => changeTerm(event.target.value)}
        className="input sm:flex-1"
      />
      <button type="submit" className="btn btn-primary">
        Search
      </button>
    </form>
  );
}

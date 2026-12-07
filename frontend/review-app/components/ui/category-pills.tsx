"use client";

import Link from "next/link";

import { useItemSearch } from "@/components/ui/item-search-provider";
import type { CategoryModel } from "@/types/models";

export default function CategoryPills({
  categories,
  activeId,
  selectedGenres,
}: {
  categories: CategoryModel[];
  activeId?: number;
  selectedGenres: readonly string[];
}) {
  const { hrefFor, beginCategoryChange } = useItemSearch();

  return (
    <div className="flex flex-wrap items-center gap-2">
      <Link
        href={hrefFor({})}
        onNavigate={() => beginCategoryChange()}
        className={`chip ${!activeId ? "chip-active" : ""}`}
        aria-current={!activeId ? "page" : undefined}
      >
        Everything
      </Link>
      {categories.map((category) => {
        const active = category.id === activeId;
        return (
          <Link
            key={category.id}
            href={hrefFor({ categoryId: category.id, genres: selectedGenres })}
            onNavigate={() => beginCategoryChange(category.id)}
            className={`chip ${active ? "chip-active" : ""}`}
            aria-current={active ? "page" : undefined}
          >
            {category.name}
          </Link>
        );
      })}
    </div>
  );
}

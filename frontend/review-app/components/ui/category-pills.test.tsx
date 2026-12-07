import { cleanup, render } from "@testing-library/react";
import type { ReactNode } from "react";
import { afterEach, describe, expect, it, vi } from "vitest";

import ItemSearchProvider from "@/components/ui/item-search-provider";
import { resolveGenreSelection } from "@/lib/genre-filters";
import CategoryPills from "./category-pills";

vi.mock("next/link", () => ({
  default: ({
    href,
    children,
  }: {
    href: string;
    children: ReactNode;
  }) => <a href={href}>{children}</a>,
}));

vi.mock("next/navigation", () => ({
  useRouter: () => ({ push: vi.fn(), replace: vi.fn() }),
  usePathname: () => "/",
}));

afterEach(cleanup);

describe("CategoryPills", () => {
  it("carries selected genres across categories for category-specific pruning", () => {
    const selectedGenres = ["Drama", "Sci-Fi"];
    const { getByRole } = render(
      <ItemSearchProvider
        search=""
        categoryId={1}
        genres={selectedGenres}
      >
        <CategoryPills
          categories={[
            { id: 1, name: "Movies" },
            { id: 2, name: "Books" },
          ]}
          activeId={1}
          selectedGenres={selectedGenres}
        />
      </ItemSearchProvider>
    );

    const href = getByRole("link", { name: "Books" }).getAttribute("href")!;
    const params = new URL(href, "http://localhost").searchParams;

    expect(params.get("categoryId")).toBe("2");
    expect(params.getAll("genre")).toEqual(selectedGenres);
    expect(
      resolveGenreSelection(params.getAll("genre"), ["Drama", "Mystery"])
    ).toEqual(["Drama"]);
  });
});

import { cleanup, render } from "@testing-library/react";
import type { ReactNode } from "react";
import { afterEach, describe, expect, it, vi } from "vitest";

import Pagination from "./pagination";

vi.mock("next/link", () => ({
  default: ({
    href,
    children,
  }: {
    href: string;
    children: ReactNode;
  }) => <a href={href}>{children}</a>,
}));

afterEach(cleanup);

describe("Pagination", () => {
  it("preserves repeated genre filters on page links", () => {
    const { getByRole } = render(
      <Pagination
        basePath="/"
        query={{
          categoryId: "2",
          genre: ["Sci-Fi", "Drama"],
        }}
        pageIndex={1}
        totalPages={2}
        hash="#browse"
      />
    );

    const href = getByRole("link", { name: "Next →" }).getAttribute("href")!;
    const params = new URL(href, "http://localhost").searchParams;

    expect(params.getAll("genre")).toEqual(["Sci-Fi", "Drama"]);
    expect(params.get("categoryId")).toBe("2");
    expect(params.get("page")).toBe("2");
  });

  it("keeps the people search when moving to the next page", () => {
    const { getByRole } = render(
      <Pagination
        basePath="/admin/users"
        query={{ q: "alice" }}
        pageIndex={1}
        totalPages={3}
      />
    );

    const href = getByRole("link", { name: "Next →" }).getAttribute("href")!;
    const params = new URL(href, "http://localhost").searchParams;

    expect(params.get("q")).toBe("alice");
    expect(params.get("page")).toBe("2");
  });
});

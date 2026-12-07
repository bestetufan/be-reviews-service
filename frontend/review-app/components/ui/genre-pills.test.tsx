import { cleanup, fireEvent, render } from "@testing-library/react";
import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";

import ItemSearchProvider from "@/components/ui/item-search-provider";
import GenrePills from "./genre-pills";

const mocks = vi.hoisted(() => ({ push: vi.fn(), replace: vi.fn() }));

vi.mock("next/navigation", () => ({
  useRouter: () => mocks,
  usePathname: () => "/",
}));

afterEach(cleanup);
beforeEach(() => mocks.push.mockReset());

function genresNamed(count: number): string[] {
  return Array.from({ length: count }, (_, index) => `Genre ${index + 1}`);
}

function pillsElement({
  genres,
  selectedGenres = [],
  categoryId,
}: {
  genres: string[];
  selectedGenres?: string[];
  categoryId?: number;
}) {
  return (
    <ItemSearchProvider
      search=""
      categoryId={categoryId}
      genres={selectedGenres}
    >
      <GenrePills
        genres={genres}
        selectedGenres={selectedGenres}
        categoryId={categoryId}
      />
    </ItemSearchProvider>
  );
}

function renderPills(props: Parameters<typeof pillsElement>[0]) {
  return render(pillsElement(props));
}

function pushedParams(): URLSearchParams {
  const calls = mocks.push.mock.calls;
  const href = calls[calls.length - 1]?.[0] as string;
  return new URL(href, "http://localhost").searchParams;
}

describe("GenrePills", () => {
  it("shows a hint instead of chips while Everything is selected", () => {
    const { getByText, queryByRole, queryByText } = renderPills({
      genres: ["Drama"],
    });

    expect(getByText("Pick a category to filter by genre")).toBeTruthy();
    expect(queryByRole("button", { name: "All" })).toBeNull();
    expect(queryByText("Drama")).toBeNull();
  });

  it("lists the genres the selected category offers", () => {
    const { getByRole, queryByText } = renderPills({
      genres: ["Drama", "Sci-Fi"],
      categoryId: 1,
    });

    expect(getByRole("button", { name: "All" })).toBeTruthy();
    expect(getByRole("button", { name: "Drama" })).toBeTruthy();
    expect(getByRole("button", { name: "Sci-Fi" })).toBeTruthy();
    expect(queryByText("Pick a category to filter by genre")).toBeNull();
  });

  it("marks All active when no selected genre belongs to the category", () => {
    const { getByRole, queryByRole } = renderPills({
      genres: ["Drama"],
      selectedGenres: ["Western"],
      categoryId: 1,
    });

    expect(
      getByRole("button", { name: "All" }).getAttribute("aria-pressed")
    ).toBe("true");
    expect(
      getByRole("button", { name: "Drama" }).getAttribute("aria-pressed")
    ).toBe("false");
    expect(queryByRole("button", { name: "Western" })).toBeNull();
  });

  it("keeps the row empty when the category has no genres", () => {
    const { queryByRole, queryByText } = renderPills({
      genres: [],
      categoryId: 1,
    });

    expect(queryByRole("button", { name: "All" })).toBeNull();
    expect(queryByText("Pick a category to filter by genre")).toBeNull();
    expect(queryByText("Genre")).toBeNull();
  });

  it("does not offer a more control when the category has ten genres", () => {
    const { getByRole, queryByRole } = renderPills({
      genres: genresNamed(10),
      categoryId: 1,
    });

    expect(getByRole("button", { name: "Genre 10" })).toBeTruthy();
    expect(
      queryByRole("button", { name: /more genres|show less/i })
    ).toBeNull();
  });

  it("shows a ghost count control for hidden genres and expands accessibly", () => {
    const { getByRole, queryByRole } = renderPills({
      genres: genresNamed(11),
      categoryId: 1,
    });

    const more = getByRole("button", { name: "Show 1 more genres" });
    expect(more.textContent).toBe("+1 more");
    expect(more.className).toContain("border-dashed");
    expect(more.className).toContain("bg-transparent");
    expect(more.className).not.toContain("chip-active");
    expect(more.className).not.toContain("bg-white");
    expect(more.getAttribute("aria-expanded")).toBe("false");
    expect(more.getAttribute("aria-controls")).toBeTruthy();
    expect(queryByRole("button", { name: "Genre 11" })).toBeNull();

    fireEvent.click(more);

    const less = getByRole("button", { name: "Show less" });
    expect(less.textContent).toBe("Show less");
    expect(less.getAttribute("aria-expanded")).toBe("true");
    expect(less.getAttribute("aria-controls")).toBe(
      more.getAttribute("aria-controls")
    );
    expect(getByRole("button", { name: "Genre 11" })).toBeTruthy();
  });

  it("toggles multiple genres and writes repeated genre URL parameters", () => {
    const props = { genres: ["Drama", "Sci-Fi"], categoryId: 1 };
    const { getByRole, rerender } = renderPills(props);

    fireEvent.click(getByRole("button", { name: "Drama" }));
    expect(pushedParams().getAll("genre")).toEqual(["Drama"]);

    rerender(pillsElement({ ...props, selectedGenres: ["Drama"] }));
    expect(
      getByRole("button", { name: "Drama" }).getAttribute("aria-pressed")
    ).toBe("true");
    expect(
      getByRole("button", { name: "All" }).getAttribute("aria-pressed")
    ).toBe("false");

    fireEvent.click(getByRole("button", { name: "Sci-Fi" }));
    expect(pushedParams().getAll("genre")).toEqual(["Drama", "Sci-Fi"]);
  });

  it("clears the last selection and makes All active again", () => {
    const props = {
      genres: ["Drama", "Sci-Fi"],
      selectedGenres: ["Drama"],
      categoryId: 1,
    };
    const { getByRole, getByText, rerender } = renderPills(props);

    expect(getByText("1 selected")).toBeTruthy();
    fireEvent.click(getByRole("button", { name: "Drama" }));
    expect(pushedParams().getAll("genre")).toEqual([]);

    rerender(pillsElement({ ...props, selectedGenres: [] }));
    expect(
      getByRole("button", { name: "All" }).getAttribute("aria-pressed")
    ).toBe("true");
  });

  it("clears all selected genres with one click", () => {
    const { getByRole, getByText } = renderPills({
      genres: ["Drama", "Sci-Fi"],
      selectedGenres: ["Drama", "Sci-Fi"],
      categoryId: 1,
    });

    expect(getByText("2 selected")).toBeTruthy();
    fireEvent.click(getByRole("button", { name: "Clear" }));
    expect(pushedParams().getAll("genre")).toEqual([]);
  });

  it("clears the selection when All is clicked", () => {
    const { getByRole } = renderPills({
      genres: ["Drama", "Sci-Fi"],
      selectedGenres: ["Drama", "Sci-Fi"],
      categoryId: 1,
    });

    fireEvent.click(getByRole("button", { name: "All" }));

    expect(pushedParams().getAll("genre")).toEqual([]);
  });

  it("keeps selected genres visible even when they sit past the limit", () => {
    const genres = genresNamed(12);
    const selected = genres[11];
    const { getByRole } = renderPills({
      genres,
      selectedGenres: [selected],
      categoryId: 1,
    });

    expect(
      getByRole("button", { name: selected }).getAttribute("aria-pressed")
    ).toBe("true");
  });

  it("omits the count control if selected genres leave nothing hidden", () => {
    const genres = genresNamed(11);
    const { queryByRole } = renderPills({
      genres,
      selectedGenres: [genres[10]],
      categoryId: 1,
    });

    expect(queryByRole("button", { name: /more genres/i })).toBeNull();
  });
});

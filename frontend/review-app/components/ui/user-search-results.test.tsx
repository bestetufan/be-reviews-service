import { cleanup, render } from "@testing-library/react";
import { afterEach, describe, expect, it } from "vitest";

import UserSearchResults from "./user-search-results";

afterEach(cleanup);

describe("UserSearchResults", () => {
  it("links every match to its public profile", () => {
    const { getByRole, getByText } = render(
      <UserSearchResults
        term="demo"
        users={[
          { id: 1, username: "demo", imageUrl: null, createdAt: "2026-01-01" },
          { id: 2, username: "demolition", imageUrl: null, createdAt: "2026-01-02" },
        ]}
      />
    );

    expect(getByRole("heading", { name: "People" })).toBeTruthy();
    expect(getByText("2 profiles matching “demo”.")).toBeTruthy();
    expect(getByRole("link", { name: "demo" }).getAttribute("href")).toBe("/demo");
    expect(
      getByRole("link", { name: "demolition" }).getAttribute("href")
    ).toBe("/demolition");
  });

  it("renders nothing when no account matches", () => {
    const { container } = render(<UserSearchResults term="demo" users={[]} />);

    expect(container.innerHTML).toBe("");
  });
});

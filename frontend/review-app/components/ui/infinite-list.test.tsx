import { cleanup, fireEvent, render } from "@testing-library/react";
import { afterEach, describe, expect, it } from "vitest";

import InfiniteList from "./infinite-list";

afterEach(cleanup);

function items(count: number) {
  return Array.from({ length: count }, (_, index) => (
    <li key={index}>Item {index + 1}</li>
  ));
}

describe("InfiniteList", () => {
  it("shows the first batch and appends the next one on demand", () => {
    const { getAllByRole, getByRole, queryByRole } = render(
      <InfiniteList className="list" batchSize={10}>
        {items(25)}
      </InfiniteList>
    );

    expect(getAllByRole("listitem")).toHaveLength(10);

    fireEvent.click(getByRole("button", { name: "Load more" }));
    expect(getAllByRole("listitem")).toHaveLength(20);

    fireEvent.click(getByRole("button", { name: "Load more" }));
    expect(getAllByRole("listitem")).toHaveLength(25);
    expect(queryByRole("button", { name: "Load more" })).toBeNull();
  });

  it("does not show the control when everything already fits", () => {
    const { getAllByRole, queryByRole } = render(
      <InfiniteList>{items(4)}</InfiniteList>
    );

    expect(getAllByRole("listitem")).toHaveLength(4);
    expect(queryByRole("button", { name: "Load more" })).toBeNull();
  });
});

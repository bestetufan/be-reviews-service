import { act, cleanup, fireEvent, render } from "@testing-library/react";
import { hydrateRoot, type Root } from "react-dom/client";
import { renderToStaticMarkup, renderToString } from "react-dom/server";
import { afterEach, describe, expect, it } from "vitest";

import ItemPoster from "./item-poster";

const item = { id: 2, name: "Dune", imageUrl: null };
const itemWithImage = {
  ...item,
  imageUrl: "https://example.com/dune.jpg",
};

afterEach(cleanup);

describe("ItemPoster", () => {
  it("renders the tinted initial fallback when no image URL is set", () => {
    const { container } = render(<ItemPoster item={item} />);

    expect(container.querySelector("img")).toBeNull();
    expect(container.querySelector(".poster")?.classList.contains("poster-2")).toBe(
      true
    );
    expect(container.textContent).toContain("D");
  });

  it("renders an image when its URL is set and it loads", () => {
    const { container } = render(<ItemPoster item={itemWithImage} />);
    const image = container.querySelector("img")!;

    fireEvent.load(image);

    expect(container.querySelector("img")?.getAttribute("src")).toBe(
      itemWithImage.imageUrl
    );
    expect(container.querySelector(".poster-2")).toBeNull();
  });

  it("removes a broken image and renders the same fallback as a missing URL", () => {
    const expectedFallback = renderToStaticMarkup(<ItemPoster item={item} />);
    const { container } = render(<ItemPoster item={itemWithImage} />);

    fireEvent.error(container.querySelector("img")!);

    expect(container.querySelector("img")).toBeNull();
    expect(container.innerHTML).toBe(expectedFallback);
  });

  it("detects an image that failed before hydration", async () => {
    const container = document.createElement("div");
    container.innerHTML = renderToString(<ItemPoster item={itemWithImage} />);
    const image = container.querySelector("img")!;

    Object.defineProperties(image, {
      complete: { configurable: true, value: true },
      naturalWidth: { configurable: true, value: 0 },
    });

    let root: Root | undefined;
    await act(async () => {
      root = hydrateRoot(container, <ItemPoster item={itemWithImage} />);
    });

    expect(container.querySelector("img")).toBeNull();
    expect(container.querySelector(".poster")?.classList.contains("poster-2")).toBe(
      true
    );
    expect(container.textContent).toContain("D");

    await act(async () => root?.unmount());
  });

  it("retries the image when its URL changes after a failure", () => {
    const { container, rerender } = render(<ItemPoster item={itemWithImage} />);

    fireEvent.error(container.querySelector("img")!);
    expect(container.querySelector("img")).toBeNull();

    rerender(
      <ItemPoster
        item={{ ...itemWithImage, imageUrl: "https://example.com/new.jpg" }}
      />
    );

    expect(container.querySelector("img")?.getAttribute("src")).toBe(
      "https://example.com/new.jpg"
    );
  });
});

import { cleanup, fireEvent, render } from "@testing-library/react";
import { afterEach, describe, expect, it } from "vitest";

import UserAvatar from "./user-avatar";

afterEach(cleanup);

describe("UserAvatar", () => {
  it("renders the username initial when no image URL is set", () => {
    const { container, getByText } = render(
      <UserAvatar username="demo" size="profile" />
    );

    expect(container.querySelector("img")).toBeNull();
    expect(getByText("D")).toBeTruthy();
  });

  it("renders the image when its URL is set and it loads", () => {
    const { container } = render(
      <UserAvatar username="demo" imageUrl="https://example.com/demo.jpg" />
    );

    const image = container.querySelector("img")!;
    fireEvent.load(image);

    expect(image.getAttribute("src")).toBe("https://example.com/demo.jpg");
  });

  it("falls back to the initial when the image fails to load", () => {
    const { container, getByText } = render(
      <UserAvatar username="demo" imageUrl="https://example.com/broken.jpg" />
    );

    fireEvent.error(container.querySelector("img")!);

    expect(container.querySelector("img")).toBeNull();
    expect(getByText("D")).toBeTruthy();
  });

  it("retries the image when its URL changes after a failure", () => {
    const { container, rerender } = render(
      <UserAvatar username="demo" imageUrl="https://example.com/broken.jpg" />
    );

    fireEvent.error(container.querySelector("img")!);
    expect(container.querySelector("img")).toBeNull();

    rerender(
      <UserAvatar username="demo" imageUrl="https://example.com/demo.jpg" />
    );

    expect(container.querySelector("img")?.getAttribute("src")).toBe(
      "https://example.com/demo.jpg"
    );
  });
});

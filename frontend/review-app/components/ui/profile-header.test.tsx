import { cleanup, render } from "@testing-library/react";
import { afterEach, describe, expect, it } from "vitest";

import ProfileHeader from "./profile-header";

afterEach(cleanup);

describe("ProfileHeader", () => {
  it("shows the member without an inline photo control", () => {
    const { getByRole, getByText, queryByRole } = render(
      <ProfileHeader username="demo" imageUrl={null} joined="Today" />
    );

    expect(getByRole("heading", { name: "demo" })).toBeTruthy();
    expect(getByText("Member since Today")).toBeTruthy();
    expect(queryByRole("button", { name: "Change profile photo" })).toBeNull();
  });
});

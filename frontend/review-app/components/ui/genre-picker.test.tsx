import { cleanup, fireEvent, render } from "@testing-library/react";
import { useState } from "react";
import { afterEach, describe, expect, it } from "vitest";

import GenrePicker from "./genre-picker";
import type { GenreModel } from "@/types/models";

afterEach(cleanup);

const OPTIONS: GenreModel[] = [
  { id: 1, name: "Sci-Fi" },
  { id: 2, name: "Drama" },
  { id: 3, name: "Adventure" },
];

function Harness({
  initial = [],
  options = OPTIONS,
}: {
  initial?: string[];
  options?: GenreModel[];
}) {
  const [value, setValue] = useState(initial);

  return (
    <>
      <GenrePicker
        id="genres"
        options={options}
        value={value}
        onChange={setValue}
      />
      <output data-testid="selected">{value.join("|")}</output>
    </>
  );
}

describe("GenrePicker", () => {
  it("renders the selected genres as chips and submits one field each", () => {
    const { getByTestId, getByLabelText, container } = render(
      <Harness initial={["Sci-Fi", "Drama"]} />
    );

    expect(getByTestId("selected").textContent).toBe("Sci-Fi|Drama");
    expect(getByLabelText("Remove Sci-Fi")).toBeTruthy();

    const hidden = Array.from(
      container.querySelectorAll<HTMLInputElement>('input[name="genres"]')
    ).map((input) => input.value);
    expect(hidden).toEqual(["Sci-Fi", "Drama"]);
  });

  it("filters the catalogue while typing and adds an existing genre", () => {
    const { getByRole, getByText, getByTestId, queryByText } = render(
      <Harness />
    );

    fireEvent.focus(getByRole("combobox"));
    fireEvent.change(getByRole("combobox"), { target: { value: "dra" } });

    expect(getByText("Drama")).toBeTruthy();
    expect(queryByText("Sci-Fi")).toBeNull();

    fireEvent.click(getByText("Drama"));

    expect(getByTestId("selected").textContent).toBe("Drama");
  });

  it("offers a typed name that is not in the catalogue yet", () => {
    const { getByRole, getByText, getByTestId } = render(<Harness />);
    const input = getByRole("combobox");

    fireEvent.focus(input);
    fireEvent.change(input, { target: { value: "Cyberpunk" } });

    expect(getByText("New")).toBeTruthy();
    fireEvent.click(getByText("Cyberpunk"));

    expect(getByTestId("selected").textContent).toBe("Cyberpunk");
  });

  it("refuses a comma instead of splitting one entry into two genres", () => {
    const { getByRole, getByTestId, getByText } = render(<Harness />);
    const input = getByRole("combobox");

    fireEvent.focus(input);
    fireEvent.change(input, { target: { value: "Sci-Fi, Drama" } });

    expect(getByText(/one genre at a time/i)).toBeTruthy();

    fireEvent.keyDown(input, { key: "Enter" });

    expect(getByTestId("selected").textContent).toBe("");
  });

  it("removes a chip from the selection", () => {
    const { getByLabelText, getByTestId } = render(
      <Harness initial={["Sci-Fi", "Drama"]} />
    );

    fireEvent.click(getByLabelText("Remove Sci-Fi"));

    expect(getByTestId("selected").textContent).toBe("Drama");
  });
});

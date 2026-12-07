import { describe, expect, it } from "vitest";

import { suggestEmailDomain } from "@/lib/email-domain-suggestion";

describe("suggestEmailDomain", () => {
  it.each([
    ["someone@gmali.com", "someone@gmail.com"],
    ["someone@gmial.com", "someone@gmail.com"],
    ["someone@outlok.com", "someone@outlook.com"],
    ["someone@gmail.con", "someone@gmail.com"],
    ["someone@hotmial.com", "someone@hotmail.com"],
  ])("suggests a fix for %s", (email, suggestion) => {
    expect(suggestEmailDomain(email)).toBe(suggestion);
  });

  it("leaves a correct or unrelated domain alone", () => {
    expect(suggestEmailDomain("someone@gmail.com")).toBeNull();
    expect(suggestEmailDomain("someone@example.org")).toBeNull();
  });

  it("ignores case and surrounding whitespace", () => {
    expect(suggestEmailDomain("  Someone@GMali.com  ")).toBe(
      "Someone@gmail.com"
    );
  });
});

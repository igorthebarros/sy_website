import { render, screen } from "@testing-library/react";
import { describe, expect, it } from "vitest";
import Hero from "./Hero";

describe("Hero", () => {
  it("has a scroll cue to #albums", () => {
    render(<Hero />);

    expect(screen.getByRole("link", { name: "Ver álbuns" })).toHaveAttribute("href", "#albums");
  });
});

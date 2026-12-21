import { fireEvent, render, screen } from "@testing-library/react";
import { beforeEach, describe, expect, it, vi } from "vitest";
import Hero from "./Hero";

describe("Hero", () => {
  it("has a scroll cue to #albums", () => {
    render(<Hero />);

    expect(screen.getByRole("link", { name: "Ver álbuns" })).toHaveAttribute("href", "#albums");
  });

  beforeEach(() => {
    vi.mocked(Element.prototype.scrollIntoView).mockClear();
  });

  function scrolledTo(): string | undefined {
    return (vi.mocked(Element.prototype.scrollIntoView).mock.contexts.at(-1) as Element | undefined)?.id;
  }

  it("scrolls to the albums when they are on the page", () => {
    render(
      <>
        <Hero />
        <section id="albums" />
        <section id="about" />
      </>,
    );

    fireEvent.click(screen.getByRole("link", { name: "Ver álbuns" }));

    expect(scrolledTo()).toBe("albums");
  });

  it("falls back to About while there are no albums yet", () => {
    render(
      <>
        <Hero />
        <section id="about" />
      </>,
    );

    fireEvent.click(screen.getByRole("link", { name: "Ver álbuns" }));

    expect(scrolledTo()).toBe("about");
  });
});

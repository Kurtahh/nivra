import { render, screen } from "@testing-library/react";
import { vi } from "vitest";

// Loads the app from scratch, the same way a page reload does.
async function openPage(path: string) {
    vi.resetModules();
    window.history.pushState({}, "", path);
    const { default: App } = await import("../App");
    return render(<App />);
}

describe("login session", () => {
    beforeEach(() => {
        sessionStorage.clear();
        vi.stubGlobal(
            "fetch",
            vi.fn().mockImplementation(async (url: string) => ({
                ok: true,
                status: 200,
                json: async () => (url.includes("TodaySteps") ? 1234 : [])
            }))
        );
    });

    afterEach(() => {
        sessionStorage.clear();
        vi.unstubAllGlobals();
        window.history.pushState({}, "", "/");
    });

    it.each(["/home", "/shop", "/leaderboard", "/blog", "/chat", "/friends"])(
        "sends a logged out user from %s to the login page",
        async (path) => {
            await openPage(path);

            expect(await screen.findByRole("heading", { name: /log in/i })).toBeInTheDocument();
            expect(window.location.pathname).toBe("/");
        }
    );

    it("keeps the user logged in after a reload", async () => {
        const { Session } = await import("../classes/Session");
        await Session.instance.login("alice", 7);

        await openPage("/home");

        expect(await screen.findByText(/hello alice, you've taken 1234 steps/i)).toBeInTheDocument();
    });

    it("treats a broken saved login as logged out", async () => {
        sessionStorage.setItem("nivra-session", "not json");

        await openPage("/home");

        expect(await screen.findByRole("heading", { name: /log in/i })).toBeInTheDocument();
    });
});
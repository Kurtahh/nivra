import { fireEvent, render, screen, waitFor } from "@testing-library/react";
import { vi } from "vitest";
import InputSteps from "../components/InputSteps";
import { Session } from "../classes/Session";

function jsonResponse(body: unknown, ok = true, status = 200) {
    return {
        ok,
        status,
        json: async () => body,
        text: async () => JSON.stringify(body),
    } as Response;
}

describe("InputSteps", () => {
    beforeEach(() => {
        vi.stubGlobal("fetch", vi.fn());
        vi.spyOn(Session.instance, "getId").mockReturnValue(7);
    });

    afterEach(() => {
        vi.unstubAllGlobals();
        vi.restoreAllMocks();
    });

    it("submits the steps for the logged-in user", async () => {
        vi.mocked(fetch)
            .mockResolvedValueOnce(jsonResponse({}))
            .mockResolvedValueOnce(jsonResponse(250));
        const onStepsLogged = vi.fn();

        render(<InputSteps onStepsLogged={onStepsLogged} />);
        fireEvent.change(screen.getByRole("spinbutton"), { target: { value: "250" } });
        fireEvent.click(screen.getByRole("button", { name: /submit/i }));

        await waitFor(() => expect(onStepsLogged).toHaveBeenCalledWith(250));
        const [url, options] = vi.mocked(fetch).mock.calls[0];
        expect(url).toBe("http://localhost:5207/api/Steps");
        expect(JSON.parse(options?.body as string)).toEqual({
            stepCount: 250,
            userId: 7,
        });
    });

    it("shows the custom step-count error returned by the API", async () => {
        vi.mocked(fetch).mockResolvedValueOnce(
            jsonResponse(
                {
                    code: "step_count_not_increased",
                    message: "You have already logged 1000 steps today. Enter a number greater than 1000.",
                    currentSteps: 1000,
                    submittedSteps: 500,
                },
                false,
                409
            )
        );

        render(<InputSteps onStepsLogged={vi.fn()} />);
        fireEvent.change(screen.getByRole("spinbutton"), { target: { value: "500" } });
        fireEvent.click(screen.getByRole("button", { name: /submit/i }));

        const alert = await screen.findByRole("alert");
        expect(alert).toHaveTextContent(
            "You already logged 1,000 steps today. Enter a higher number to update today's total."
        );
        expect(screen.getByRole("spinbutton")).toHaveValue(500);
    });

    it("shows plain-text validation errors from the API", async () => {
        vi.mocked(fetch).mockResolvedValueOnce({
            ok: false,
            status: 400,
            text: async () => "Your step count must exceed 0",
        } as Response);

        render(<InputSteps onStepsLogged={vi.fn()} />);
        fireEvent.change(screen.getByRole("spinbutton"), { target: { value: "0" } });
        fireEvent.click(screen.getByRole("button", { name: /submit/i }));

        expect(await screen.findByRole("alert")).toHaveTextContent(
            "Your step count must exceed 0"
        );
    });
});

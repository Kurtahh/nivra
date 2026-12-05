import { useState, type FormEvent } from "react";
import { Session } from "../classes/Session";

type Props = { onStepsLogged: (value: number) => void };

type StepErrorResponse = {
    code?: string;
    message?: string;
    currentSteps?: number;
    submittedSteps?: number;
};

export default function InputSteps({onStepsLogged}: Props) {
    const [steps, setSteps] = useState("")
    const [errorMsg, setErrorMsg] = useState("")

    async function handleSubmit(e: FormEvent<HTMLFormElement>) {
        e.preventDefault()

        try {
            const response = await fetch('http://localhost:5207/api/Steps', {
                method: "POST",
                headers: { "Content-Type": "application/json" },
                body: JSON.stringify({
                    stepCount: Number(steps),
                    userId: Number(Session.instance.getId())
                })
            });

            if (response.ok) {
                setSteps("")
                setErrorMsg("")

                const newSteps = await Session.instance.fetchTodaySteps();
                onStepsLogged(newSteps);
                return;
            }

            const body = await response.text();
            let error: StepErrorResponse | null = null;
            try {
                error = body ? JSON.parse(body) as StepErrorResponse : null;
            } catch {
                // The API can also return a plain-text validation message.
            }

            if (error?.code === "step_count_not_increased") {
                const currentSteps = error.currentSteps ?? 0;
                setErrorMsg(
                    `You already logged ${currentSteps.toLocaleString()} steps today. ` +
                    `Enter a higher number to update today's total.`
                );
            } else {
                setErrorMsg(error?.message ?? body);
            }
        } catch {
            setErrorMsg("Could not connect to the server. Your steps were not saved.");
        }
    }

    return (
        <div className="centered-form">
            <label>
                Input all of your steps taken today:
            </label>
            <br/>
            <form onSubmit={handleSubmit}>
                <input
                    type="number"
                    value={steps}
                    onChange={(e) => setSteps(e.target.value)}
                />
                <button>
                    Submit
                </button>
            </form>
            <p className="form-error" role="alert">
                {errorMsg}
            </p>
        </div>
    );
}
